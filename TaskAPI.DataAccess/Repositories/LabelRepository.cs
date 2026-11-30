using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using TaskAPI.Core.Exceptions;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class LabelRepository(AppDbContext context) : ILabelRepository
    {
        public async Task<List<ProjectLabel>> GetByProject(int projectId)
        {
            return await context.ProjectLabels
                .AsNoTracking()
                .Where(label => label.ProjectId == projectId)
                .OrderBy(label => label.Name)
                .ThenBy(label => label.Id)
                .ToListAsync();
        }

        public async Task<ProjectLabel?> Get(int id)
        {
            return await context.ProjectLabels.FirstOrDefaultAsync(label => label.Id == id);
        }

        public async System.Threading.Tasks.Task Add(ProjectLabel label)
        {
            context.ProjectLabels.Add(label);
            await Save();
        }

        public async System.Threading.Tasks.Task Update(ProjectLabel label)
        {
            await Save();
        }

        // Etiket silinince görevlerdeki bağlantıları da kalkar (tek işlemde).
        public async System.Threading.Tasks.Task Delete(ProjectLabel label)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            await context.TaskLabels
                .Where(taskLabel => taskLabel.LabelId == label.Id)
                .ExecuteDeleteAsync();

            context.ProjectLabels.Remove(label);
            await context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // Etiket başına silinmemiş görev sayısı.
        public async Task<Dictionary<int, int>> CountTasks(int projectId)
        {
            return await context.TaskLabels
                .AsNoTracking()
                .Where(taskLabel => context.Tasks.Any(task => task.Id == taskLabel.TaskId && task.ProjectId == projectId))
                .GroupBy(taskLabel => taskLabel.LabelId)
                .Select(group => new { LabelId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.LabelId, item => item.Count);
        }

        public async Task<Dictionary<int, List<int>>> GetTaskLabelIds(IReadOnlyCollection<int> taskIds)
        {
            if (taskIds.Count == 0)
                return new Dictionary<int, List<int>>();

            var rows = await context.TaskLabels
                .AsNoTracking()
                .Where(taskLabel => taskIds.Contains(taskLabel.TaskId))
                .ToListAsync();

            return rows
                .GroupBy(taskLabel => taskLabel.TaskId)
                .ToDictionary(group => group.Key, group => group.Select(taskLabel => taskLabel.LabelId).OrderBy(id => id).ToList());
        }

        public async System.Threading.Tasks.Task SetTaskLabels(int taskId, IReadOnlyCollection<int> labelIds)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            await context.TaskLabels
                .Where(taskLabel => taskLabel.TaskId == taskId)
                .ExecuteDeleteAsync();

            context.TaskLabels.AddRange(labelIds.Distinct().Select(labelId => new TaskLabel { TaskId = taskId, LabelId = labelId }));
            await Save();

            await transaction.CommitAsync();
        }

        private async System.Threading.Tasks.Task Save()
        {
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException &&
                      (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                throw new TaskApiException(ErrorCodes.LabelNameInUse, "Another label already has this name.", 409, exception);
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException && sqlException.Number == 547)
            {
                throw new TaskApiException(ErrorCodes.Conflict, "Labels changed. Please try again.", 409, exception);
            }
        }
    }
}
