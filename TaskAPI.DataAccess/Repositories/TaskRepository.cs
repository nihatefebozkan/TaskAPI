using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class TaskRepository : ITaskRepository
    {
        private readonly AppDbContext _context;
        public TaskRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<Domain.Entities.Task> Add(Domain.Entities.Task task, IReadOnlyCollection<int> candidateIds)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Numara projenin sayacından tek bir atomik güncellemeyle alınır; aynı anda açılan iki görev aynı numarayı alamaz.
            task.Number = (await _context.Database
                .SqlQuery<int>($"UPDATE [Projects] SET [NextTaskNumber] = [NextTaskNumber] + 1 OUTPUT deleted.[NextTaskNumber] AS [Value] WHERE [Id] = {task.ProjectId}")
                .ToListAsync()).Single();

            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            _context.TaskCandidates.AddRange(candidateIds.Select(userId => new Domain.Entities.TaskCandidate { TaskId = task.Id, UserId = userId }));
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
            return task;
        }

        public async Task<Dictionary<int, (int Id, string Title)>> GetByNumbers(int projectId, IReadOnlyCollection<int> numbers)
        {
            if (numbers.Count == 0)
                return [];

            var list = numbers.Distinct().ToList();
            var tasks = await _context.Tasks
                .AsNoTracking()
                .Where(task => task.ProjectId == projectId && list.Contains(task.Number))
                .Select(task => new { task.Id, task.Number, task.Title })
                .ToListAsync();

            return tasks.ToDictionary(task => task.Number, task => (task.Id, task.Title));
        }

        public async Task<Domain.Entities.Task> Update(Domain.Entities.Task task, IReadOnlyCollection<int>? candidateIds)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();

            if (candidateIds is not null)
            {
                await _context.TaskCandidates
                    .Where(candidate => candidate.TaskId == task.Id)
                    .ExecuteDeleteAsync();

                _context.TaskCandidates.AddRange(candidateIds.Select(userId => new Domain.Entities.TaskCandidate { TaskId = task.Id, UserId = userId }));
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return task;
        }
        public async Task<Domain.Entities.Task?> Get(int id)
        {
            return await _context.Tasks
                .FirstOrDefaultAsync(task => task.Id == id);
        }
        public async Task<List<TaskAPI.Domain.Entities.Task>> GetAll(TaskFilterDto filter)
        {
            var query = _context.Tasks
                .AsNoTracking()
                .Where(task => task.ProjectId == filter.ProjectId);

            if (filter.State.HasValue)
                query = query.Where(task => task.State == filter.State.Value);

            if (filter.Priority.HasValue)
                query = query.Where(task => task.Priority == filter.Priority.Value);

            if (filter.StartDateFrom.HasValue)
                query = query.Where(task => task.StartDate >= filter.StartDateFrom.Value);

            if (filter.StartDateTo.HasValue)
                query = query.Where(task => task.StartDate <= filter.StartDateTo.Value);

            if (filter.DueDateFrom.HasValue)
                query = query.Where(task => task.DueDate >= filter.DueDateFrom.Value);

            if (filter.DueDateTo.HasValue)
                query = query.Where(task => task.DueDate <= filter.DueDateTo.Value);

            return await query
                .OrderBy(task => task.DueDate)
                .ThenBy(task => task.Id)
                .ToListAsync();
        }
        public async Task<List<TaskAPI.Domain.Entities.Task>> GetDeleted(int projectId)
        {
            return await _context.Tasks
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(task => task.ProjectId == projectId && task.DeletedAt != null)
                .OrderByDescending(task => task.DeletedAt)
                .ThenBy(task => task.Id)
                .ToListAsync();
        }
        public async Task<Domain.Entities.Task?> GetDeletedById(int id)
        {
            return await _context.Tasks
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(task => task.Id == id && task.DeletedAt != null);
        }
        public async Task<Dictionary<int, List<int>>> GetCandidateIds(IReadOnlyCollection<int> taskIds)
        {
            var candidates = await _context.TaskCandidates
                .AsNoTracking()
                .Where(candidate => taskIds.Contains(candidate.TaskId))
                .OrderBy(candidate => candidate.UserId)
                .ToListAsync();

            return candidates
                .GroupBy(candidate => candidate.TaskId)
                .ToDictionary(group => group.Key, group => group.Select(candidate => candidate.UserId).ToList());
        }
        public async Task<bool> Take(int taskId, int userId, DateTime now, int columnId, TaskState state)
        {
            var affectedRows = await _context.Tasks
                .Where(task => task.Id == taskId &&
                               task.AssigneeId == null &&
                               task.State == TaskState.Todo &&
                               _context.TaskCandidates.Any(candidate => candidate.TaskId == taskId && candidate.UserId == userId))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(task => task.AssigneeId, userId)
                    .SetProperty(task => task.ColumnId, columnId)
                    .SetProperty(task => task.State, state)
                    .SetProperty(task => task.UpdatedById, userId)
                    .SetProperty(task => task.UpdatedAt, now));

            return affectedRows == 1;
        }
        // Bırakılan görev başlangıç sütununa döner; adaylar korunur, böylece başka bir aday üstüne alabilir.
        public async Task<bool> Release(int taskId, int assigneeId, int userId, DateTime now, int columnId, TaskState state)
        {
            var affectedRows = await _context.Tasks
                .Where(task => task.Id == taskId &&
                               task.AssigneeId == assigneeId &&
                               task.State != TaskState.Completed)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(task => task.AssigneeId, (int?)null)
                    .SetProperty(task => task.ColumnId, columnId)
                    .SetProperty(task => task.State, state)
                    .SetProperty(task => task.UpdatedById, userId)
                    .SetProperty(task => task.UpdatedAt, now));

            return affectedRows == 1;
        }
        // Admin Görevler ekranı: bütün projeler, istenirse silinenler dahil; sayfalı ve sıralı.
        // Başka kullanıcıların kişisel projelerindeki görevler admin listesinde de görünmez.
        public async Task<(List<Domain.Entities.Task> Tasks, int TotalCount)> GetAllForAdmin(AdminTaskFilterDto filter, int viewerId)
        {
            var query = _context.Tasks
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(task => _context.Projects.IgnoreQueryFilters()
                    .Any(project => project.Id == task.ProjectId && (!project.IsPersonal || project.ManagerId == viewerId)));

            if (filter.OnlyDeleted)
                query = query.Where(task => task.DeletedAt != null);
            else if (!filter.IncludeDeleted)
                query = query.Where(task => task.DeletedAt == null);

            if (filter.ProjectId.HasValue)
                query = query.Where(task => task.ProjectId == filter.ProjectId.Value);

            if (filter.State.HasValue)
                query = query.Where(task => task.State == filter.State.Value);

            if (filter.Priority.HasValue)
                query = query.Where(task => task.Priority == filter.Priority.Value);

            if (filter.AssigneeId.HasValue)
                query = query.Where(task => task.AssigneeId == filter.AssigneeId.Value);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search = filter.Search.Trim();
                var number = TaskAPI.Core.Rules.Business.TaskRules.ParseTaskNumber(search);
                query = number.HasValue
                    ? query.Where(task => task.Number == number.Value || task.Title.Contains(search))
                    : query.Where(task => task.Title.Contains(search));
            }

            if (filter.DueDateFrom.HasValue)
                query = query.Where(task => task.DueDate >= filter.DueDateFrom.Value);

            if (filter.DueDateTo.HasValue)
                query = query.Where(task => task.DueDate <= filter.DueDateTo.Value);

            var totalCount = await query.CountAsync();

            var ordered = filter.SortBy switch
            {
                "title" => filter.Descending ? query.OrderByDescending(task => task.Title) : query.OrderBy(task => task.Title),
                "createdAt" => filter.Descending ? query.OrderByDescending(task => task.CreatedAt) : query.OrderBy(task => task.CreatedAt),
                "priority" => filter.Descending ? query.OrderByDescending(task => task.Priority) : query.OrderBy(task => task.Priority),
                _ => filter.Descending ? query.OrderByDescending(task => task.DueDate) : query.OrderBy(task => task.DueDate),
            };

            var tasks = await ordered
                .ThenBy(task => task.Id)
                .Skip((filter.Page - 1) * filter.Size)
                .Take(filter.Size)
                .ToListAsync();

            return (tasks, totalCount);
        }
        public async Task<List<Domain.Entities.Project>> GetProjects(IReadOnlyCollection<int> projectIds)
        {
            return await _context.Projects
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(project => projectIds.Contains(project.Id))
                .ToListAsync();
        }
        public async Task<Domain.Entities.Task> Delete(Domain.Entities.Task task)
        {
            await _context.SaveChangesAsync();
            return task;
        }
    }
}