using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class DashboardSummaryDto
    {
        public int ProjectCount { get; set; }
        // Kullanıcı en az bir projenin yöneticisiyse "Yönettiğim projeler" görünümü sunulur.
        public bool HasManagedProjects { get; set; }
        public bool IsManagedView { get; set; }
        public int TodoCount { get; set; }
        public int InProgressCount { get; set; }
        public int CompletedCount { get; set; }
        public int OverdueCount { get; set; }
        public int CandidateCount { get; set; }
        public List<DashboardTaskDto> Upcoming { get; set; } = new();
        public List<DashboardTaskDto> Candidates { get; set; } = new();
        public List<DashboardProjectDto> Projects { get; set; } = new();
    }

    public class DashboardTaskDto
    {
        public int Id { get; set; }
        public int Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public TaskState State { get; set; }
        public TaskPriority Priority { get; set; }
    }

    public class DashboardProjectDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
