namespace TaskAPI.Domain.Interfaces
{
    public interface IProjectSummaryRepository
    {
        Task<List<Domain.Entities.Task>> GetTasks(int projectId);
        Task<List<(int TaskId, int UserId)>> GetCandidates(int projectId);
    }
}
