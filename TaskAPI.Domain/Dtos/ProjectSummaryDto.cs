using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    // Proje sayfası → Özet. Yönetici görünümünde iş yükü ve son değişiklikler,
    // üye görünümünde kendi görevleri, atanmayı bekleyenler ve aday oldukları dolu gelir.
    public class ProjectSummaryDto
    {
        public bool IsManagerView { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int CompletionPercent { get; set; }
        public int OverdueCount { get; set; }
        public List<SummaryColumnDto> Columns { get; set; } = new();
        public List<SummaryWorkloadDto> Workload { get; set; } = new();
        public List<SummaryTaskDto> Recent { get; set; } = new();
        public List<SummaryTaskDto> MyTasks { get; set; } = new();
        public List<SummaryTaskDto> Waiting { get; set; } = new();
        public List<SummaryTaskDto> Candidate { get; set; } = new();
    }

    public class SummaryColumnDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public TaskState Kind { get; set; }
        public int Count { get; set; }
    }

    public class SummaryWorkloadDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public int Open { get; set; }
        public int Completed { get; set; }
        public int Overdue { get; set; }
    }

    public class SummaryTaskDto
    {
        public int Id { get; set; }
        public int Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public TaskState State { get; set; }
        public string ColumnName { get; set; } = string.Empty;
        public TaskPriority Priority { get; set; }
        public DateTime DueDate { get; set; }
        public string? AssigneeUsername { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedByUsername { get; set; }
    }
}
