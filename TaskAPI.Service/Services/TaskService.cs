using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    public class TaskService(
        ITaskRepository taskRepository,
        IProjectRepository projectRepository,
        IMapper mapper,
        ILogger<TaskService> logger,
        IHttpContextAccessor httpContextAccessor,
        IUserRepository userRepository,
        INotificationService notificationService,
        IProjectColumnRepository columnRepository,
        ISourceRepository sourceRepository,
        ILabelRepository labelRepository,
        ICommentRepository commentRepository,
        IAttachmentRepository attachmentRepository,
        ISubTaskRepository subTaskRepository) : ITaskService
    {
        public async Task<TaskDto> Add(TaskDto dto)
        {
            return await MethodExecutor.ExecuteAsync<TaskDto>(
                async () =>
                {
                    TaskRules.EnsureProjectId(dto.ProjectId);

                    var (project, userId, canManage) = await GetVisibleProject(dto.ProjectId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    TaskRules.EnsureTitle(dto.Title);
                    TaskRules.EnsureDescription(dto.Description);
                    TaskRules.EnsureDates(dto.StartDate, dto.DueDate);
                    TaskRules.EnsureStartNotBeforeCreation(dto.StartDate, DateTime.UtcNow);
                    TaskRules.EnsureWithinProject(dto.StartDate, dto.DueDate, project);
                    TaskRules.EnsureState(dto.State);
                    TaskRules.EnsurePriority(dto.Priority);

                    var task = mapper.Map<TaskAPI.Domain.Entities.Task>(dto) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "Task could not be mapped to domain entity.", 500);
                    task.Description = dto.Description?.Trim() ?? string.Empty;
                    var candidateIds = TaskRules.NormalizeCandidates(dto.CandidateIds);

                    task.ProjectId = project.Id;

                    var (column, state) = await ResolveColumn(project.Id, dto.ColumnId, dto.State);
                    task.ColumnId = column.Id;
                    task.State = state;
                    task.CompletedAt = state == TaskState.Completed ? DateTime.UtcNow : null;

                    if (candidateIds.Count > 0)
                    {
                        ProjectAccessRules.EnsurePermission(canManage, await GetProjectPermissions(project.Id, userId, canManage), ProjectPermission.SelectCandidates);
                        TaskRules.EnsureCandidatesAllowed(canManage ? dto.AssigneeId : null, task.State);
                        await EnsureCandidatesInProject(project, candidateIds);

                        task.AssigneeId = null;
                    }
                    else
                    {
                        TaskRules.EnsureMemberAssignee(canManage, dto.AssigneeId, userId);
                        task.AssigneeId = canManage ? await ResolveAssignee(project, dto.AssigneeId) : userId;
                    }
                    task.CreatedById = userId;

                    await taskRepository.Add(task, candidateIds);

                    await notificationService.Notify(candidateIds, NotificationType.CandidateAdded, project, task, userId);
                    if (task.AssigneeId.HasValue)
                        await notificationService.Notify([task.AssigneeId.Value], NotificationType.TaskAssigned, project, task, userId);
                    if (!canManage)
                        await notificationService.Notify([project.ManagerId], NotificationType.MemberCreatedTask, project, task, userId);
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([task], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Add));
        }

        public async Task<TaskDto> Update(int id, TaskDto dto)
        {
            return await MethodExecutor.ExecuteAsync<TaskDto>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(id);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    TaskAccessRules.EnsureCanEdit(task, userId, canManage);

                    // Hedef sütun verilmezse (eski istemci) duruma göre sütun seçilir; durum her zaman sütundan gelir.
                    var (targetColumn, targetState) = await ResolveColumn(project.Id, dto.ColumnId ?? (dto.State == task.State ? task.ColumnId : null), dto.State);
                    dto.State = targetState;

                    // Kaynağı olan projede: "Onay bekliyor"a yalnız teslimle girilir; tamamlandıya yalnız yönetici taşır.
                    if (targetColumn.Id != task.ColumnId && await sourceRepository.GetSource(project.Id) is not null)
                        SubmissionRules.EnsureManualMove(targetColumn.IsReview, targetState == TaskState.Completed && task.State != TaskState.Completed, canManage);

                    TaskRules.EnsureTitle(dto.Title);
                    TaskRules.EnsureDescription(dto.Description);
                    TaskRules.EnsureDates(dto.StartDate, dto.DueDate);
                    TaskRules.EnsureState(dto.State);
                    var projectPermissions = await GetProjectPermissions(project.Id, userId, canManage);

                    if (!ProjectAccessRules.HasPermission(canManage, projectPermissions, ProjectPermission.EditCompletedTask))
                        TaskRules.EnsureCompletedTaskUnchanged(task, dto);

                    if (dto.StartDate != task.StartDate || dto.DueDate != task.DueDate)
                    {
                        TaskRules.EnsureStartNotBeforeCreation(dto.StartDate, task.CreatedAt);
                        TaskRules.EnsureWithinProject(dto.StartDate, dto.DueDate, project);
                    }

                    var now = DateTime.UtcNow;
                    var previousAssigneeId = task.AssigneeId;
                    var previousCandidateIds = (await taskRepository.GetCandidateIds([task.Id])).GetValueOrDefault(task.Id, []);

                    List<int>? candidateIds = null;

                    if (canManage)
                    {
                        var assigneeId = await ResolveAssignee(project, dto.AssigneeId);

                        if (assigneeId.HasValue)
                        {
                            if (assigneeId != task.AssigneeId)
                                candidateIds = [];
                        }
                        else
                        {
                            candidateIds = TaskRules.NormalizeCandidates(dto.CandidateIds);

                            if (candidateIds.Count > 0)
                            {
                                TaskRules.EnsureCandidatesAllowed(null, dto.State);
                                await EnsureCandidatesInProject(project, candidateIds);
                            }
                        }

                        task.AssigneeId = assigneeId;
                    }

                    task.CompletedAt = TaskRules.ResolveCompletedAt(task.State, dto.State, task.CompletedAt, now);
                    task.Title = dto.Title!;
                    task.Description = dto.Description?.Trim() ?? string.Empty;
                    task.StartDate = dto.StartDate;
                    task.DueDate = dto.DueDate;
                    task.State = dto.State;
                    task.ColumnId = targetColumn.Id;
                    task.Priority = dto.Priority;
                    task.UpdatedById = userId;
                    task.UpdatedAt = now;

                    await taskRepository.Update(task, candidateIds);

                    if (task.AssigneeId.HasValue && task.AssigneeId != previousAssigneeId)
                        await notificationService.Notify([task.AssigneeId.Value], NotificationType.TaskAssigned, project, task, userId);
                    if (candidateIds is { Count: > 0 })
                        await notificationService.Notify(candidateIds.Except(previousCandidateIds), NotificationType.CandidateAdded, project, task, userId);
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([task], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Update));
        }

        public async Task<TaskDto?> Get(int id)
        {
            return await MethodExecutor.ExecuteAsync<TaskDto?>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(id);

                    return (await ToDtos([task], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Get));
        }

        public async Task<List<TaskDto>> GetAll(TaskFilterDto filter)
        {
            return await MethodExecutor.ExecuteAsync<List<TaskDto>>(
                async () =>
                {
                    TaskRules.EnsureProjectId(filter.ProjectId);

                    var (project, userId, canManage) = await GetVisibleProject(filter.ProjectId);

                    if (filter.State.HasValue)
                        TaskRules.EnsureState(filter.State.Value);

                    if (filter.Priority.HasValue)
                        TaskRules.EnsurePriority(filter.Priority.Value);

                    TaskRules.EnsureFilterDateRange(filter.StartDateFrom, filter.StartDateTo);
                    TaskRules.EnsureFilterDateRange(filter.DueDateFrom, filter.DueDateTo);

                    var tasks = await taskRepository.GetAll(filter);

                    return await ToDtos(tasks, project, userId, canManage);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        public async Task<bool> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(id);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    TaskAccessRules.EnsureCanEdit(task, userId, canManage);

                    task.DeletedAt = DateTimeOffset.UtcNow;
                    task.DeletedById = userId;
                    task.UpdatedById = userId;

                    await taskRepository.Delete(task);
                    await notificationService.ProjectChanged(project.Id);

                    return true;

                }, logger, httpContextAccessor, nameof(Delete));
        }

        public async Task<List<TaskDto>> GetDeleted(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<List<TaskDto>>(
                async () =>
                {
                    TaskRules.EnsureProjectId(projectId);

                    var (project, userId, canManage) = await GetVisibleProject(projectId);
                    ProjectAccessRules.EnsurePermission(canManage, await GetProjectPermissions(project.Id, userId, canManage), ProjectPermission.ManageDeletedTasks);

                    var tasks = await taskRepository.GetDeleted(project.Id);

                    return await ToDtos(tasks, project, userId, canManage);

                }, logger, httpContextAccessor, nameof(GetDeleted));
        }

        public async Task<TaskDto> Restore(int id)
        {
            return await MethodExecutor.ExecuteAsync<TaskDto>(
                async () =>
                {
                    var task = TaskAccessRules.RequireTask(await taskRepository.GetDeletedById(id));
                    var (project, userId, canManage) = await GetTaskProject(task.ProjectId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    ProjectAccessRules.EnsurePermission(canManage, await GetProjectPermissions(project.Id, userId, canManage), ProjectPermission.ManageDeletedTasks);

                    TaskRules.FitIntoProject(task, project);

                    if (task.AssigneeId.HasValue && !await IsInProject(project, task.AssigneeId.Value))
                        task.AssigneeId = null;

                    // Geri alınan görev durumuna uyan sütuna döner (sütunu silinmiş olabilir).
                    var (restoreColumn, restoreState) = await ResolveColumn(project.Id, null, task.State);
                    task.ColumnId = restoreColumn.Id;
                    task.State = restoreState;

                    task.DeletedAt = null;
                    task.DeletedById = null;
                    task.UpdatedById = userId;
                    task.UpdatedAt = DateTime.UtcNow;

                    await taskRepository.Update(task, null);
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([task], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Restore));
        }

        public async Task<TaskDto> Take(int id)
        {
            return await MethodExecutor.ExecuteAsync<TaskDto>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(id);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    var candidateIds = await taskRepository.GetCandidateIds([task.Id]);
                    TaskAccessRules.EnsureCandidate(candidateIds.GetValueOrDefault(task.Id, []).Contains(userId));

                    var now = DateTime.UtcNow;

                    // Üstüne alınan görev ilk "devam ediyor" sütununa geçer; yoksa başlangıç sütununda kalır.
                    var (takeColumn, takeState) = await ResolveColumn(project.Id, null, TaskState.InProgress);
                    TaskRules.EnsureTaken(await taskRepository.Take(task.Id, userId, now, takeColumn.Id, takeState));

                    task.AssigneeId = userId;
                    task.ColumnId = takeColumn.Id;
                    task.State = takeState;
                    task.UpdatedById = userId;
                    task.UpdatedAt = now;
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([task], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Take));
        }

        public async Task<TaskDto> Release(int id)
        {
            return await MethodExecutor.ExecuteAsync<TaskDto>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(id);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    TaskRules.EnsureReleasable(task);
                    TaskAccessRules.EnsureCanRelease(task, userId, canManage, await GetProjectPermissions(project.Id, userId, canManage));

                    var now = DateTime.UtcNow;

                    var (releaseColumn, releaseState) = await ResolveColumn(project.Id, null, TaskState.Todo);
                    TaskRules.EnsureReleased(await taskRepository.Release(task.Id, task.AssigneeId!.Value, userId, now, releaseColumn.Id, releaseState));

                    task.AssigneeId = null;
                    task.ColumnId = releaseColumn.Id;
                    task.State = releaseState;
                    task.UpdatedById = userId;
                    task.UpdatedAt = now;
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([task], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Release));
        }

        // Yalnız admin (controller'da RequireAdmin); salt okunur liste, işlem bayrakları kapalı.
        public async Task<PagedResultDto<AdminTaskDto>> GetAllForAdmin(AdminTaskFilterDto filter)
        {
            return await MethodExecutor.ExecuteAsync<PagedResultDto<AdminTaskDto>>(
                async () =>
                {
                    if (filter.State.HasValue)
                        TaskRules.EnsureState(filter.State.Value);

                    if (filter.Priority.HasValue)
                        TaskRules.EnsurePriority(filter.Priority.Value);

                    TaskRules.EnsureFilterDateRange(filter.DueDateFrom, filter.DueDateTo);

                    filter.Page = Math.Max(1, filter.Page);
                    filter.Size = Math.Clamp(filter.Size, 1, 100);

                    var (tasks, totalCount) = await taskRepository.GetAllForAdmin(filter, UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext));
                    var projects = (await taskRepository.GetProjects(tasks.Select(task => task.ProjectId).Distinct().ToList()))
                        .ToDictionary(project => project.Id);
                    var usernames = await userRepository.GetUsernames(tasks
                        .SelectMany(task => new[] { task.AssigneeId, task.CreatedById, task.UpdatedById })
                        .OfType<int>()
                        .Distinct()
                        .ToList());
                    var candidateIds = await taskRepository.GetCandidateIds(tasks.Select(task => task.Id).ToList());
                    var now = DateTime.UtcNow;

                    var items = tasks.Select(task =>
                    {
                        var dto = mapper.Map<TaskDto>(task) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "Task could not be mapped to DTO.", 500);
                        var project = projects.GetValueOrDefault(task.ProjectId);

                        dto.AssigneeUsername = task.AssigneeId.HasValue ? usernames.GetValueOrDefault(task.AssigneeId.Value) : null;
                        dto.CreatedByUsername = task.CreatedById.HasValue ? usernames.GetValueOrDefault(task.CreatedById.Value) : null;
                        dto.UpdatedByUsername = task.UpdatedById.HasValue ? usernames.GetValueOrDefault(task.UpdatedById.Value) : null;
                        dto.CandidateIds = candidateIds.GetValueOrDefault(task.Id, []);

                        return new AdminTaskDto
                        {
                            Task = dto,
                            ProjectName = project?.Name ?? string.Empty,
                            ProjectIsClosed = project is not null && ProjectRules.IsClosed(project, now),
                        };
                    }).ToList();

                    return new PagedResultDto<AdminTaskDto>
                    {
                        Items = items,
                        TotalCount = totalCount,
                        Page = filter.Page,
                        Size = filter.Size,
                    };

                }, logger, httpContextAccessor, nameof(GetAllForAdmin));
        }

        // Görevin sütunu: verilen sütun projeye ait olmalı; verilmezse istenen türün ilk sütunu,
        // o türde sütun yoksa (ör. 2 sütunlu panoda "devam ediyor") başlangıç sütunu.
        private async Task<(TaskAPI.Domain.Entities.ProjectColumn Column, TaskState State)> ResolveColumn(int projectId, int? columnId, TaskState fallbackState)
        {
            var columns = await columnRepository.GetByProject(projectId);

            if (columnId.HasValue)
            {
                var index = columns.FindIndex(column => column.Id == columnId.Value);
                if (index < 0)
                    ColumnRules.RequireColumn(null, projectId);

                return (columns[index], ColumnRules.KindAt(index, columns.Count));
            }

            return ColumnRules.Pick(columns, fallbackState);
        }

        private async Task<(TaskAPI.Domain.Entities.Project Project, int UserId, bool CanManage)> GetVisibleProject(int projectId)
        {
            var context = httpContextAccessor.HttpContext;
            var userId = UserAccessRules.GetPreparedUserId(context);
            var rolePermissions = await RolePermissionCache.GetOrLoad(context, () => userRepository.GetRolePermissions(userId));
            var isAdmin = RoleRules.IsAdmin(rolePermissions);
            var isMember = await projectRepository.IsMember(projectId, userId);
            var project = ProjectAccessRules.RequireVisible(await projectRepository.Get(projectId), userId, isAdmin, isMember);

            return (project, userId, ProjectAccessRules.CanManage(project, userId, isAdmin));
        }

        private async Task<(TaskAPI.Domain.Entities.Task Task, TaskAPI.Domain.Entities.Project Project, int UserId, bool CanManage)> GetVisibleTask(int id)
        {
            var task = TaskAccessRules.RequireTask(await taskRepository.Get(id));

            try
            {
                var (project, userId, canManage) = await GetVisibleProject(task.ProjectId);

                return (task, project, userId, canManage);
            }
            catch (TaskApiException exception) when (exception.errorModel.ErrorCode == ErrorCodes.ProjectNotFound)
            {
                throw new TaskApiException(ErrorCodes.TaskNotFound, "Task not found.", 404);
            }
        }

        private async Task<int?> ResolveAssignee(TaskAPI.Domain.Entities.Project project, int? assigneeId)
        {
            if (!assigneeId.HasValue)
                return null;

            var isInProject = project.ManagerId == assigneeId.Value ||
                              await projectRepository.IsMember(project.Id, assigneeId.Value);

            TaskRules.EnsureAssigneeInProject(isInProject);

            return assigneeId;
        }

        private async Task<List<TaskDto>> ToDtos(List<TaskAPI.Domain.Entities.Task> tasks, TaskAPI.Domain.Entities.Project project, int userId, bool canManage)
        {
            // Kapalı projede görevler salt okunurdur; işlem bayrakları kapanır.
            var isOpen = !ProjectRules.IsClosed(project, DateTime.UtcNow);
            var userIds = tasks
                .SelectMany(task => new[] { task.AssigneeId, task.CreatedById, task.UpdatedById, task.DeletedById })
                .OfType<int>()
                .Distinct()
                .ToList();

            var usernames = await userRepository.GetUsernames(userIds);
            var taskIds = tasks.Select(task => task.Id).ToList();
            var candidateIds = await taskRepository.GetCandidateIds(taskIds);
            var labelIds = await labelRepository.GetTaskLabelIds(taskIds);
            var commentCounts = await commentRepository.CountByTasks(taskIds);
            var attachmentCounts = await attachmentRepository.CountByTasks(taskIds);
            var subTaskCounts = await subTaskRepository.CountByTasks(taskIds);
            var permissions = tasks.Count == 0 ? null : await GetProjectPermissions(tasks[0].ProjectId, userId, canManage);
            var dtos = new List<TaskDto>();

            foreach (var task in tasks)
            {
                var dto = mapper.Map<TaskDto>(task) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "Task could not be mapped to DTO.", 500);

                dto.AssigneeUsername = task.AssigneeId.HasValue ? usernames.GetValueOrDefault(task.AssigneeId.Value) : null;
                dto.CreatedByUsername = task.CreatedById.HasValue ? usernames.GetValueOrDefault(task.CreatedById.Value) : null;
                dto.UpdatedByUsername = task.UpdatedById.HasValue ? usernames.GetValueOrDefault(task.UpdatedById.Value) : null;
                dto.DeletedByUsername = task.DeletedById.HasValue ? usernames.GetValueOrDefault(task.DeletedById.Value) : null;
                dto.CanEdit = isOpen && TaskAccessRules.CanEdit(task, userId, canManage);
                dto.CandidateIds = candidateIds.GetValueOrDefault(task.Id, []);
                dto.LabelIds = labelIds.GetValueOrDefault(task.Id, []);
                dto.CommentCount = commentCounts.GetValueOrDefault(task.Id);
                dto.AttachmentCount = attachmentCounts.GetValueOrDefault(task.Id);
                (dto.SubTaskCount, dto.SubTaskDoneCount) = subTaskCounts.GetValueOrDefault(task.Id);
                dto.CanTake = isOpen && TaskAccessRules.CanTake(task, userId, dto.CandidateIds);
                dto.CanRelease = isOpen && TaskAccessRules.CanRelease(task, userId, canManage, permissions);
                dtos.Add(dto);
            }

            return dtos;
        }

        private async Task<(TaskAPI.Domain.Entities.Project Project, int UserId, bool CanManage)> GetTaskProject(int projectId)
        {
            try
            {
                return await GetVisibleProject(projectId);
            }
            catch (TaskApiException exception) when (exception.errorModel.ErrorCode == ErrorCodes.ProjectNotFound)
            {
                throw new TaskApiException(ErrorCodes.TaskNotFound, "Task not found.", 404);
            }
        }

        private async Task<IReadOnlySet<ProjectPermission>?> GetProjectPermissions(int projectId, int userId, bool canManage)
        {
            if (canManage)
                return null;

            var permissions = await projectRepository.GetUserPermissions(userId);

            return permissions.GetValueOrDefault(projectId);
        }

        private async Task<bool> IsInProject(TaskAPI.Domain.Entities.Project project, int userId)
        {
            return project.ManagerId == userId || await projectRepository.IsMember(project.Id, userId);
        }

        private async System.Threading.Tasks.Task EnsureCandidatesInProject(TaskAPI.Domain.Entities.Project project, IReadOnlyCollection<int> candidateIds)
        {
            var members = await projectRepository.GetMembers(project.Id);
            var projectUserIds = members.Select(member => member.UserId).Append(project.ManagerId).ToHashSet();

            TaskRules.EnsureCandidatesInProject(candidateIds.All(projectUserIds.Contains));
        }
    }
}