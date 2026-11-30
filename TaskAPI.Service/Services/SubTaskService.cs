using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    // Alt görevler: projeyi gören herkes okur; görevi düzenleyebilen (yönetici ya da atanan) ekler, işaretler, siler.
    public class SubTaskService(
        ISubTaskRepository subTaskRepository,
        ITaskRepository taskRepository,
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        ILogger<SubTaskService> logger,
        IHttpContextAccessor httpContextAccessor) : ISubTaskService
    {
        public async Task<List<SubTaskDto>> GetAll(int taskId)
        {
            return await MethodExecutor.ExecuteAsync<List<SubTaskDto>>(
                async () =>
                {
                    var (task, _, _, _) = await GetVisibleTask(taskId);

                    return await ToDtos(task.Id);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        public async Task<List<SubTaskDto>> Add(SubTaskDto dto)
        {
            return await MethodExecutor.ExecuteAsync<List<SubTaskDto>>(
                async () =>
                {
                    var task = await GetEditableTask(dto.TaskId);
                    var existing = await subTaskRepository.GetByTask(task.Id);
                    SubTaskRules.EnsureCanAdd(existing.Count);

                    await subTaskRepository.Add(new SubTask
                    {
                        TaskId = task.Id,
                        Title = SubTaskRules.NormalizeTitle(dto.Title),
                        Order = existing.Count == 0 ? 0 : existing.Max(item => item.Order) + 1,
                        CreatedById = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext),
                        CreatedAt = DateTime.UtcNow
                    });
                    await notificationService.ProjectChanged(task.ProjectId);

                    return await ToDtos(task.Id);

                }, logger, httpContextAccessor, nameof(Add));
        }

        // Başlık ve tamamlandı işareti birlikte gönderilir.
        public async Task<List<SubTaskDto>> Update(int id, SubTaskDto dto)
        {
            return await MethodExecutor.ExecuteAsync<List<SubTaskDto>>(
                async () =>
                {
                    var subTask = SubTaskRules.RequireSubTask(await subTaskRepository.Get(id));
                    var task = await GetEditableTask(subTask.TaskId);

                    subTask.Title = SubTaskRules.NormalizeTitle(dto.Title);
                    if (subTask.IsDone != dto.IsDone)
                        subTask.CompletedAt = dto.IsDone ? DateTime.UtcNow : null;
                    subTask.IsDone = dto.IsDone;

                    await subTaskRepository.Update(subTask);
                    await notificationService.ProjectChanged(task.ProjectId);

                    return await ToDtos(task.Id);

                }, logger, httpContextAccessor, nameof(Update));
        }

        public async Task<List<SubTaskDto>> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync<List<SubTaskDto>>(
                async () =>
                {
                    var subTask = SubTaskRules.RequireSubTask(await subTaskRepository.Get(id));
                    var task = await GetEditableTask(subTask.TaskId);

                    await subTaskRepository.Delete(subTask);
                    await notificationService.ProjectChanged(task.ProjectId);

                    return await ToDtos(task.Id);

                }, logger, httpContextAccessor, nameof(Delete));
        }

        private async Task<TaskAPI.Domain.Entities.Task> GetEditableTask(int taskId)
        {
            var (task, project, userId, canManage) = await GetVisibleTask(taskId);
            ProjectRules.EnsureOpen(project, DateTime.UtcNow);
            TaskAccessRules.EnsureCanEdit(task, userId, canManage);

            return task;
        }

        private async Task<List<SubTaskDto>> ToDtos(int taskId)
        {
            var subTasks = await subTaskRepository.GetByTask(taskId);

            return subTasks.Select(subTask => new SubTaskDto
            {
                Id = subTask.Id,
                TaskId = subTask.TaskId,
                Title = subTask.Title,
                IsDone = subTask.IsDone,
                Order = subTask.Order,
                CreatedAt = subTask.CreatedAt,
                CompletedAt = subTask.CompletedAt
            }).ToList();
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

        private async Task<(TaskAPI.Domain.Entities.Task Task, TaskAPI.Domain.Entities.Project Project, int UserId, bool CanManage)> GetVisibleTask(int taskId)
        {
            var task = TaskAccessRules.RequireTask(await taskRepository.Get(taskId));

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
    }
}
