using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface ISubTaskRepository
    {
        Task<List<SubTask>> GetByTask(int taskId);
        Task<SubTask?> Get(int id);
        System.Threading.Tasks.Task Add(SubTask subTask);
        System.Threading.Tasks.Task Update(SubTask subTask);
        System.Threading.Tasks.Task Delete(SubTask subTask);
        Task<Dictionary<int, (int Total, int Done)>> CountByTasks(IReadOnlyCollection<int> taskIds);
    }
}
