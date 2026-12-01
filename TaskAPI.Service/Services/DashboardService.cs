using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    public class DashboardService(
        IDashboardRepository dashboardRepository,
        ILogger<DashboardService> logger,
        IHttpContextAccessor httpContextAccessor) : IDashboardService
    {
        private const int ListSize = 8;

        // Kullanıcının yönetici ya da üye olduğu projeler; projectId verilirse yalnız o proje.
        public async Task<DashboardSummaryDto> GetSummary(int? projectId, bool managed)
        {
            return await MethodExecutor.ExecuteAsync<DashboardSummaryDto>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var allProjects = await dashboardRepository.GetUserProjects(userId);
                    var hasManaged = allProjects.Any(project => project.ManagerId == userId);
                    var managedView = managed && hasManaged;
                    var projects = managedView ? allProjects.Where(project => project.ManagerId == userId).ToList() : allProjects;
                    int? assigneeId = managedView ? null : userId;
                    var projectNames = projects.ToDictionary(project => project.Id, project => project.Name);

                    if (projectId.HasValue && !projectNames.ContainsKey(projectId.Value))
                        throw new TaskApiException(ErrorCodes.ProjectNotFound, "Project not found.", 404);

                    var projectIds = projectId.HasValue ? [projectId.Value] : projectNames.Keys.ToList();
                    var now = DateTime.UtcNow;

                    var counts = await dashboardRepository.CountAssignedByState(assigneeId, projectIds);
                    var overdue = await dashboardRepository.CountOverdue(assigneeId, projectIds, now);
                    var upcoming = await dashboardRepository.GetUpcoming(assigneeId, projectIds, ListSize);
                    var (candidates, candidateCount) = await dashboardRepository.GetCandidateTasks(userId, projectIds, ListSize);

                    DashboardTaskDto ToDto(Domain.Entities.Task task) => new()
                    {
                        Id = task.Id,
                        Number = task.Number,
                        Title = task.Title,
                        ProjectId = task.ProjectId,
                        ProjectName = projectNames.GetValueOrDefault(task.ProjectId, string.Empty),
                        DueDate = task.DueDate,
                        State = task.State,
                        Priority = task.Priority,
                    };

                    return new DashboardSummaryDto
                    {
                        ProjectCount = projects.Count,
                        HasManagedProjects = hasManaged,
                        IsManagedView = managedView,
                        TodoCount = counts.GetValueOrDefault(TaskState.Todo),
                        InProgressCount = counts.GetValueOrDefault(TaskState.InProgress),
                        CompletedCount = counts.GetValueOrDefault(TaskState.Completed),
                        OverdueCount = overdue,
                        CandidateCount = candidateCount,
                        Upcoming = upcoming.Select(ToDto).ToList(),
                        Candidates = candidates.Select(ToDto).ToList(),
                        Projects = projects.Select(project => new DashboardProjectDto { Id = project.Id, Name = project.Name }).ToList(),
                    };

                }, logger, httpContextAccessor, nameof(GetSummary));
        }
    }
}
