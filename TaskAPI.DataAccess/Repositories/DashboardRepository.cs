using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    // Gösterge paneli: kullanıcının projelerindeki görev sayıları ve listeleri tek seferde, gruplu sorgularla.
    public class DashboardRepository(AppDbContext context) : IDashboardRepository
    {
        public async Task<List<Project>> GetUserProjects(int userId)
        {
            return await context.Projects
                .AsNoTracking()
                .Where(project => project.DeletedAt == null &&
                                  (project.ManagerId == userId ||
                                   context.ProjectMembers.Any(member => member.ProjectId == project.Id && member.UserId == userId)))
                .OrderBy(project => project.Name)
                .ToListAsync();
        }

        public async Task<Dictionary<TaskState, int>> CountAssignedByState(int? assigneeId, IReadOnlyCollection<int> projectIds)
        {
            return await context.Tasks
                .AsNoTracking()
                .Where(task => (assigneeId == null || task.AssigneeId == assigneeId) && projectIds.Contains(task.ProjectId))
                .GroupBy(task => task.State)
                .Select(group => new { State = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.State, item => item.Count);
        }

        public async Task<int> CountOverdue(int? assigneeId, IReadOnlyCollection<int> projectIds, DateTime now)
        {
            return await context.Tasks
                .AsNoTracking()
                .CountAsync(task => (assigneeId == null || task.AssigneeId == assigneeId) &&
                                    projectIds.Contains(task.ProjectId) &&
                                    task.State != TaskState.Completed &&
                                    task.DueDate < now);
        }

        public async Task<List<Domain.Entities.Task>> GetUpcoming(int? assigneeId, IReadOnlyCollection<int> projectIds, int take)
        {
            return await context.Tasks
                .AsNoTracking()
                .Where(task => (assigneeId == null || task.AssigneeId == assigneeId) &&
                               projectIds.Contains(task.ProjectId) &&
                               task.State != TaskState.Completed)
                .OrderBy(task => task.DueDate)
                .ThenBy(task => task.Id)
                .Take(take)
                .ToListAsync();
        }

        public async Task<(List<Domain.Entities.Task> Tasks, int TotalCount)> GetCandidateTasks(int userId, IReadOnlyCollection<int> projectIds, int take)
        {
            var query = context.Tasks
                .AsNoTracking()
                .Where(task => task.AssigneeId == null &&
                               task.State == TaskState.Todo &&
                               projectIds.Contains(task.ProjectId) &&
                               context.TaskCandidates.Any(candidate => candidate.TaskId == task.Id && candidate.UserId == userId));

            var totalCount = await query.CountAsync();
            var tasks = await query
                .OrderBy(task => task.DueDate)
                .ThenBy(task => task.Id)
                .Take(take)
                .ToListAsync();

            return (tasks, totalCount);
        }
    }
}
