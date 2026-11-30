using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Entities
{
    // Görev teslimi: üyenin senkronize ettiği sürüm (BaseCommit) üzerine yaptığı değişiklik,
    // depoda task/{TaskId} dalında CommitSha olarak durur. Yönetici onaylarsa ana dala uygulanır.
    public class TaskSubmission
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public int ProjectId { get; set; }
        public int UserId { get; set; }
        public string BaseCommit { get; set; } = string.Empty;
        public string CommitSha { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public SubmissionStatus Status { get; set; }
        public int ChangedFiles { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? ReviewedById { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewNote { get; set; }
    }
}
