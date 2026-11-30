using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class TaskFilterDto
    {
        public int ProjectId { get; set; }
        public TaskState? State { get; set; }
        public TaskPriority? Priority { get; set; }
        public DateTime? StartDateFrom { get; set; }
        public DateTime? StartDateTo { get; set; }
        public DateTime? DueDateFrom { get; set; }
        public DateTime? DueDateTo { get; set; }
    }
}
