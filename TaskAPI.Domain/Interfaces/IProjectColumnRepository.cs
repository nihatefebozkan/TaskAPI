using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface IProjectColumnRepository
    {
        Task<List<ProjectColumn>> GetByProject(int projectId);
        Task<ProjectColumn?> Get(int columnId);
        Task<Dictionary<int, int>> CountTasks(int projectId);
        System.Threading.Tasks.Task AddDefaults(int projectId, IReadOnlyList<string> names);
        System.Threading.Tasks.Task Insert(ProjectColumn column, DateTime now);
        System.Threading.Tasks.Task Rename(int columnId, string name);
        System.Threading.Tasks.Task Reorder(int projectId, IReadOnlyList<int> columnIds, DateTime now);
        Task<bool> Delete(ProjectColumn column, DateTime now);
    }
}
