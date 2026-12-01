namespace TaskAPI.Domain.Dtos
{
    public class SourceEntryDto
    {
        public string Path { get; set; } = string.Empty;
        public long Size { get; set; }
        public string Sha { get; set; } = string.Empty;
    }

    public class SourceCommitDto
    {
        public string Sha { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorLogin { get; set; }
        public DateTime CommittedAt { get; set; }
        public int Additions { get; set; }
        public int Deletions { get; set; }
        public int ChangedFiles { get; set; }
        public string Url { get; set; } = string.Empty;
    }

    public class SourceRepositoryDto
    {
        public string Owner { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Branch { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string CloneUrl { get; set; } = string.Empty;
        public DateTime ConnectedAt { get; set; }
        public string? ConnectedByUsername { get; set; }
        // Yalnız yönetici görür.
        public string? TokenHint { get; set; }
        public string? WebhookSecret { get; set; }
    }

    // Proje sayfası → Kaynaklar.
    public class SourceStatusDto
    {
        public bool IsConnected { get; set; }
        public bool CanManage { get; set; }
        public SourceRepositoryDto? Repository { get; set; }
        public SourceCommitDto? Head { get; set; }
        public DateTime? LastCheckedAt { get; set; }
        public string? LastError { get; set; }
        public string? SeenCommit { get; set; }
        public DateTime? SeenAt { get; set; }
        public bool IsUpToDate { get; set; }
        public List<SourceCommitDto> RecentCommits { get; set; } = new();
        public List<SourceEntryDto> Files { get; set; } = new();
        public bool FilesTruncated { get; set; }
    }

    // Proje açılınca sorulan küçük özet: kullanıcının almadığı commit'ler varsa uyarı gösterilir.
    public class SourceUpdatesDto
    {
        public bool IsConnected { get; set; }
        public bool IsUpToDate { get; set; } = true;
        public bool NeverSynced { get; set; }
        public string? HeadCommit { get; set; }
        public string? Branch { get; set; }
        public string? CloneUrl { get; set; }
        public int MissingCount { get; set; }
        public List<SourceCommitDto> Commits { get; set; } = new();
    }

    public class SourceConnectDto
    {
        public int ProjectId { get; set; }
        // "https://github.com/sahip/depo", "git@github.com:sahip/depo.git" ya da "sahip/depo".
        public string Repository { get; set; } = string.Empty;
        public string? Branch { get; set; }
        public string Token { get; set; } = string.Empty;
    }

    public class SourceFileDto
    {
        public string Path { get; set; } = string.Empty;
        public long Size { get; set; }
        public bool IsBinary { get; set; }
        public string? Content { get; set; }
        public string Url { get; set; } = string.Empty;
    }

    public class SourceArchiveDto
    {
        public string FileName { get; set; } = string.Empty;
        public byte[] Content { get; set; } = [];
    }

    // ---- GitHub cevaplarının sadeleşmiş hali ----

    public class GitHubRepositoryInfo
    {
        public string Owner { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DefaultBranch { get; set; } = string.Empty;
        public bool IsPrivate { get; set; }
    }

    public class GitHubHead
    {
        public bool NotModified { get; set; }
        public string? Sha { get; set; }
        public string? ETag { get; set; }
    }

    public class GitHubCommitInfo
    {
        public string Sha { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorLogin { get; set; }
        public string? AuthorEmail { get; set; }
        public DateTime CommittedAt { get; set; }
        public int ParentCount { get; set; } = 1;
        public int Additions { get; set; }
        public int Deletions { get; set; }
        public List<GitHubCommitFileInfo> Files { get; set; } = new();
    }

    public class GitHubCommitFileInfo
    {
        public string Path { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int Additions { get; set; }
        public int Deletions { get; set; }
    }

    public class GitHubTree
    {
        public List<SourceEntryDto> Files { get; set; } = new();
        public bool Truncated { get; set; }
    }

    // Webhook'un push olayından alınanlar.
    public class GitHubPushInfo
    {
        public string? PusherLogin { get; set; }
        public string PusherName { get; set; } = string.Empty;
        public string? PusherEmail { get; set; }
        public string HeadSha { get; set; } = string.Empty;
        public List<string> Shas { get; set; } = new();
    }

    // ---- Görev ↔ commit ve istatistik ----

    public class TaskCommitDto : SourceCommitDto
    {
        // Commit'in eşleştiği TaskAPI kullanıcısı (GitHub adı ya da yöneticinin eşleştirmesiyle).
        public string? Username { get; set; }
    }

    public class TaskCommitListDto
    {
        public bool IsConnected { get; set; }
        public List<TaskCommitDto> Items { get; set; } = new();
    }

    public class SourceTaskRefDto
    {
        public int Number { get; set; }
        public int? TaskId { get; set; }
        public string? Title { get; set; }
    }

    public class SourceLastActivityDto
    {
        public DateTime At { get; set; }
        // true: webhook'tan gelen gerçek push anı; false: son commit zamanı.
        public bool IsPush { get; set; }
        public string Sha { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public int CommitCount { get; set; }
        public List<SourceTaskRefDto> Tasks { get; set; } = new();
    }

    public class SourceFolderShareDto
    {
        public string Path { get; set; } = string.Empty;
        public int Changes { get; set; }
        public int Share { get; set; }
    }

    public class SourceContributorDto
    {
        public string Key { get; set; } = string.Empty;
        public int? UserId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string? GitHubLogin { get; set; }
        public bool IsMember { get; set; }
        public bool IsMe { get; set; }
        public int Rank { get; set; }
        public int Commits { get; set; }
        public int Additions { get; set; }
        public int Deletions { get; set; }
        public int ActiveDays { get; set; }
        public int LinkedTasks { get; set; }
        public int UnlinkedCommits { get; set; }
        public List<SourceFolderShareDto> TopFolders { get; set; } = new();
        public SourceLastActivityDto? Last { get; set; }
    }

    public class SourceActivityBucketDto
    {
        // Çubuğun başladığı gün, yerel takvimde "yyyy-MM-dd" (saat dilimi kaymasın diye metin).
        public string Start { get; set; } = string.Empty;
        public int Total { get; set; }
        // Katkıcı anahtarı → commit sayısı (yalnız yönetici görür).
        public Dictionary<string, int> Counts { get; set; } = new();
    }

    public class SourceFolderStatsDto
    {
        public string Path { get; set; } = string.Empty;
        public int Total { get; set; }
        public Dictionary<string, int> ByContributor { get; set; } = new();
    }

    public class SourceUnmatchedAuthorDto
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Login { get; set; }
        public string? Email { get; set; }
        public int Commits { get; set; }
        public DateTime LastAt { get; set; }
    }

    public class SourceMemberOptionDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
    }

    // Üyeler ekranı → Kod katkıları. Yönetici herkesi görür; üye yalnız kendi satırını ve genel grafiği.
    public class SourceStatsDto
    {
        public bool IsConnected { get; set; }
        public bool CanManage { get; set; }
        public bool HasWebhookPushes { get; set; }
        public int Days { get; set; }
        // "day" ya da "week": grafik çubuğunun süresi.
        public string Bucket { get; set; } = "day";
        public int TotalCommits { get; set; }
        public int TotalAdditions { get; set; }
        public int TotalDeletions { get; set; }
        public int ActiveContributors { get; set; }
        public List<SourceActivityBucketDto> Activity { get; set; } = new();
        public List<SourceContributorDto> Contributors { get; set; } = new();
        public List<SourceFolderStatsDto> Folders { get; set; } = new();
        public List<SourceUnmatchedAuthorDto> UnmatchedAuthors { get; set; } = new();
        public List<SourceMemberOptionDto> Members { get; set; } = new();
    }

    public class SourceAuthorMapDto
    {
        public int ProjectId { get; set; }
        public string AuthorKey { get; set; } = string.Empty;
        // null: eşleştirme kaldırılır.
        public int? UserId { get; set; }
    }

    public class GitHubCredentials
    {
        public string Owner { get; set; } = string.Empty;
        public string Repository { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
    }
}
