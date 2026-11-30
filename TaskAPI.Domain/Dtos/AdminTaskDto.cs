namespace TaskAPI.Domain.Dtos
{
    public class AdminTaskDto
    {
        public TaskDto Task { get; set; } = new();
        public string ProjectName { get; set; } = string.Empty;
        public bool ProjectIsClosed { get; set; }
    }
}
