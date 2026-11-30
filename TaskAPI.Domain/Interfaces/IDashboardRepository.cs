using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Interfaces
{
    public interface IDashboardRepository
    {
        Task<List<Project>> GetUserProjects(int userId);
        // assigneeId null: projelerdeki bütün görevler (yönettiğim projeler görünümü).
        Task<Dictionary<TaskState, int>> CountAssignedByState(int? assigneeId, IReadOnlyCollection<int> projectIds);
        Task<int> CountOverdue(int? assigneeId, IReadOnlyCollection<int> projectIds, DateTime now);
        Task<List<Domain.Entities.Task>> GetUpcoming(int? assigneeId, IReadOnlyCollection<int> projectIds, int take);
        Task<(List<Domain.Entities.Task> Tasks, int TotalCount)> GetCandidateTasks(int userId, IReadOnlyCollection<int> projectIds, int take);
    }
}
