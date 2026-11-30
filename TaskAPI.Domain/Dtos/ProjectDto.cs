using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class ProjectDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsPersonal { get; set; }
        public int ManagerId { get; set; }
        public string ManagerUsername { get; set; } = string.Empty;
        public int OwnerId { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsClosed { get; set; }
        public DateTime? ClosedAt { get; set; }
        public int TaskCount { get; set; }
        public int CompletedCount { get; set; }
        public bool CanManage { get; set; }
        public bool IsMember { get; set; }
        public List<ProjectPermission> MyPermissions { get; set; } = new();
    }
}