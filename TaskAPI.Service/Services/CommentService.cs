using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    // Görev yorumları: projeyi gören herkes okur ve yazar; yazan düzenler/siler, yönetici herkesinkini siler.
    public class CommentService(
        ICommentRepository commentRepository,
        ITaskRepository taskRepository,
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        ILogger<CommentService> logger,
        IHttpContextAccessor httpContextAccessor) : ICommentService
    {
        public async Task<List<TaskCommentDto>> GetAll(int taskId)
        {
            return await MethodExecutor.ExecuteAsync<List<TaskCommentDto>>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(taskId);
                    var comments = await commentRepository.GetByTask(task.Id);

                    return await ToDtos(comments, project, userId, canManage);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        public async Task<TaskCommentDto> Add(TaskCommentDto dto)
        {
            return await MethodExecutor.ExecuteAsync<TaskCommentDto>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(dto.TaskId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);

                    var comment = new TaskComment
                    {
                        TaskId = task.Id,
                        UserId = userId,
                        Body = CommentRules.NormalizeBody(dto.Body),
                        CreatedAt = DateTime.UtcNow
                    };

                    await commentRepository.Add(comment);

                    // Atanan kişi ve görevi açan haberdar olur (yazan hariç).
                    var recipients = new[] { task.AssigneeId, task.CreatedById }.OfType<int>();
                    await notificationService.Notify(recipients, NotificationType.CommentAdded, project, task, userId);
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([comment], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Add));
        }

        public async Task<TaskCommentDto> Update(int id, TaskCommentDto dto)
        {
            return await MethodExecutor.ExecuteAsync<TaskCommentDto>(
                async () =>
                {
                    var comment = CommentRules.RequireComment(await commentRepository.Get(id));
                    var (_, project, userId, canManage) = await GetVisibleTask(comment.TaskId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    CommentRules.EnsureCanEdit(comment, userId);

                    comment.Body = CommentRules.NormalizeBody(dto.Body);
                    comment.UpdatedAt = DateTime.UtcNow;

                    await commentRepository.Update(comment);
                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([comment], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Update));
        }

        public async Task<bool> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var comment = CommentRules.RequireComment(await commentRepository.Get(id));
                    var (_, project, userId, canManage) = await GetVisibleTask(comment.TaskId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    CommentRules.EnsureCanDelete(comment, userId, canManage);

                    await commentRepository.Delete(comment);
                    await notificationService.ProjectChanged(project.Id);

                    return true;

                }, logger, httpContextAccessor, nameof(Delete));
        }

        private async Task<List<TaskCommentDto>> ToDtos(List<TaskComment> comments, TaskAPI.Domain.Entities.Project project, int userId, bool canManage)
        {
            var isOpen = !ProjectRules.IsClosed(project, DateTime.UtcNow);
            var usernames = await userRepository.GetUsernames(comments.Select(comment => comment.UserId).Distinct().ToList());

            return comments.Select(comment => new TaskCommentDto
            {
                Id = comment.Id,
                TaskId = comment.TaskId,
                UserId = comment.UserId,
                Username = usernames.GetValueOrDefault(comment.UserId, string.Empty),
                Body = comment.Body,
                CreatedAt = comment.CreatedAt,
                UpdatedAt = comment.UpdatedAt,
                CanEdit = isOpen && CommentRules.CanEdit(comment, userId),
                CanDelete = isOpen && CommentRules.CanDelete(comment, userId, canManage)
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
