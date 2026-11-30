using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Entities
{
    // Kalıcı bildirim. Metin saklanmaz; tür + o anki adlar saklanır, cümleyi istemci kullanıcının dilinde kurar.
    public class Notification
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public NotificationType Type { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int? TaskId { get; set; }
        public string? TaskTitle { get; set; }
        public int? ActorId { get; set; }
        public string? ActorUsername { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
