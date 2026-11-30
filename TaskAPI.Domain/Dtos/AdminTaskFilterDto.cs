using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class AdminTaskFilterDto
    {
        public int? ProjectId { get; set; }
        public TaskState? State { get; set; }
        public TaskPriority? Priority { get; set; }
        public int? AssigneeId { get; set; }
        public string? Search { get; set; }
        public DateTime? DueDateFrom { get; set; }
        public DateTime? DueDateTo { get; set; }
        public bool IncludeDeleted { get; set; }
        // Yalnız silinmiş görevler (IncludeDeleted'dan bağımsız; açıksa onu da kapsar).
        public bool OnlyDeleted { get; set; }
        public string? SortBy { get; set; }
        public bool Descending { get; set; }
        public int Page { get; set; } = 1;
        public int Size { get; set; } = 20;
    }
}
