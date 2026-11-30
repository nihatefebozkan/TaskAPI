using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface INotificationRepository
    {
        System.Threading.Tasks.Task Add(List<Notification> notifications);
        Task<List<Notification>> GetForUser(int userId, int take);
        Task<int> CountUnread(int userId);
        Task<bool> MarkRead(int userId, int id);
        Task<int> MarkAllRead(int userId);
    }
}
