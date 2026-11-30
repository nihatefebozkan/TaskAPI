using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;
using Task = System.Threading.Tasks.Task;

namespace TaskAPI.Service.Services
{
    public class RoleService(
        IRoleRepository roleRepository,
        IUserRepository userRepository,
        IProjectRepository projectRepository,
        IMapper mapper,
        ILogger<RoleService> logger,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration) : IRoleService
    {
        public async Task EnsurePermission(AppModule module, PermissionLevel requiredLevel)
        {
            await MethodExecutor.RunAsync(
                async () =>
                {
                    var rolePermissions = await GetCurrentRolePermissions();
                    var permissions = RoleRules.ResolveEffectivePermissions(rolePermissions);

                    UserAccessRules.EnsurePermission(permissions, module, requiredLevel);

                }, logger, httpContextAccessor, nameof(EnsurePermission));
        }

        public async Task EnsureAdmin()
        {
            await MethodExecutor.RunAsync(
                async () =>
                {
                    var rolePermissions = await GetCurrentRolePermissions();

                    UserAccessRules.EnsureAdmin(RoleRules.IsAdmin(rolePermissions));

                }, logger, httpContextAccessor, nameof(EnsureAdmin));
        }

        public async Task<MyPermissionsDto> GetMyPermissions()
        {
            return await MethodExecutor.ExecuteAsync<MyPermissionsDto>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var user = UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    var rolePermissions = await GetCurrentRolePermissions();
                    var permissions = RoleRules.ResolveEffectivePermissions(rolePermissions);

                    return new MyPermissionsDto
                    {
                        Permissions = permissions
                            .Select(permission => new RolePermissionDto { Module = permission.Key, Level = permission.Value })
                            .ToList(),
                        IsAdmin = RoleRules.IsAdmin(rolePermissions),
                        IsMainAdmin = RoleRules.IsMainAdmin(user.Username, configuration["Admin:Username"])
                    };

                }, logger, httpContextAccessor, nameof(GetMyPermissions));
        }

        public async Task<List<RoleDto>> GetAll()
        {
            return await MethodExecutor.ExecuteAsync<List<RoleDto>>(
                async () =>
                {
                    var roles = await roleRepository.GetAll();
                    var userCounts = await roleRepository.GetUserCounts();

                    var dtos = mapper.Map<List<RoleDto>>(roles) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "Roles could not be mapped to DTO.", 500);

                    foreach (var dto in dtos)
                        dto.UserCount = userCounts.GetValueOrDefault(dto.Id);

                    return dtos;

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        public async Task<RoleDto> Get(int id)
        {
            return await MethodExecutor.ExecuteAsync<RoleDto>(
                async () =>
                {
                    var role = RoleRules.RequireRole(await roleRepository.Get(id));

                    return ToDto(role, await roleRepository.CountUsers(role.Id));

                }, logger, httpContextAccessor, nameof(Get));
        }

        public async Task<RoleDto> Add(RoleDto dto)
        {
            return await MethodExecutor.ExecuteAsync<RoleDto>(
                async () =>
                {
                    var name = RoleRules.NormalizeName(dto.Name);
                    var permissions = RoleRules.NormalizePermissions(dto.Permissions);

                    var role = new Role(name, DateTime.UtcNow);

                    foreach (var permission in permissions)
                        role.Permissions.Add(new RolePermission { Module = permission.Key, Level = permission.Value });

                    await roleRepository.Add(role);

                    return ToDto(role, 0);

                }, logger, httpContextAccessor, nameof(Add));
        }

        public async Task<RoleDto> Update(int id, RoleDto dto)
        {
            return await MethodExecutor.ExecuteAsync<RoleDto>(
                async () =>
                {
                    var role = RoleRules.RequireRole(await roleRepository.Get(id));
                    RoleRules.EnsureEditable(role);

                    var name = RoleRules.NormalizeName(dto.Name);
                    var permissions = RoleRules.NormalizePermissions(dto.Permissions);

                    role.Name = name;

                    foreach (var permission in permissions)
                    {
                        var existingPermission = role.Permissions.FirstOrDefault(rolePermission => rolePermission.Module == permission.Key);

                        if (existingPermission is null)
                            role.Permissions.Add(new RolePermission { Module = permission.Key, Level = permission.Value });
                        else
                            existingPermission.Level = permission.Value;
                    }

                    await roleRepository.Update(role);

                    return ToDto(role, await roleRepository.CountUsers(role.Id));

                }, logger, httpContextAccessor, nameof(Update));
        }

        public async Task<bool> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var rolePermissions = await GetCurrentRolePermissions();
                    UserAccessRules.EnsureAdmin(RoleRules.IsAdmin(rolePermissions));

                    var role = RoleRules.RequireRole(await roleRepository.Get(id));
                    RoleRules.EnsureDeletable(role);
                    RoleRules.EnsureNotInUse(await roleRepository.CountUsers(id));

                    RoleRules.EnsureRoleDeleted(await roleRepository.Delete(id));

                    return true;

                }, logger, httpContextAccessor, nameof(Delete));
        }

        public async Task<UserDto> SetUserRoles(int userId, List<int> roleIds)
        {
            return await MethodExecutor.ExecuteAsync<UserDto>(
                async () =>
                {
                    var currentUserId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var rolePermissions = await GetCurrentRolePermissions();
                    UserAccessRules.EnsureAdmin(RoleRules.IsAdmin(rolePermissions));

                    var user = UserRules.RequireUser(await userRepository.GetWithRoles(userId));
                    var targetIsMainAdmin = RoleRules.IsMainAdmin(user.Username, configuration["Admin:Username"]);
                    UserAccessRules.EnsureCanManageMainAdmin(targetIsMainAdmin, user.Id == currentUserId);

                    var normalizedRoleIds = RoleRules.NormalizeRoleIds(roleIds);
                    var roles = await roleRepository.GetByIds(normalizedRoleIds);
                    RoleRules.EnsureRolesExist(normalizedRoleIds.Count, roles.Count);

                    var removedRoles = user.Roles
                        .Where(role => role.Id != RoleRules.AdminRoleId && !normalizedRoleIds.Contains(role.Id))
                        .ToList();

                    var addedRoles = roles
                        .Where(role => user.Roles.All(userRole => userRole.Id != role.Id))
                        .ToList();

                    foreach (var role in removedRoles)
                        user.Roles.Remove(role);

                    foreach (var role in addedRoles)
                        user.Roles.Add(role);

                    await userRepository.SaveChanges();

                    return ToUserDto(user);

                }, logger, httpContextAccessor, nameof(SetUserRoles));
        }

        public async Task<UserDto> SetAdmin(int userId, bool isAdmin)
        {
            return await MethodExecutor.ExecuteAsync<UserDto>(
                async () =>
                {
                    var currentUserId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var currentUser = UserAccessRules.RequireExistingUser(await userRepository.GetById(currentUserId));
                    var mainAdminUsername = configuration["Admin:Username"];
                    UserAccessRules.EnsureMainAdmin(RoleRules.IsMainAdmin(currentUser.Username, mainAdminUsername));

                    var user = UserRules.RequireUser(await userRepository.GetWithRoles(userId));
                    RoleRules.EnsureMainAdminNotRevoked(RoleRules.IsMainAdmin(user.Username, mainAdminUsername), isAdmin);

                    var adminRole = user.Roles.FirstOrDefault(role => role.Id == RoleRules.AdminRoleId);

                    if (isAdmin && adminRole is null)
                    {
                        var roles = await roleRepository.GetByIds([RoleRules.AdminRoleId]);
                        user.Roles.Add(roles.Single());
                        await userRepository.SaveChanges();
                    }
                    else if (!isAdmin && adminRole is not null)
                    {
                        user.Roles.Remove(adminRole);
                        await userRepository.SaveChanges();
                    }

                    return ToUserDto(user);

                }, logger, httpContextAccessor, nameof(SetAdmin));
        }

        public async Task<List<ProjectDto>> GetManagedProjects()
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectDto>>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var isAdmin = RoleRules.IsAdmin(await GetCurrentRolePermissions());

                    var projects = await projectRepository.GetManaged(userId, isAdmin);
                    var usernames = await userRepository.GetUsernames(projects.Select(project => project.ManagerId).Distinct().ToList());

                    return projects.Select(project =>
                    {
                        var dto = mapper.Map<ProjectDto>(project) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "Project could not be mapped to DTO.", 500);
                        dto.ManagerUsername = usernames.GetValueOrDefault(project.ManagerId, string.Empty);
                        dto.CanManage = true;
                        return dto;
                    }).ToList();

                }, logger, httpContextAccessor, nameof(GetManagedProjects));
        }

        public async Task<List<ProjectMemberDto>> GetProjectMembers(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectMemberDto>>(
                async () =>
                {
                    var project = await GetManagedProject(projectId);

                    return await ToMemberPermissionDtos(project);

                }, logger, httpContextAccessor, nameof(GetProjectMembers));
        }

        public async Task<List<ProjectMemberDto>> SetMemberPermissions(int projectId, int userId, List<ProjectPermission> permissions)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectMemberDto>>(
                async () =>
                {
                    var project = await GetManagedProject(projectId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    var normalizedPermissions = ProjectRules.NormalizePermissions(permissions);

                    ProjectRules.EnsureMember(await projectRepository.IsMember(project.Id, userId));
                    ProjectRules.EnsureMembersUnchanged(await projectRepository.SetMemberPermissions(project.Id, userId, normalizedPermissions));

                    return await ToMemberPermissionDtos(project);

                }, logger, httpContextAccessor, nameof(SetMemberPermissions));
        }

        private async Task<Project> GetManagedProject(int projectId)
        {
            var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
            var isAdmin = RoleRules.IsAdmin(await GetCurrentRolePermissions());
            var isMember = await projectRepository.IsMember(projectId, userId);
            var project = ProjectAccessRules.RequireVisible(await projectRepository.Get(projectId), userId, isAdmin, isMember);

            ProjectAccessRules.EnsureCanManage(project, userId, isAdmin);
            ProjectRules.EnsureAcceptsMembers(project);

            return project;
        }

        private async Task<List<ProjectMemberDto>> ToMemberPermissionDtos(Project project)
        {
            var members = await projectRepository.GetMembers(project.Id);
            var permissions = await projectRepository.GetPermissions(project.Id);
            var usernames = await userRepository.GetUsernames(members.Select(member => member.UserId).ToList());

            return members
                .Where(member => member.UserId != project.ManagerId)
                .Select(member => new ProjectMemberDto
                {
                    UserId = member.UserId,
                    Username = usernames.GetValueOrDefault(member.UserId, string.Empty),
                    AddedAt = member.AddedAt,
                    Permissions = permissions
                        .Where(permission => permission.UserId == member.UserId)
                        .Select(permission => permission.Permission)
                        .OrderBy(permission => permission)
                        .ToList()
                })
                .ToList();
        }

        private UserDto ToUserDto(User user)
        {
            var dto = mapper.Map<UserDto>(user) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "User could not be mapped to DTO.", 500);
            dto.IsMainAdmin = RoleRules.IsMainAdmin(user.Username, configuration["Admin:Username"]);
            return dto;
        }

        private RoleDto ToDto(Role role, int userCount)
        {
            var dto = mapper.Map<RoleDto>(role) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "Role could not be mapped to DTO.", 500);
            dto.UserCount = userCount;
            return dto;
        }

        private async Task<List<RolePermission>> GetCurrentRolePermissions()
        {
            var context = httpContextAccessor.HttpContext;
            var userId = UserAccessRules.GetPreparedUserId(context);

            return await RolePermissionCache.GetOrLoad(context, () => userRepository.GetRolePermissions(userId));
        }
    }
}