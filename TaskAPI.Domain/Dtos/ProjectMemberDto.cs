using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class ProjectMemberDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public bool IsManager { get; set; }
        public DateTime? AddedAt { get; set; }
        public List<ProjectPermission> Permissions { get; set; } = new();
    }
}