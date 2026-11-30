using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class AttachmentRepository(AppDbContext context) : IAttachmentRepository
    {
        public async Task<List<TaskAttachment>> GetByTask(int taskId)
        {
            return await context.TaskAttachments
                .AsNoTracking()
                .Where(attachment => attachment.TaskId == taskId)
                .OrderByDescending(attachment => attachment.CreatedAt)
                .ThenByDescending(attachment => attachment.Id)
                .ToListAsync();
        }

        public async Task<TaskAttachment?> Get(int id)
        {
            return await context.TaskAttachments.FirstOrDefaultAsync(attachment => attachment.Id == id);
        }

        public async Task<int> Count(int taskId)
        {
            return await context.TaskAttachments.CountAsync(attachment => attachment.TaskId == taskId);
        }

        public async System.Threading.Tasks.Task Add(TaskAttachment attachment)
        {
            context.TaskAttachments.Add(attachment);
            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task Delete(TaskAttachment attachment)
        {
            context.TaskAttachments.Remove(attachment);
            await context.SaveChangesAsync();
        }

        public async Task<Dictionary<int, int>> CountByTasks(IReadOnlyCollection<int> taskIds)
        {
            if (taskIds.Count == 0)
                return new Dictionary<int, int>();

            return await context.TaskAttachments
                .AsNoTracking()
                .Where(attachment => taskIds.Contains(attachment.TaskId))
                .GroupBy(attachment => attachment.TaskId)
                .Select(group => new { TaskId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.TaskId, item => item.Count);
        }
    }
}
