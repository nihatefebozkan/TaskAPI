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
    // Görev ekleri: projeyi gören herkes görür, indirir ve yükler; yükleyen ya da yönetici siler.
    public class AttachmentService(
        IAttachmentRepository attachmentRepository,
        IAttachmentStore attachmentStore,
        ITaskRepository taskRepository,
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        ILogger<AttachmentService> logger,
        IHttpContextAccessor httpContextAccessor) : IAttachmentService
    {
        public async Task<List<TaskAttachmentDto>> GetAll(int taskId)
        {
            return await MethodExecutor.ExecuteAsync<List<TaskAttachmentDto>>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(taskId);

                    return await ToDtos(await attachmentRepository.GetByTask(task.Id), project, userId, canManage);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        public async Task<TaskAttachmentDto> Upload(int taskId, string? fileName, string? contentType, long size, Stream content)
        {
            return await MethodExecutor.ExecuteAsync<TaskAttachmentDto>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(taskId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    AttachmentRules.EnsureSize(size);
                    AttachmentRules.EnsureCanAdd(await attachmentRepository.Count(task.Id));

                    var attachment = new TaskAttachment
                    {
                        TaskId = task.Id,
                        UserId = userId,
                        FileName = AttachmentRules.NormalizeFileName(fileName),
                        StoredName = $"{task.Id}_{Guid.NewGuid():N}",
                        ContentType = AttachmentRules.NormalizeContentType(contentType),
                        Size = size,
                        CreatedAt = DateTime.UtcNow
                    };

                    // Önce dosya yazılır; kayıt eklenemezse dosya geri silinir.
                    await attachmentStore.Save(attachment.StoredName, content);

                    try
                    {
                        await attachmentRepository.Add(attachment);
                    }
                    catch
                    {
                        attachmentStore.Delete(attachment.StoredName);
                        throw;
                    }

                    await notificationService.ProjectChanged(project.Id);

                    return (await ToDtos([attachment], project, userId, canManage)).Single();

                }, logger, httpContextAccessor, nameof(Upload));
        }

        public async Task<AttachmentFileDto> Download(int id)
        {
            return await MethodExecutor.ExecuteAsync<AttachmentFileDto>(
                async () =>
                {
                    var attachment = AttachmentRules.RequireAttachment(await attachmentRepository.Get(id));
                    await GetVisibleTask(attachment.TaskId);

                    var stream = attachmentStore.OpenRead(attachment.StoredName)
                        ?? throw new TaskApiException(ErrorCodes.AttachmentNotFound, "The attachment file is missing.", 404);

                    return new AttachmentFileDto { Content = stream, FileName = attachment.FileName };

                }, logger, httpContextAccessor, nameof(Download));
        }

        public async Task<bool> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var attachment = AttachmentRules.RequireAttachment(await attachmentRepository.Get(id));
                    var (_, project, userId, canManage) = await GetVisibleTask(attachment.TaskId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    AttachmentRules.EnsureCanDelete(attachment, userId, canManage);

                    await attachmentRepository.Delete(attachment);
                    attachmentStore.Delete(attachment.StoredName);
                    await notificationService.ProjectChanged(project.Id);

                    return true;

                }, logger, httpContextAccessor, nameof(Delete));
        }

        private async Task<List<TaskAttachmentDto>> ToDtos(List<TaskAttachment> attachments, TaskAPI.Domain.Entities.Project project, int userId, bool canManage)
        {
            var isOpen = !ProjectRules.IsClosed(project, DateTime.UtcNow);
            var usernames = await userRepository.GetUsernames(attachments.Select(attachment => attachment.UserId).Distinct().ToList());

            return attachments.Select(attachment => new TaskAttachmentDto
            {
                Id = attachment.Id,
                TaskId = attachment.TaskId,
                FileName = attachment.FileName,
                ContentType = attachment.ContentType,
                Size = attachment.Size,
                Username = usernames.GetValueOrDefault(attachment.UserId, string.Empty),
                CreatedAt = attachment.CreatedAt,
                CanDelete = isOpen && AttachmentRules.CanDelete(attachment, userId, canManage)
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
