using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface IAttachmentRepository
    {
        Task<List<TaskAttachment>> GetByTask(int taskId);
        Task<TaskAttachment?> Get(int id);
        Task<int> Count(int taskId);
        System.Threading.Tasks.Task Add(TaskAttachment attachment);
        System.Threading.Tasks.Task Delete(TaskAttachment attachment);
        Task<Dictionary<int, int>> CountByTasks(IReadOnlyCollection<int> taskIds);
    }
}
