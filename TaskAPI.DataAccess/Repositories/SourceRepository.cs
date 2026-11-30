using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class SourceRepository(AppDbContext context) : ISourceRepository
    {
        public async Task<ProjectSource?> GetSource(int projectId)
        {
            return await context.ProjectSources.AsNoTracking().FirstOrDefaultAsync(source => source.ProjectId == projectId);
        }

        public async System.Threading.Tasks.Task SaveSource(ProjectSource source)
        {
            var existing = await context.ProjectSources.FirstOrDefaultAsync(item => item.ProjectId == source.ProjectId);

            if (existing is null)
                context.ProjectSources.Add(source);
            else
                context.Entry(existing).CurrentValues.SetValues(source);

            await context.SaveChangesAsync();
        }

        public async Task<SourceSync?> GetSync(int projectId, int userId)
        {
            return await context.SourceSyncs.AsNoTracking()
                .FirstOrDefaultAsync(sync => sync.ProjectId == projectId && sync.UserId == userId);
        }

        public async System.Threading.Tasks.Task SaveSync(SourceSync sync)
        {
            var existing = await context.SourceSyncs
                .FirstOrDefaultAsync(item => item.ProjectId == sync.ProjectId && item.UserId == sync.UserId);

            if (existing is null)
                context.SourceSyncs.Add(sync);
            else
                context.Entry(existing).CurrentValues.SetValues(sync);

            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task AddSubmission(TaskSubmission submission)
        {
            context.TaskSubmissions.Add(submission);
            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task UpdateSubmission(TaskSubmission submission)
        {
            context.TaskSubmissions.Update(submission);
            await context.SaveChangesAsync();
        }

        public async Task<TaskSubmission?> GetSubmission(int id)
        {
            return await context.TaskSubmissions.AsNoTracking().FirstOrDefaultAsync(submission => submission.Id == id);
        }

        public async Task<List<TaskSubmission>> GetSubmissions(int taskId)
        {
            return await context.TaskSubmissions
                .AsNoTracking()
                .Where(submission => submission.TaskId == taskId)
                .OrderByDescending(submission => submission.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> HasPendingSubmission(int taskId)
        {
            return await context.TaskSubmissions.AnyAsync(submission => submission.TaskId == taskId && submission.Status == Domain.Enums.SubmissionStatus.Pending);
        }
    }
}
