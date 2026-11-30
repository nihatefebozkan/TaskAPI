using Microsoft.AspNetCore.SignalR;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Hubs
{
    public class SignalRNotificationPublisher(IHubContext<NotificationHub> hubContext) : INotificationPublisher
    {
        public System.Threading.Tasks.Task SendToUser(int userId, NotificationDto notification)
        {
            return hubContext.Clients.Group(NotificationGroups.User(userId)).SendAsync("notification", notification);
        }

        public System.Threading.Tasks.Task ProjectChanged(int projectId)
        {
            return hubContext.Clients.Group(NotificationGroups.Project(projectId)).SendAsync("projectChanged", projectId);
        }
    }
}
