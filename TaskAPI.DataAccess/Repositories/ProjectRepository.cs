using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using TaskAPI.Core.Exceptions;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class ProjectRepository(AppDbContext context) : IProjectRepository
    {
        private const int DeadlockErrorNumber = 1205;

        public async Task<bool> Add(Project project, DateTime now)
        {
            return await RunSerializable(async () =>
            {
                if (await IsNameInUse(project, now))
                    return false;

                context.Projects.Add(project);
                await context.SaveChangesAsync();

                return true;
            });
        }

        public async Task<ProjectSaveResult> Update(Project project, DateTime now, bool adjustTasks, int userId)
        {
            return await RunSerializable(async () =>
            {
                if (await IsNameInUse(project, now))
                    return ProjectSaveResult.NameInUse;

                var projectId = project.Id;
                var startDate = project.StartDate;
                var endDate = project.EndDate;

                if (await context.Tasks.AnyAsync(task => task.ProjectId == projectId && task.StartDate < startDate))
                    return ProjectSaveResult.TasksBeforeStart;

                var exceedingTasks = context.Tasks
                    .Where(task => task.ProjectId == projectId && task.DueDate > endDate);

                if (await exceedingTasks.AnyAsync())
                {
                    if (!adjustTasks)
                        return ProjectSaveResult.TasksExceedEnd;

                    await exceedingTasks.ExecuteUpdateAsync(setters => setters
                        .SetProperty(task => task.StartDate, task => task.StartDate > endDate ? endDate : task.StartDate)
                        .SetProperty(task => task.DueDate, endDate)
                        .SetProperty(task => task.UpdatedAt, (DateTime?)now)
                        .SetProperty(task => task.UpdatedById, (int?)userId));
                }

                await context.SaveChangesAsync();

                return ProjectSaveResult.Saved;
            });
        }

        public async Task<Project?> Get(int id)
        {
            return await context.Projects
                .FirstOrDefaultAsync(project => project.Id == id && project.DeletedAt == null);
        }

        public async Task<List<Project>> GetAll(int userId, bool includeAll)
        {
            return await context.Projects
                .AsNoTracking()
                .Where(project => project.DeletedAt == null &&
                                  ((includeAll && !project.IsPersonal) ||
                                   project.ManagerId == userId ||
                                   context.ProjectMembers.Any(member => member.ProjectId == project.Id && member.UserId == userId)))
                .OrderBy(project => project.EndDate)
                .ThenBy(project => project.Id)
                .ToListAsync();
        }

        public async Task<bool> HasPersonalProject(int ownerId)
        {
            return await context.Projects
                .AnyAsync(project => project.OwnerId == ownerId && project.IsPersonal && project.DeletedAt == null);
        }

        public async Task<bool> IsMember(int projectId, int userId)
        {
            return await context.ProjectMembers
                .AnyAsync(member => member.ProjectId == projectId && member.UserId == userId);
        }

        public async Task<HashSet<int>> GetMemberProjectIds(int userId)
        {
            var projectIds = await context.ProjectMembers
                .Where(member => member.UserId == userId)
                .Select(member => member.ProjectId)
                .ToListAsync();

            return projectIds.ToHashSet();
        }

        // Kullanıcının üye olduğu projeler → eklenme tarihi.
        public async Task<Dictionary<int, DateTime>> GetMemberships(int userId)
        {
            return await context.ProjectMembers
                .AsNoTracking()
                .Where(member => member.UserId == userId)
                .ToDictionaryAsync(member => member.ProjectId, member => member.AddedAt);
        }

        // Proje kartı ilerlemesi: silinmemiş görev sayısı ve tamamlananlar.
        public async Task<Dictionary<int, (int Total, int Completed)>> GetTaskCounts(IReadOnlyCollection<int> projectIds)
        {
            if (projectIds.Count == 0)
                return new Dictionary<int, (int Total, int Completed)>();

            var counts = await context.Tasks
                .AsNoTracking()
                .Where(task => projectIds.Contains(task.ProjectId))
                .GroupBy(task => task.ProjectId)
                .Select(group => new
                {
                    ProjectId = group.Key,
                    Total = group.Count(),
                    Completed = group.Count(task => task.State == TaskState.Completed)
                })
                .ToListAsync();

            return counts.ToDictionary(item => item.ProjectId, item => (item.Total, item.Completed));
        }

        public async Task<bool> SetClosed(int projectId, DateTime? closedAt)
        {
            var affectedRows = await context.Projects
                .Where(project => project.Id == projectId && project.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(project => project.ClosedAt, closedAt));

            return affectedRows == 1;
        }

        public async Task<List<ProjectMember>> GetMembers(int projectId)
        {
            return await context.ProjectMembers
                .AsNoTracking()
                .Where(member => member.ProjectId == projectId)
                .OrderBy(member => member.AddedAt)
                .ThenBy(member => member.UserId)
                .ToListAsync();
        }

        public async Task<List<Project>> GetManaged(int userId, bool includeAll)
        {
            return await context.Projects
                .AsNoTracking()
                .Where(project => project.DeletedAt == null &&
                                  !project.IsPersonal &&
                                  (includeAll || project.ManagerId == userId))
                .OrderBy(project => project.Name)
                .ThenBy(project => project.Id)
                .ToListAsync();
        }

        public async Task<List<ProjectMemberPermission>> GetPermissions(int projectId)
        {
            return await context.ProjectMemberPermissions
                .AsNoTracking()
                .Where(permission => permission.ProjectId == projectId)
                .ToListAsync();
        }

        public async Task<Dictionary<int, HashSet<ProjectPermission>>> GetUserPermissions(int userId)
        {
            var permissions = await context.ProjectMemberPermissions
                .AsNoTracking()
                .Where(permission => permission.UserId == userId)
                .ToListAsync();

            return permissions
                .GroupBy(permission => permission.ProjectId)
                .ToDictionary(group => group.Key, group => group.Select(permission => permission.Permission).ToHashSet());
        }

        public async Task<bool> SetMemberPermissions(int projectId, int userId, IReadOnlyCollection<ProjectPermission> permissions)
        {
            return await RunSerializable(async () =>
            {
                var isMember = await context.ProjectMembers
                    .AnyAsync(member => member.ProjectId == projectId && member.UserId == userId);

                if (!isMember)
                    return false;

                await context.ProjectMemberPermissions
                    .Where(permission => permission.ProjectId == projectId && permission.UserId == userId)
                    .ExecuteDeleteAsync();

                context.ProjectMemberPermissions.AddRange(permissions.Select(permission => new ProjectMemberPermission
                {
                    ProjectId = projectId,
                    UserId = userId,
                    Permission = permission
                }));

                await context.SaveChangesAsync();

                return true;
            });
        }

        public async System.Threading.Tasks.Task AddMember(ProjectMember member)
        {
            try
            {
                context.ProjectMembers.Add(member);
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException &&
                      (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                throw new TaskApiException(ErrorCodes.ProjectMemberExists, "User is already in this project.", 409, exception);
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException && sqlException.Number == 547)
            {
                throw new TaskApiException(ErrorCodes.Conflict, "Project members changed. Please try again.", 409, exception);
            }
        }

        public async Task<bool> RemoveMember(int projectId, int userId)
        {
            return await RunSerializable(async () =>
            {
                var affectedRows = await context.ProjectMembers
                    .Where(member => member.ProjectId == projectId &&
                                     member.UserId == userId &&
                                     context.Projects.Any(project => project.Id == projectId && project.ManagerId != userId))
                    .ExecuteDeleteAsync();

                if (affectedRows != 1)
                    return false;

                // Tamamlanan görevler kimin yaptığını korur; diğerleri atanmamış olarak başlangıç sütununa döner.
                var firstColumnId = await context.ProjectColumns
                    .Where(column => column.ProjectId == projectId)
                    .OrderBy(column => column.Order)
                    .Select(column => (int?)column.Id)
                    .FirstOrDefaultAsync();

                await context.Tasks
                    .Where(task => task.ProjectId == projectId && task.AssigneeId == userId && task.State != TaskState.Completed)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(task => task.AssigneeId, (int?)null)
                        .SetProperty(task => task.ColumnId, task => firstColumnId ?? task.ColumnId)
                        .SetProperty(task => task.State, TaskState.Todo));

                await context.TaskCandidates
                    .Where(candidate => candidate.UserId == userId &&
                                        context.Tasks.IgnoreQueryFilters().Any(task => task.Id == candidate.TaskId && task.ProjectId == projectId))
                    .ExecuteDeleteAsync();

                return true;
            });
        }

        public async Task<bool> TransferManager(Project project, int newManagerId, DateTime now)
        {
            var previousManagerId = project.ManagerId;

            return await RunSerializable(async () =>
            {
                var membership = await context.ProjectMembers
                    .FirstOrDefaultAsync(member => member.ProjectId == project.Id && member.UserId == newManagerId);

                if (membership is null)
                    throw new TaskApiException(ErrorCodes.Conflict, "Project members changed. Please try again.", 409);

                // Eklenme tarihleri devirde değişmez: yeni yönetici üyelik tarihini, eski yönetici yöneticilik başlangıcını taşır.
                var previousManagerSince = project.ManagerSince ?? project.CreatedAt;

                project.ManagerId = newManagerId;
                project.ManagerSince = membership.AddedAt;

                if (await IsNameInUse(project, now))
                    return false;

                context.ProjectMembers.Remove(membership);
                context.ProjectMembers.Add(new ProjectMember { ProjectId = project.Id, UserId = previousManagerId, AddedAt = previousManagerSince });

                await context.SaveChangesAsync();

                return true;
            });
        }

        private async Task<bool> IsNameInUse(Project project, DateTime now)
        {
            return await context.Projects
                .AnyAsync(other => other.Id != project.Id &&
                                   other.ManagerId == project.ManagerId &&
                                   other.Name == project.Name &&
                                   other.DeletedAt == null &&
                                   (other.IsPersonal || other.EndDate >= now));
        }

        private async Task<TResult> RunSerializable<TResult>(Func<Task<TResult>> operation)
        {
            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                var result = await operation();

                await transaction.CommitAsync();

                return result;
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException &&
                      (sqlException.Number == 2601 || sqlException.Number == 2627) &&
                      sqlException.Message.Contains("IX_Projects_OwnerId", StringComparison.Ordinal))
            {
                throw new TaskApiException(ErrorCodes.PersonalProjectExists, "You already have a personal project.", 409, exception);
            }
            catch (Exception exception)
                when ((exception as SqlException ?? exception.InnerException as SqlException)?.Number == DeadlockErrorNumber)
            {
                throw new TaskApiException(ErrorCodes.Conflict, "Projects changed. Please try again.", 409, exception);
            }
        }
    }
}