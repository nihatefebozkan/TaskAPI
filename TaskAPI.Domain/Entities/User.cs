namespace TaskAPI.Domain.Entities
{
    public class User
    {
        public User(string username, string passwordHash, DateTime createdAt)
        {
            Username = username;
            PasswordHash = passwordHash;
            CreatedAt = createdAt;
        }
        public int Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Culture { get; set; } = "tr";
        public string Theme { get; set; } = "system";
        public string? AvatarFile { get; set; }
        // Commit'leri kullanıcıyla eşleştirmek için GitHub kullanıcı adı.
        public string? GitHubLogin { get; set; }
        public ICollection<Role> Roles { get; set; } = new List<Role>();
    }
}

