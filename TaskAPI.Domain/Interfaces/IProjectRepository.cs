using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Interfaces
{
    public interface IProjectRepository
    {
        Task<bool> Add(Project project, DateTime now);
        Task<ProjectSaveResult> Update(Project project, DateTime now, bool adjustTasks, int userId);
        Task<Project?> Get(int id);
        Task<List<Project>> GetAll(int userId, bool includeAll);
        Task<bool> HasPersonalProject(int ownerId);
        Task<bool> IsMember(int projectId, int userId);
        Task<HashSet<int>> GetMemberProjectIds(int userId);
        Task<Dictionary<int, DateTime>> GetMemberships(int userId);
        Task<Dictionary<int, (int Total, int Completed)>> GetTaskCounts(IReadOnlyCollection<int> projectIds);
        Task<bool> SetClosed(int projectId, DateTime? closedAt);
        Task<List<ProjectMember>> GetMembers(int projectId);
        System.Threading.Tasks.Task AddMember(ProjectMember member);
        Task<bool> RemoveMember(int projectId, int userId);
        Task<bool> TransferManager(Project project, int newManagerId, DateTime now);
        Task<List<Project>> GetManaged(int userId, bool includeAll);
        Task<List<ProjectMemberPermission>> GetPermissions(int projectId);
        Task<Dictionary<int, HashSet<ProjectPermission>>> GetUserPermissions(int userId);
        Task<bool> SetMemberPermissions(int projectId, int userId, IReadOnlyCollection<ProjectPermission> permissions);
    }
}