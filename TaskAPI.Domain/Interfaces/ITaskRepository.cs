using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface ITaskRepository
    {
        Task<Domain.Entities.Task> Add(Domain.Entities.Task task, IReadOnlyCollection<int> candidateIds);
        Task<Domain.Entities.Task> Update(Domain.Entities.Task task, IReadOnlyCollection<int>? candidateIds);
        Task<Domain.Entities.Task?> Get(int id);
        Task<List<TaskAPI.Domain.Entities.Task>> GetAll(TaskFilterDto filter);
        Task<Domain.Entities.Task> Delete(Domain.Entities.Task task);
        Task<List<TaskAPI.Domain.Entities.Task>> GetDeleted(int projectId);
        Task<Domain.Entities.Task?> GetDeletedById(int id);
        Task<Dictionary<int, List<int>>> GetCandidateIds(IReadOnlyCollection<int> taskIds);
        Task<bool> Take(int taskId, int userId, DateTime now, int columnId, Domain.Enums.TaskState state);
        Task<bool> Release(int taskId, int assigneeId, int userId, DateTime now, int columnId, Domain.Enums.TaskState state);
        Task<(List<Domain.Entities.Task> Tasks, int TotalCount)> GetAllForAdmin(AdminTaskFilterDto filter, int viewerId);
        Task<List<Domain.Entities.Project>> GetProjects(IReadOnlyCollection<int> projectIds);
        // Projede verilen numaralı görevler (silinmemiş): numara → (Id, başlık).
        Task<Dictionary<int, (int Id, string Title)>> GetByNumbers(int projectId, IReadOnlyCollection<int> numbers);
    }
}