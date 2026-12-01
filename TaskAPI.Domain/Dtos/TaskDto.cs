using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class TaskDto
    {
        public int Id { get; set; }
        public int Number { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public TaskState State { get; set; } = TaskState.Todo;
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int ProjectId { get; set; }
        public int? ColumnId { get; set; }
        public int? AssigneeId { get; set; }
        public string? AssigneeUsername { get; set; }
        public string? CreatedByUsername { get; set; }
        public string? UpdatedByUsername { get; set; }
        public bool CanEdit { get; set; }
        public DateTime? DeletedAt { get; set; }
        public string? DeletedByUsername { get; set; }
        public List<int> CandidateIds { get; set; } = new();
        public List<int> LabelIds { get; set; } = new();
        public int CommentCount { get; set; }
        public int AttachmentCount { get; set; }
        public int SubTaskCount { get; set; }
        public int SubTaskDoneCount { get; set; }
        public bool CanTake { get; set; }
        public bool CanRelease { get; set; }
    }
}