using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class SubTaskRepository(AppDbContext context) : ISubTaskRepository
    {
        public async Task<List<SubTask>> GetByTask(int taskId)
        {
            return await context.SubTasks
                .AsNoTracking()
                .Where(subTask => subTask.TaskId == taskId)
                .OrderBy(subTask => subTask.Order)
                .ThenBy(subTask => subTask.Id)
                .ToListAsync();
        }

        public async Task<SubTask?> Get(int id)
        {
            return await context.SubTasks.FirstOrDefaultAsync(subTask => subTask.Id == id);
        }

        public async System.Threading.Tasks.Task Add(SubTask subTask)
        {
            context.SubTasks.Add(subTask);
            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task Update(SubTask subTask)
        {
            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task Delete(SubTask subTask)
        {
            context.SubTasks.Remove(subTask);
            await context.SaveChangesAsync();
        }

        // Kartlardaki "2/5" ilerlemesi.
        public async Task<Dictionary<int, (int Total, int Done)>> CountByTasks(IReadOnlyCollection<int> taskIds)
        {
            if (taskIds.Count == 0)
                return new Dictionary<int, (int Total, int Done)>();

            var counts = await context.SubTasks
                .AsNoTracking()
                .Where(subTask => taskIds.Contains(subTask.TaskId))
                .GroupBy(subTask => subTask.TaskId)
                .Select(group => new { TaskId = group.Key, Total = group.Count(), Done = group.Count(subTask => subTask.IsDone) })
                .ToListAsync();

            return counts.ToDictionary(item => item.TaskId, item => (item.Total, item.Done));
        }
    }
}
