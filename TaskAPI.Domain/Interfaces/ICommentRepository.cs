using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface ICommentRepository
    {
        Task<List<TaskComment>> GetByTask(int taskId);
        Task<TaskComment?> Get(int id);
        System.Threading.Tasks.Task Add(TaskComment comment);
        System.Threading.Tasks.Task Update(TaskComment comment);
        System.Threading.Tasks.Task Delete(TaskComment comment);
        Task<Dictionary<int, int>> CountByTasks(IReadOnlyCollection<int> taskIds);
    }
}
