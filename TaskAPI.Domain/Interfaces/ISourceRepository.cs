using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface ISourceRepository
    {
        Task<ProjectSource?> GetSource(int projectId);
        System.Threading.Tasks.Task SaveSource(ProjectSource source);
        Task<SourceSync?> GetSync(int projectId, int userId);
        System.Threading.Tasks.Task SaveSync(SourceSync sync);
        System.Threading.Tasks.Task AddSubmission(TaskSubmission submission);
        System.Threading.Tasks.Task UpdateSubmission(TaskSubmission submission);
        Task<TaskSubmission?> GetSubmission(int id);
        Task<List<TaskSubmission>> GetSubmissions(int taskId);
        Task<bool> HasPendingSubmission(int taskId);
    }
}
