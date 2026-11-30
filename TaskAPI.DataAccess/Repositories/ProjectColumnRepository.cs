using Microsoft.EntityFrameworkCore;
using TaskAPI.Core.Rules.Business;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class ProjectColumnRepository(AppDbContext context) : IProjectColumnRepository
    {
        public async Task<List<ProjectColumn>> GetByProject(int projectId)
        {
            return await context.ProjectColumns
                .AsNoTracking()
                .Where(column => column.ProjectId == projectId)
                .OrderBy(column => column.Order)
                .ThenBy(column => column.Id)
                .ToListAsync();
        }

        public async Task<ProjectColumn?> Get(int columnId)
        {
            return await context.ProjectColumns.AsNoTracking().FirstOrDefaultAsync(column => column.Id == columnId);
        }

        // Silinmemiş görev sayıları (sütun silme kuralı ve ayar ekranı için).
        public async Task<Dictionary<int, int>> CountTasks(int projectId)
        {
            return await context.Tasks
                .AsNoTracking()
                .Where(task => task.ProjectId == projectId && task.ColumnId != null)
                .GroupBy(task => task.ColumnId!.Value)
                .Select(group => new { ColumnId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.ColumnId, item => item.Count);
        }

        public async System.Threading.Tasks.Task AddDefaults(int projectId, IReadOnlyList<string> names)
        {
            context.ProjectColumns.AddRange(names.Select((name, index) => new ProjectColumn
            {
                ProjectId = projectId,
                Name = name,
                Order = index,
            }));

            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task Insert(ProjectColumn column, DateTime now)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            await context.ProjectColumns
                .Where(item => item.ProjectId == column.ProjectId && item.Order >= column.Order)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Order, item => item.Order + 1));

            context.ProjectColumns.Add(column);
            await context.SaveChangesAsync();
            await RecomputeStates(column.ProjectId, now);

            await transaction.CommitAsync();
        }

        public async System.Threading.Tasks.Task Rename(int columnId, string name)
        {
            await context.ProjectColumns
                .Where(column => column.Id == columnId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(column => column.Name, name));
        }

        public async System.Threading.Tasks.Task Reorder(int projectId, IReadOnlyList<int> columnIds, DateTime now)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            for (var index = 0; index < columnIds.Count; index++)
            {
                var columnId = columnIds[index];
                var order = index;

                await context.ProjectColumns
                    .Where(column => column.Id == columnId && column.ProjectId == projectId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(column => column.Order, order));
            }

            await RecomputeStates(projectId, now);
            await transaction.CommitAsync();
        }

        // İçinde silinmemiş görev varsa silmez. Silinmiş görevler (geri alınabilir) ilk sütuna taşınır.
        public async Task<bool> Delete(ProjectColumn column, DateTime now)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            if (await context.Tasks.AnyAsync(task => task.ColumnId == column.Id))
                return false;

            var fallbackId = await context.ProjectColumns
                .Where(item => item.ProjectId == column.ProjectId && item.Id != column.Id)
                .OrderBy(item => item.Order)
                .Select(item => item.Id)
                .FirstAsync();

            await context.Tasks
                .IgnoreQueryFilters()
                .Where(task => task.ColumnId == column.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(task => task.ColumnId, fallbackId));

            await context.ProjectColumns.Where(item => item.Id == column.Id).ExecuteDeleteAsync();

            var remaining = await context.ProjectColumns
                .Where(item => item.ProjectId == column.ProjectId)
                .OrderBy(item => item.Order)
                .Select(item => item.Id)
                .ToListAsync();

            for (var index = 0; index < remaining.Count; index++)
            {
                var columnId = remaining[index];
                var order = index;
                await context.ProjectColumns
                    .Where(item => item.Id == columnId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Order, order));
            }

            await RecomputeStates(column.ProjectId, now);
            await transaction.CommitAsync();
            return true;
        }

        // Sütun türleri değişince görevlerin durumu ve tamamlanma tarihi yeniden yazılır.
        private async System.Threading.Tasks.Task RecomputeStates(int projectId, DateTime now)
        {
            var columns = await context.ProjectColumns
                .Where(column => column.ProjectId == projectId)
                .OrderBy(column => column.Order)
                .Select(column => column.Id)
                .ToListAsync();

            for (var index = 0; index < columns.Count; index++)
            {
                var columnId = columns[index];
                var kind = ColumnRules.KindAt(index, columns.Count);
                var tasks = context.Tasks.IgnoreQueryFilters().Where(task => task.ColumnId == columnId);

                if (kind == TaskState.Completed)
                {
                    await tasks.ExecuteUpdateAsync(setters => setters
                        .SetProperty(task => task.State, kind)
                        .SetProperty(task => task.CompletedAt, task => task.CompletedAt ?? now));
                }
                else
                {
                    await tasks.ExecuteUpdateAsync(setters => setters
                        .SetProperty(task => task.State, kind)
                        .SetProperty(task => task.CompletedAt, (DateTime?)null));
                }
            }
        }
    }
}
