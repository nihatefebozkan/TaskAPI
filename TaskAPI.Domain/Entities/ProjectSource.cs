namespace TaskAPI.Domain.Entities
{
    // Projenin kaynak deposunun özeti (deponun kendisi diskte, git).
    public class ProjectSource
    {
        public int ProjectId { get; set; }
        public string HeadCommit { get; set; } = string.Empty;
        public int FileCount { get; set; }
        public long TotalBytes { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int UpdatedById { get; set; }
    }

    // Kullanıcının en son senkronize ettiği sürüm; "İndir" bu sürümü verir, ileride teslimin temeli olur.
    public class SourceSync
    {
        public int ProjectId { get; set; }
        public int UserId { get; set; }
        public string CommitSha { get; set; } = string.Empty;
        public DateTime SyncedAt { get; set; }
    }
}
