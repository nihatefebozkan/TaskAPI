namespace TaskAPI.Domain.Dtos
{
    public class ProjectLabelDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string? Name { get; set; }
        public string? Color { get; set; }
        public int TaskCount { get; set; }
    }
}
