using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Interfaces
{
    public interface INotificationService
    {
        Task<List<NotificationDto>> GetMine();
        Task<int> GetUnreadCount();
        Task<bool> MarkRead(int id);
        Task<int> MarkAllRead();

        // Diğer servisler çağırır; hata ana işlemi bozmaz, yalnız loglanır.
        System.Threading.Tasks.Task Notify(IEnumerable<int> recipientIds, NotificationType type, Project project, Domain.Entities.Task? task, int actorId);
        System.Threading.Tasks.Task ProjectChanged(int projectId);
    }
}
