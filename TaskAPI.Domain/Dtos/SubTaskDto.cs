namespace TaskAPI.Domain.Dtos
{
    public class SubTaskDto
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public string? Title { get; set; }
        public bool IsDone { get; set; }
        public int Order { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
