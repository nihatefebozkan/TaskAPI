using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class ProjectColumnDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string? Name { get; set; }
        public int Order { get; set; } = -1;
        public TaskState Kind { get; set; }
        public int TaskCount { get; set; }
        public bool IsReview { get; set; }
    }

    public class ColumnOrderDto
    {
        public int ProjectId { get; set; }
        public List<int> ColumnIds { get; set; } = new();
    }
}
