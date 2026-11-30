using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Interfaces
{
    public interface IRoleService
    {
        System.Threading.Tasks.Task EnsurePermission(AppModule module, PermissionLevel requiredLevel);
        System.Threading.Tasks.Task EnsureAdmin();
        Task<MyPermissionsDto> GetMyPermissions();
        Task<RoleDto> Add(RoleDto dto);
        Task<RoleDto> Update(int id, RoleDto dto);
        Task<RoleDto> Get(int id);
        Task<List<RoleDto>> GetAll();
        Task<bool> Delete(int id);
        Task<UserDto> SetUserRoles(int userId, List<int> roleIds);
        Task<UserDto> SetAdmin(int userId, bool isAdmin);
        Task<List<ProjectDto>> GetManagedProjects();
        Task<List<ProjectMemberDto>> GetProjectMembers(int projectId);
        Task<List<ProjectMemberDto>> SetMemberPermissions(int projectId, int userId, List<ProjectPermission> permissions);
    }
}