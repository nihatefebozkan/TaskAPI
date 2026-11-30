using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    public class NotificationService(
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        INotificationPublisher publisher,
        ILogger<NotificationService> logger,
        IHttpContextAccessor httpContextAccessor) : INotificationService
    {
        private const int ListSize = 30;

        public async Task<List<NotificationDto>> GetMine()
        {
            return await MethodExecutor.ExecuteAsync<List<NotificationDto>>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var notifications = await notificationRepository.GetForUser(userId, ListSize);

                    return notifications.Select(ToDto).ToList();

                }, logger, httpContextAccessor, nameof(GetMine));
        }

        public async Task<int> GetUnreadCount()
        {
            return await MethodExecutor.ExecuteAsync<int>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);

                    return await notificationRepository.CountUnread(userId);

                }, logger, httpContextAccessor, nameof(GetUnreadCount));
        }

        public async Task<bool> MarkRead(int id)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);

                    return await notificationRepository.MarkRead(userId, id);

                }, logger, httpContextAccessor, nameof(MarkRead));
        }

        public async Task<int> MarkAllRead()
        {
            return await MethodExecutor.ExecuteAsync<int>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);

                    return await notificationRepository.MarkAllRead(userId);

                }, logger, httpContextAccessor, nameof(MarkAllRead));
        }

        public async System.Threading.Tasks.Task Notify(IEnumerable<int> recipientIds, NotificationType type, Project project, Domain.Entities.Task? task, int actorId)
        {
            try
            {
                var recipients = recipientIds.Where(id => id > 0 && id != actorId).Distinct().ToList();
                if (recipients.Count == 0)
                    return;

                var actorUsername = (await userRepository.GetUsernames([actorId])).GetValueOrDefault(actorId);
                var now = DateTime.UtcNow;

                var notifications = recipients.Select(userId => new Notification
                {
                    UserId = userId,
                    Type = type,
                    ProjectId = project.Id,
                    ProjectName = project.Name,
                    TaskId = task?.Id,
                    TaskTitle = task?.Title,
                    ActorId = actorId,
                    ActorUsername = actorUsername,
                    IsRead = false,
                    CreatedAt = now,
                }).ToList();

                await notificationRepository.Add(notifications);

                foreach (var notification in notifications)
                    await publisher.SendToUser(notification.UserId, ToDto(notification));
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Notification {Type} for project {ProjectId} could not be sent.", type, project.Id);
            }
        }

        public async System.Threading.Tasks.Task ProjectChanged(int projectId)
        {
            try
            {
                await publisher.ProjectChanged(projectId);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Project {ProjectId} change could not be published.", projectId);
            }
        }

        private static NotificationDto ToDto(Notification notification) => new()
        {
            Id = notification.Id,
            Type = notification.Type,
            ProjectId = notification.ProjectId,
            ProjectName = notification.ProjectName,
            TaskId = notification.TaskId,
            TaskTitle = notification.TaskTitle,
            ActorUsername = notification.ActorUsername,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt,
        };
    }
}
