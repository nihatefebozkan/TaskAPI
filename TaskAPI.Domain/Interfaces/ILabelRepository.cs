using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface ILabelRepository
    {
        Task<List<ProjectLabel>> GetByProject(int projectId);
        Task<ProjectLabel?> Get(int id);
        System.Threading.Tasks.Task Add(ProjectLabel label);
        System.Threading.Tasks.Task Update(ProjectLabel label);
        System.Threading.Tasks.Task Delete(ProjectLabel label);
        Task<Dictionary<int, int>> CountTasks(int projectId);
        Task<Dictionary<int, List<int>>> GetTaskLabelIds(IReadOnlyCollection<int> taskIds);
        System.Threading.Tasks.Task SetTaskLabels(int taskId, IReadOnlyCollection<int> labelIds);
    }
}
