namespace TaskAPI.Domain.Entities
{
    public class ProjectMember
    {
        public int ProjectId { get; set; }
        public int UserId { get; set; }
        public DateTime AddedAt { get; set; }
    }
}