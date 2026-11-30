using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    public class ProjectService(
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        IMapper mapper,
        ILogger<ProjectService> logger,
        INotificationService notificationService,
        IProjectColumnRepository columnRepository,
        IProjectSummaryRepository summaryRepository,
        IHttpContextAccessor httpContextAccessor) : IProjectService
    {
        public async Task<ProjectDto> Add(ProjectDto dto)
        {
            return await MethodExecutor.ExecuteAsync<ProjectDto>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    var rolePermissions = await GetCurrentRolePermissions(userId);
                    ProjectAccessRules.EnsureCanCreate(RoleRules.ResolveEffectivePermissions(rolePermissions), dto.IsPersonal);

                    var now = DateTime.UtcNow;
                    var name = ProjectRules.NormalizeName(dto.Name);
                    var description = ProjectRules.NormalizeDescription(dto.Description);
                    ProjectRules.EnsureDates(dto.StartDate, dto.EndDate, now);

                    if (dto.IsPersonal)
                        ProjectRules.EnsureNoPersonalProject(await projectRepository.HasPersonalProject(userId));

                    var project = new Project(name, description, now)
                    {
                        StartDate = dto.StartDate,
                        EndDate = dto.EndDate,
                        ManagerId = userId,
                        OwnerId = userId,
                        IsPersonal = dto.IsPersonal
                    };

                    ProjectRules.EnsureNameAvailable(await projectRepository.Add(project, now));
                    await columnRepository.AddDefaults(project.Id, ColumnRules.DefaultNames(System.Globalization.CultureInfo.CurrentUICulture));

                    return (await ToDtos([project], now, userId, RoleRules.IsAdmin(rolePermissions))).Single();

                }, logger, httpContextAccessor, nameof(Add));
        }

        public async Task<ProjectDto> Update(int id, ProjectDto dto, bool adjustTasks)
        {
            return await MethodExecutor.ExecuteAsync<ProjectDto>(
                async () =>
                {
                    var (project, userId, isAdmin, _) = await GetVisibleProject(id);
                    ProjectAccessRules.EnsureCanManage(project, userId, isAdmin);

                    var now = DateTime.UtcNow;
                    var name = ProjectRules.NormalizeName(dto.Name);
                    ProjectRules.EnsureDates(dto.StartDate, dto.EndDate, project.CreatedAt);
                    var description = ProjectRules.NormalizeDescription(dto.Description);
                    ProjectRules.EnsureClosedProjectUpdate(project, name, description, dto.StartDate, dto.EndDate, now);

                    project.Name = name;
                    project.Description = description;
                    project.StartDate = dto.StartDate;
                    project.EndDate = dto.EndDate;

                    ProjectRules.EnsureSaved(await projectRepository.Update(project, now, adjustTasks, userId));

                    return (await ToDtos([project], now, userId, isAdmin)).Single();

                }, logger, httpContextAccessor, nameof(Update));
        }

        public async Task<ProjectDto> Get(int id)
        {
            return await MethodExecutor.ExecuteAsync<ProjectDto>(
                async () =>
                {
                    var (project, userId, isAdmin, _) = await GetVisibleProject(id);

                    return (await ToDtos([project], DateTime.UtcNow, userId, isAdmin)).Single();

                }, logger, httpContextAccessor, nameof(Get));
        }

        public async Task<List<ProjectDto>> GetAll()
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectDto>>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var isAdmin = RoleRules.IsAdmin(await GetCurrentRolePermissions(userId));

                    var projects = await projectRepository.GetAll(userId, isAdmin);

                    return await ToDtos(projects, DateTime.UtcNow, userId, isAdmin);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        public async Task<List<ProjectMemberDto>> GetMembers(int id)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectMemberDto>>(
                async () =>
                {
                    var (project, _, _, _) = await GetVisibleProject(id);

                    return await ToMemberDtos(project);

                }, logger, httpContextAccessor, nameof(GetMembers));
        }

        public async Task<ProjectMemberDto> FindUser(int id, int userId)
        {
            return await MethodExecutor.ExecuteAsync<ProjectMemberDto>(
                async () =>
                {
                    var (project, currentUserId, isAdmin, _) = await GetVisibleProject(id);
                    ProjectAccessRules.EnsureCanManage(project, currentUserId, isAdmin);

                    var user = UserRules.RequireUser(await userRepository.GetById(userId));

                    return new ProjectMemberDto
                    {
                        UserId = user.Id,
                        Username = user.Username,
                        IsManager = project.ManagerId == user.Id
                    };

                }, logger, httpContextAccessor, nameof(FindUser));
        }

        // Üye ekleme penceresi: kullanıcıyı adıyla bulur (en fazla 10 sonuç).
        private const int SummaryListSize = 8;

        // Proje sayfası → Özet. Yönetici (ve admin) proje geneli, üye kendi işleri.
        public async Task<ProjectSummaryDto> GetSummary(int id)
        {
            return await MethodExecutor.ExecuteAsync<ProjectSummaryDto>(
                async () =>
                {
                    var (project, userId, isAdmin, _) = await GetVisibleProject(id);
                    var canManage = ProjectAccessRules.CanManage(project, userId, isAdmin);
                    var now = DateTime.UtcNow;

                    var columns = await columnRepository.GetByProject(project.Id);
                    var tasks = await summaryRepository.GetTasks(project.Id);
                    var candidates = await summaryRepository.GetCandidates(project.Id);
                    var candidateTaskIds = candidates.Select(item => item.TaskId).ToHashSet();
                    var myCandidateTaskIds = candidates.Where(item => item.UserId == userId).Select(item => item.TaskId).ToHashSet();
                    var usernames = await userRepository.GetUsernames(tasks
                        .SelectMany(task => new[] { task.AssigneeId, task.UpdatedById })
                        .OfType<int>()
                        .Distinct()
                        .ToList());
                    var columnNames = columns.ToDictionary(column => column.Id, column => column.Name);

                    bool IsOverdue(Domain.Entities.Task task) => task.State != TaskState.Completed && task.DueDate < now;

                    SummaryTaskDto ToItem(Domain.Entities.Task task) => new()
                    {
                        Id = task.Id,
                        Title = task.Title,
                        State = task.State,
                        ColumnName = task.ColumnId.HasValue ? columnNames.GetValueOrDefault(task.ColumnId.Value, string.Empty) : string.Empty,
                        Priority = task.Priority,
                        DueDate = task.DueDate,
                        AssigneeUsername = task.AssigneeId.HasValue ? usernames.GetValueOrDefault(task.AssigneeId.Value) : null,
                        UpdatedAt = task.UpdatedAt ?? task.CreatedAt,
                        UpdatedByUsername = task.UpdatedById.HasValue ? usernames.GetValueOrDefault(task.UpdatedById.Value) : null,
                    };

                    var completed = tasks.Count(task => task.State == TaskState.Completed);
                    var summary = new ProjectSummaryDto
                    {
                        IsManagerView = canManage,
                        TotalTasks = tasks.Count,
                        CompletedTasks = completed,
                        CompletionPercent = tasks.Count == 0 ? 0 : (int)Math.Round(completed * 100.0 / tasks.Count),
                        OverdueCount = tasks.Count(IsOverdue),
                        Columns = columns.Select((column, index) => new SummaryColumnDto
                        {
                            Id = column.Id,
                            Name = column.Name,
                            Kind = ColumnRules.KindAt(index, columns.Count),
                            Count = tasks.Count(task => task.ColumnId == column.Id),
                        }).ToList(),
                    };

                    if (canManage)
                    {
                        summary.Workload = tasks
                            .Where(task => task.AssigneeId.HasValue)
                            .GroupBy(task => task.AssigneeId!.Value)
                            .Select(group => new SummaryWorkloadDto
                            {
                                UserId = group.Key,
                                Username = usernames.GetValueOrDefault(group.Key, string.Empty),
                                Open = group.Count(task => task.State != TaskState.Completed),
                                Completed = group.Count(task => task.State == TaskState.Completed),
                                Overdue = group.Count(IsOverdue),
                            })
                            .OrderByDescending(item => item.Open)
                            .ThenBy(item => item.Username)
                            .ToList();

                        summary.Recent = tasks
                            .OrderByDescending(task => task.UpdatedAt ?? task.CreatedAt)
                            .Take(SummaryListSize)
                            .Select(ToItem)
                            .ToList();
                    }
                    else
                    {
                        summary.MyTasks = tasks
                            .Where(task => task.AssigneeId == userId)
                            .OrderBy(task => task.State == TaskState.Completed)
                            .ThenBy(task => task.DueDate)
                            .Take(SummaryListSize)
                            .Select(ToItem)
                            .ToList();

                        summary.Waiting = tasks
                            .Where(task => task.AssigneeId == null && task.State != TaskState.Completed && !candidateTaskIds.Contains(task.Id))
                            .OrderBy(task => task.DueDate)
                            .Take(SummaryListSize)
                            .Select(ToItem)
                            .ToList();

                        summary.Candidate = tasks
                            .Where(task => task.AssigneeId == null && myCandidateTaskIds.Contains(task.Id))
                            .OrderBy(task => task.DueDate)
                            .Take(SummaryListSize)
                            .Select(ToItem)
                            .ToList();
                    }

                    return summary;

                }, logger, httpContextAccessor, nameof(GetSummary));
        }

        // Pano sütunları: projeyi gören herkes okur; yalnız yönetici değiştirir.
        public async Task<List<ProjectColumnDto>> GetColumns(int id)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectColumnDto>>(
                async () =>
                {
                    var (project, _, _, _) = await GetVisibleProject(id);

                    return await ToColumnDtos(project.Id);

                }, logger, httpContextAccessor, nameof(GetColumns));
        }

        public async Task<List<ProjectColumnDto>> AddColumn(ProjectColumnDto dto)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectColumnDto>>(
                async () =>
                {
                    var project = await GetManagedOpenProject(dto.ProjectId);
                    var name = ColumnRules.NormalizeName(dto.Name);
                    var columns = await columnRepository.GetByProject(project.Id);
                    ColumnRules.EnsureUniqueName(columns, name, null);

                    // "Onay bekliyor" varsa yeni sütun onun önüne eklenir (tamamlandıdan hemen önce kalır).
                    var reviewIndex = columns.FindIndex(column => column.IsReview);
                    var position = ColumnRules.ResolveInsertPosition(dto.Order < 0 ? (reviewIndex >= 0 ? reviewIndex : null) : dto.Order, columns.Count);
                    await columnRepository.Insert(new ProjectColumn { ProjectId = project.Id, Name = name, Order = position }, DateTime.UtcNow);
                    await notificationService.ProjectChanged(project.Id);

                    return await ToColumnDtos(project.Id);

                }, logger, httpContextAccessor, nameof(AddColumn));
        }

        public async Task<List<ProjectColumnDto>> RenameColumn(int columnId, string? name)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectColumnDto>>(
                async () =>
                {
                    var existing = await columnRepository.Get(columnId);
                    var project = await GetManagedOpenProject(existing?.ProjectId ?? 0);
                    var column = ColumnRules.RequireColumn(existing, project.Id);
                    var normalizedName = ColumnRules.NormalizeName(name);
                    ColumnRules.EnsureUniqueName(await columnRepository.GetByProject(project.Id), normalizedName, column.Id);

                    await columnRepository.Rename(column.Id, normalizedName);
                    await notificationService.ProjectChanged(project.Id);

                    return await ToColumnDtos(project.Id);

                }, logger, httpContextAccessor, nameof(RenameColumn));
        }

        public async Task<List<ProjectColumnDto>> ReorderColumns(ColumnOrderDto dto)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectColumnDto>>(
                async () =>
                {
                    var project = await GetManagedOpenProject(dto.ProjectId);
                    var current = await columnRepository.GetByProject(project.Id);
                    ColumnRules.EnsureSameColumns(current, dto.ColumnIds);
                    ColumnRules.EnsureReviewBeforeLast(dto.ColumnIds.Select(id => current.First(column => column.Id == id)).ToList());

                    await columnRepository.Reorder(project.Id, dto.ColumnIds, DateTime.UtcNow);
                    await notificationService.ProjectChanged(project.Id);

                    return await ToColumnDtos(project.Id);

                }, logger, httpContextAccessor, nameof(ReorderColumns));
        }

        public async Task<List<ProjectColumnDto>> DeleteColumn(int columnId)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectColumnDto>>(
                async () =>
                {
                    var existing = await columnRepository.Get(columnId);
                    var project = await GetManagedOpenProject(existing?.ProjectId ?? 0);
                    var column = ColumnRules.RequireColumn(existing, project.Id);
                    ColumnRules.EnsureNotReview(column);
                    var columns = await columnRepository.GetByProject(project.Id);
                    var counts = await columnRepository.CountTasks(project.Id);
                    ColumnRules.EnsureCanDelete(columns.Count, counts.GetValueOrDefault(column.Id));

                    // Arada başka biri görev taşıdıysa silme yapılmaz.
                    if (!await columnRepository.Delete(column, DateTime.UtcNow))
                        ColumnRules.EnsureCanDelete(columns.Count, 1);

                    await notificationService.ProjectChanged(project.Id);

                    return await ToColumnDtos(project.Id);

                }, logger, httpContextAccessor, nameof(DeleteColumn));
        }

        private async Task<Project> GetManagedOpenProject(int id)
        {
            var (project, currentUserId, isAdmin, _) = await GetVisibleProject(id);
            ProjectAccessRules.EnsureCanManage(project, currentUserId, isAdmin);
            ProjectRules.EnsureOpen(project, DateTime.UtcNow);

            return project;
        }

        private async Task<List<ProjectColumnDto>> ToColumnDtos(int projectId)
        {
            var columns = await columnRepository.GetByProject(projectId);
            var counts = await columnRepository.CountTasks(projectId);

            return columns.Select((column, index) => new ProjectColumnDto
            {
                Id = column.Id,
                ProjectId = column.ProjectId,
                Name = column.Name,
                Order = index,
                Kind = ColumnRules.KindAt(index, columns.Count),
                TaskCount = counts.GetValueOrDefault(column.Id),
                IsReview = column.IsReview,
            }).ToList();
        }

        public async Task<List<ProjectMemberDto>> SearchUsers(int id, string? search)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectMemberDto>>(
                async () =>
                {
                    var (project, currentUserId, isAdmin, _) = await GetVisibleProject(id);
                    ProjectAccessRules.EnsureCanAddMembers(project, currentUserId, isAdmin);
                    ProjectRules.EnsureAcceptsMembers(project);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);

                    var users = await userRepository.SearchForProject(project.Id, project.ManagerId, ProjectRules.NormalizeUserSearch(search), ProjectRules.MaxUserSearchResults);

                    return users.Select(user => new ProjectMemberDto
                    {
                        UserId = user.Id,
                        Username = user.Username,
                        IsManager = false
                    }).ToList();

                }, logger, httpContextAccessor, nameof(SearchUsers));
        }

        public async Task<List<ProjectMemberDto>> AddMember(int id, int userId)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectMemberDto>>(
                async () =>
                {
                    var (project, currentUserId, isAdmin, _) = await GetVisibleProject(id);
                    ProjectAccessRules.EnsureCanManage(project, currentUserId, isAdmin);
                    ProjectRules.EnsureAcceptsMembers(project);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);

                    var user = UserRules.RequireUser(await userRepository.GetById(userId));
                    ProjectRules.EnsureCanBeAdded(project, user.Id, await projectRepository.IsMember(project.Id, user.Id));

                    await projectRepository.AddMember(new ProjectMember { ProjectId = project.Id, UserId = user.Id, AddedAt = DateTime.UtcNow });
                    await notificationService.Notify([user.Id], NotificationType.AddedToProject, project, null, currentUserId);

                    return await ToMemberDtos(project);

                }, logger, httpContextAccessor, nameof(AddMember));
        }

        public async Task<bool> Leave(int id)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var (project, userId, _, isMember) = await GetVisibleProject(id);
                    ProjectRules.EnsureCanLeave(project, userId, isMember);

                    ProjectRules.EnsureMembersUnchanged(await projectRepository.RemoveMember(project.Id, userId));
                    await notificationService.Notify([project.ManagerId], NotificationType.MemberLeft, project, null, userId);

                    return true;

                }, logger, httpContextAccessor, nameof(Leave));
        }

        // Yönetici bir üyeyi projeden çıkarır: görevleri atanmamışa döner, adaylıkları silinir.
        public async Task<List<ProjectMemberDto>> RemoveMember(int id, int userId)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectMemberDto>>(
                async () =>
                {
                    var (project, currentUserId, isAdmin, _) = await GetVisibleProject(id);
                    ProjectAccessRules.EnsureCanManage(project, currentUserId, isAdmin);
                    ProjectRules.EnsureAcceptsMembers(project);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    ProjectRules.EnsureCanRemove(project, userId, await projectRepository.IsMember(project.Id, userId));

                    ProjectRules.EnsureMembersUnchanged(await projectRepository.RemoveMember(project.Id, userId));
                    await notificationService.Notify([userId], NotificationType.RemovedFromProject, project, null, currentUserId);
                    await notificationService.ProjectChanged(project.Id);

                    return await ToMemberDtos(project);

                }, logger, httpContextAccessor, nameof(RemoveMember));
        }

        // Elle kapatma: proje salt okunur olur (bitiş tarihi beklenmez).
        public async Task<ProjectDto> Close(int id)
        {
            return await MethodExecutor.ExecuteAsync<ProjectDto>(
                async () =>
                {
                    var (project, userId, isAdmin, _) = await GetVisibleProject(id);
                    ProjectAccessRules.EnsureCanManage(project, userId, isAdmin);

                    var now = DateTime.UtcNow;
                    ProjectRules.EnsureCanClose(project, now);

                    ProjectRules.EnsureProjectSaved(await projectRepository.SetClosed(project.Id, now));
                    project.ClosedAt = now;
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([project], now, userId, isAdmin)).Single();

                }, logger, httpContextAccessor, nameof(Close));
        }

        public async Task<ProjectDto> Reopen(int id)
        {
            return await MethodExecutor.ExecuteAsync<ProjectDto>(
                async () =>
                {
                    var (project, userId, isAdmin, _) = await GetVisibleProject(id);
                    ProjectAccessRules.EnsureCanManage(project, userId, isAdmin);
                    ProjectRules.EnsureCanReopen(project);

                    ProjectRules.EnsureProjectSaved(await projectRepository.SetClosed(project.Id, null));
                    project.ClosedAt = null;
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([project], DateTime.UtcNow, userId, isAdmin)).Single();

                }, logger, httpContextAccessor, nameof(Reopen));
        }

        // Kullanıcı detayı: kullanıcının projeleri ve yetkileri tek istekte.
        // Admin olmayan, yalnız kendisinin de gördüğü projeleri görür.
        public async Task<List<UserProjectDto>> GetUserProjects(int userId)
        {
            return await MethodExecutor.ExecuteAsync<List<UserProjectDto>>(
                async () =>
                {
                    var currentUserId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var isAdmin = RoleRules.IsAdmin(await GetCurrentRolePermissions(currentUserId));
                    var user = UserRules.RequireUser(await userRepository.GetById(userId));

                    // Başkasının kişisel projesi kullanıcı detayında da görünmez.
                    var projects = (await projectRepository.GetAll(user.Id, false))
                        .Where(project => !project.IsPersonal || currentUserId == user.Id)
                        .ToList();

                    if (!isAdmin && currentUserId != user.Id)
                    {
                        var visibleIds = (await projectRepository.GetAll(currentUserId, false)).Select(project => project.Id).ToHashSet();
                        projects = projects.Where(project => visibleIds.Contains(project.Id)).ToList();
                    }

                    var memberships = await projectRepository.GetMemberships(user.Id);
                    var permissions = await projectRepository.GetUserPermissions(user.Id);
                    var now = DateTime.UtcNow;

                    return projects
                        .Select(project =>
                        {
                            var isManager = project.ManagerId == user.Id;

                            return new UserProjectDto
                            {
                                ProjectId = project.Id,
                                Name = project.Name,
                                IsPersonal = project.IsPersonal,
                                IsClosed = ProjectRules.IsClosed(project, now),
                                IsManager = isManager,
                                AddedAt = isManager
                                    ? ProjectRules.ManagerSince(project)
                                    : memberships.TryGetValue(project.Id, out var addedAt) ? addedAt : (DateTime?)null,
                                Permissions = isManager
                                    ? new List<ProjectPermission>()
                                    : permissions.GetValueOrDefault(project.Id)?.OrderBy(permission => permission).ToList() ?? new List<ProjectPermission>()
                            };
                        })
                        .OrderByDescending(item => item.IsManager)
                        .ThenBy(item => item.Name)
                        .ToList();

                }, logger, httpContextAccessor, nameof(GetUserProjects));
        }

        public async Task<ProjectDto> TransferManager(int id, int userId)
        {
            return await MethodExecutor.ExecuteAsync<ProjectDto>(
                async () =>
                {
                    var (project, currentUserId, isAdmin, _) = await GetVisibleProject(id);
                    ProjectAccessRules.EnsureCanManage(project, currentUserId, isAdmin);
                    ProjectRules.EnsureAcceptsMembers(project);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);

                    var user = UserRules.RequireUser(await userRepository.GetById(userId));
                    ProjectRules.EnsureCanReceiveManagement(await projectRepository.IsMember(project.Id, user.Id));

                    var now = DateTime.UtcNow;
                    ProjectRules.EnsureNameAvailable(await projectRepository.TransferManager(project, user.Id, now));

                    return (await ToDtos([project], now, currentUserId, isAdmin)).Single();

                }, logger, httpContextAccessor, nameof(TransferManager));
        }

        private async Task<(Project Project, int UserId, bool IsAdmin, bool IsMember)> GetVisibleProject(int id)
        {
            var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
            var isAdmin = RoleRules.IsAdmin(await GetCurrentRolePermissions(userId));
            var isMember = await projectRepository.IsMember(id, userId);
            var project = ProjectAccessRules.RequireVisible(await projectRepository.Get(id), userId, isAdmin, isMember);

            return (project, userId, isAdmin, isMember);
        }

        private async Task<List<ProjectDto>> ToDtos(List<Project> projects, DateTime now, int userId, bool isAdmin)
        {
            var managerIds = projects.Select(project => project.ManagerId).Distinct().ToList();
            var usernames = await userRepository.GetUsernames(managerIds);
            var memberProjectIds = await projectRepository.GetMemberProjectIds(userId);
            var projectPermissions = await projectRepository.GetUserPermissions(userId);
            var taskCounts = await projectRepository.GetTaskCounts(projects.Select(project => project.Id).ToList());
            var dtos = new List<ProjectDto>();

            foreach (var project in projects)
            {
                var dto = mapper.Map<ProjectDto>(project) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "Project could not be mapped to DTO.", 500);

                dto.ManagerUsername = usernames.GetValueOrDefault(project.ManagerId, string.Empty);
                dto.IsClosed = ProjectRules.IsClosed(project, now);
                (dto.TaskCount, dto.CompletedCount) = taskCounts.GetValueOrDefault(project.Id);
                dto.CanManage = ProjectAccessRules.CanManage(project, userId, isAdmin);
                dto.IsMember = memberProjectIds.Contains(project.Id);
                dto.MyPermissions = ProjectAccessRules.ResolvePermissions(dto.CanManage, projectPermissions.GetValueOrDefault(project.Id));
                dtos.Add(dto);
            }

            return dtos;
        }

        private async Task<List<ProjectMemberDto>> ToMemberDtos(Project project)
        {
            var members = await projectRepository.GetMembers(project.Id);
            var userIds = members.Select(member => member.UserId).Append(project.ManagerId).Distinct().ToList();
            var usernames = await userRepository.GetUsernames(userIds);

            var dtos = new List<ProjectMemberDto>
            {
                new()
                {
                    UserId = project.ManagerId,
                    Username = usernames.GetValueOrDefault(project.ManagerId, string.Empty),
                    IsManager = true,
                    AddedAt = ProjectRules.ManagerSince(project)
                }
            };

            dtos.AddRange(members
                .Where(member => member.UserId != project.ManagerId)
                .Select(member => new ProjectMemberDto
                {
                    UserId = member.UserId,
                    Username = usernames.GetValueOrDefault(member.UserId, string.Empty),
                    IsManager = false,
                    AddedAt = member.AddedAt
                }));

            return dtos;
        }

        private async Task<List<RolePermission>> GetCurrentRolePermissions(int userId)
        {
            return await RolePermissionCache.GetOrLoad(httpContextAccessor.HttpContext, () => userRepository.GetRolePermissions(userId));
        }
    }
}