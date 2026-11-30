using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class CommentRepository(AppDbContext context) : ICommentRepository
    {
        public async Task<List<TaskComment>> GetByTask(int taskId)
        {
            return await context.TaskComments
                .AsNoTracking()
                .Where(comment => comment.TaskId == taskId)
                .OrderBy(comment => comment.CreatedAt)
                .ThenBy(comment => comment.Id)
                .ToListAsync();
        }

        public async Task<TaskComment?> Get(int id)
        {
            return await context.TaskComments.FirstOrDefaultAsync(comment => comment.Id == id);
        }

        public async System.Threading.Tasks.Task Add(TaskComment comment)
        {
            context.TaskComments.Add(comment);
            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task Update(TaskComment comment)
        {
            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task Delete(TaskComment comment)
        {
            context.TaskComments.Remove(comment);
            await context.SaveChangesAsync();
        }

        // Kartlardaki yorum sayısı.
        public async Task<Dictionary<int, int>> CountByTasks(IReadOnlyCollection<int> taskIds)
        {
            if (taskIds.Count == 0)
                return new Dictionary<int, int>();

            return await context.TaskComments
                .AsNoTracking()
                .Where(comment => taskIds.Contains(comment.TaskId))
                .GroupBy(comment => comment.TaskId)
                .Select(group => new { TaskId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.TaskId, item => item.Count);
        }
    }
}
