using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    // Özet ekranı için projenin silinmemiş görevleri ve adaylıkları tek seferde okunur.
    public class ProjectSummaryRepository(AppDbContext context) : IProjectSummaryRepository
    {
        public async Task<List<Domain.Entities.Task>> GetTasks(int projectId)
        {
            return await context.Tasks
                .AsNoTracking()
                .Where(task => task.ProjectId == projectId)
                .ToListAsync();
        }

        public async Task<List<(int TaskId, int UserId)>> GetCandidates(int projectId)
        {
            var rows = await context.TaskCandidates
                .AsNoTracking()
                .Where(candidate => context.Tasks.Any(task => task.Id == candidate.TaskId && task.ProjectId == projectId))
                .Select(candidate => new { candidate.TaskId, candidate.UserId })
                .ToListAsync();

            return rows.Select(row => (row.TaskId, row.UserId)).ToList();
        }
    }
}
