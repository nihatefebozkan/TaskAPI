using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    // Gerçek zamanlı yayın kapısı. Uygulaması API katmanında SignalR ile yazılır;
    // servisler SignalR'ı bilmez.
    public interface INotificationPublisher
    {
        System.Threading.Tasks.Task SendToUser(int userId, NotificationDto notification);
        System.Threading.Tasks.Task ProjectChanged(int projectId);
    }
}
