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
    // Proje etiketleri: yönetici tanımlar; görevi düzenleyebilen göreve takar; projeyi gören herkes okur.
    public class LabelService(
        ILabelRepository labelRepository,
        ITaskRepository taskRepository,
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        ILogger<LabelService> logger,
        IHttpContextAccessor httpContextAccessor) : ILabelService
    {
        public async Task<List<ProjectLabelDto>> GetAll(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectLabelDto>>(
                async () =>
                {
                    var (project, _, _) = await GetVisibleProject(projectId);

                    return await ToDtos(project.Id);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        public async Task<List<ProjectLabelDto>> Add(ProjectLabelDto dto)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectLabelDto>>(
                async () =>
                {
                    var project = await GetManagedOpenProject(dto.ProjectId);
                    var labels = await labelRepository.GetByProject(project.Id);
                    LabelRules.EnsureCanAdd(labels.Count);

                    var name = LabelRules.NormalizeName(dto.Name);
                    LabelRules.EnsureUniqueName(labels, name, null);

                    await labelRepository.Add(new ProjectLabel
                    {
                        ProjectId = project.Id,
                        Name = name,
                        Color = LabelRules.NormalizeColor(dto.Color)
                    });
                    await notificationService.ProjectChanged(project.Id);

                    return await ToDtos(project.Id);

                }, logger, httpContextAccessor, nameof(Add));
        }

        public async Task<List<ProjectLabelDto>> Update(int id, ProjectLabelDto dto)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectLabelDto>>(
                async () =>
                {
                    var existing = await labelRepository.Get(id);
                    var project = await GetManagedOpenProject(LabelRules.RequireLabel(existing).ProjectId);
                    var label = LabelRules.RequireLabel(existing, project.Id);

                    var name = LabelRules.NormalizeName(dto.Name);
                    LabelRules.EnsureUniqueName(await labelRepository.GetByProject(project.Id), name, label.Id);

                    label.Name = name;
                    label.Color = LabelRules.NormalizeColor(dto.Color);

                    await labelRepository.Update(label);
                    await notificationService.ProjectChanged(project.Id);

                    return await ToDtos(project.Id);

                }, logger, httpContextAccessor, nameof(Update));
        }

        public async Task<List<ProjectLabelDto>> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync<List<ProjectLabelDto>>(
                async () =>
                {
                    var existing = await labelRepository.Get(id);
                    var project = await GetManagedOpenProject(LabelRules.RequireLabel(existing).ProjectId);
                    var label = LabelRules.RequireLabel(existing, project.Id);

                    await labelRepository.Delete(label);
                    await notificationService.ProjectChanged(project.Id);

                    return await ToDtos(project.Id);

                }, logger, httpContextAccessor, nameof(Delete));
        }

        // Göreve etiket takma: görevi düzenleyebilen (yönetici ya da atanan) yapar.
        public async Task<List<int>> SetTaskLabels(int taskId, List<int> labelIds)
        {
            return await MethodExecutor.ExecuteAsync<List<int>>(
                async () =>
                {
                    var task = TaskAccessRules.RequireTask(await taskRepository.Get(taskId));
                    var (project, userId, canManage) = await GetTaskProject(task.ProjectId);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);
                    TaskAccessRules.EnsureCanEdit(task, userId, canManage);

                    var ids = LabelRules.EnsureTaskLabels(labelIds, await labelRepository.GetByProject(project.Id));

                    await labelRepository.SetTaskLabels(task.Id, ids);
                    await notificationService.ProjectChanged(project.Id);

                    return (await labelRepository.GetTaskLabelIds([task.Id])).GetValueOrDefault(task.Id, []);

                }, logger, httpContextAccessor, nameof(SetTaskLabels));
        }

        private async Task<List<ProjectLabelDto>> ToDtos(int projectId)
        {
            var labels = await labelRepository.GetByProject(projectId);
            var counts = await labelRepository.CountTasks(projectId);

            return labels.Select(label => new ProjectLabelDto
            {
                Id = label.Id,
                ProjectId = label.ProjectId,
                Name = label.Name,
                Color = label.Color,
                TaskCount = counts.GetValueOrDefault(label.Id)
            }).ToList();
        }

        private async Task<TaskAPI.Domain.Entities.Project> GetManagedOpenProject(int projectId)
        {
            var (project, userId, canManage) = await GetVisibleProject(projectId);
            ProjectAccessRules.EnsureCanManage(project, userId, canManage);
            ProjectRules.EnsureOpen(project, DateTime.UtcNow);

            return project;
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
    }
}
