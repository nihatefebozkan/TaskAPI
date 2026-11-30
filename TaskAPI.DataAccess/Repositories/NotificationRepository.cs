using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class NotificationRepository(AppDbContext context) : INotificationRepository
    {
        public async System.Threading.Tasks.Task Add(List<Notification> notifications)
        {
            context.Notifications.AddRange(notifications);
            await context.SaveChangesAsync();
        }

        public async Task<List<Notification>> GetForUser(int userId, int take)
        {
            return await context.Notifications
                .AsNoTracking()
                .Where(notification => notification.UserId == userId)
                .OrderByDescending(notification => notification.CreatedAt)
                .ThenByDescending(notification => notification.Id)
                .Take(take)
                .ToListAsync();
        }

        public async Task<int> CountUnread(int userId)
        {
            return await context.Notifications
                .CountAsync(notification => notification.UserId == userId && !notification.IsRead);
        }

        public async Task<bool> MarkRead(int userId, int id)
        {
            var affectedRows = await context.Notifications
                .Where(notification => notification.Id == id && notification.UserId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(notification => notification.IsRead, true));

            return affectedRows == 1;
        }

        public async Task<int> MarkAllRead(int userId)
        {
            return await context.Notifications
                .Where(notification => notification.UserId == userId && !notification.IsRead)
                .ExecuteUpdateAsync(setters => setters.SetProperty(notification => notification.IsRead, true));
        }
    }
}
