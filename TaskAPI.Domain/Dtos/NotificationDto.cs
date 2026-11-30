using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class NotificationDto
    {
        public int Id { get; set; }
        public NotificationType Type { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int? TaskId { get; set; }
        public string? TaskTitle { get; set; }
        public string? ActorUsername { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
