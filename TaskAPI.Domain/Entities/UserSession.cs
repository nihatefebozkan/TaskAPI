namespace TaskAPI.Domain.Entities
{
    // Her giriş (cihaz/tarayıcı) kendi yenileme belirtecini taşır; girişler birbirini düşürmez.
    public class UserSession
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string TokenHash { get; set; } = string.Empty;
        public DateTime ExpireAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastUsedAt { get; set; }
    }
}
