namespace TaskAPI.Domain.Entities
{
    public class Project
    {
        public Project(string name, string description, DateTime createdAt)
        {
            Name = name;
            Description = description;
            CreatedAt = createdAt;
        }
        private Project() { } // for EF Core

        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int ManagerId { get; set; }
        public int OwnerId { get; set; }
        public bool IsPersonal { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTimeOffset? DeletedAt { get; set; }
        // Yöneticinin elle kapattığı an; doluysa proje bitiş tarihine bakılmaksızın kapalıdır.
        public DateTime? ClosedAt { get; set; }
        // Mevcut yöneticinin yönetici olduğu an (devirde güncellenir; boşsa CreatedAt).
        public DateTime? ManagerSince { get; set; }
        // Sıradaki görevin numarası; silinen görevin numarası tekrar kullanılmaz.
        public int NextTaskNumber { get; set; } = 1;
    }
}