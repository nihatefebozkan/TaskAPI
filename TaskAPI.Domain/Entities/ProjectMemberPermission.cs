using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Entities
{
    public class ProjectMemberPermission
    {
        public int ProjectId { get; set; }
        public int UserId { get; set; }
        public ProjectPermission Permission { get; set; }
    }
}