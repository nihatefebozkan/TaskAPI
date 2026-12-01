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

    public class GitHubCredentials
    {
        public string Owner { get; set; } = string.Empty;
        public string Repository { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
    }
}
