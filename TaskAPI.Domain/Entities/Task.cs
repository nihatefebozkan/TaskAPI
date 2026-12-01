using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Entities
{
    public class Task
    {
        public Task(string title, string description, DateTime createdAt, DateTime dueDate)
        {
            Title = title;
            Description = description;
            CreatedAt = createdAt;
            DueDate = dueDate;
        }
        private Task() { } // for EF Core nullability

        public int Id { get; set; }
        // Projeye özel sıra numarası (T-3). Id tüm sistemde ortaktır; kullanıcı ve commit mesajları bu numarayı kullanır.
        public int Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public TaskState State { get; set; } = TaskState.Todo;
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public DateTimeOffset? DeletedAt { get; set; }
        public int? CreatedById { get; set; }
        public int? UpdatedById { get; set; }
        public int? DeletedById { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int ProjectId { get; set; }
        public int? ColumnId { get; set; }
        public int? AssigneeId { get; set; }
    }
}
