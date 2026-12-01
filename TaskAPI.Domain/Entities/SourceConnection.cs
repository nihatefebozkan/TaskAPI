namespace TaskAPI.Domain.Entities
{
    // Projenin bağlı olduğu GitHub deposu. Kaynağın tek doğrusu GitHub'dır; burada yalnız bağlantı ve son durum tutulur.
    public class SourceConnection
    {
        public int ProjectId { get; set; }
        public string Provider { get; set; } = "github";
        public string Owner { get; set; } = string.Empty;
        public string Repository { get; set; } = string.Empty;
        public string Branch { get; set; } = string.Empty;
        // Erişim anahtarı ve webhook sırrı şifreli saklanır; istemciye anahtar hiç dönmez.
        public string EncryptedToken { get; set; } = string.Empty;
        public string TokenHint { get; set; } = string.Empty;
        public string EncryptedWebhookSecret { get; set; } = string.Empty;
        public int ConnectedById { get; set; }
        public DateTime ConnectedAt { get; set; }

        // Dalın son commit'i ve GitHub'a son sorma bilgisi.
        public string? HeadCommit { get; set; }
        public string? HeadMessage { get; set; }
        public string? HeadAuthor { get; set; }
        public DateTime? HeadAt { get; set; }
        public string? ETag { get; set; }
        public DateTime? LastCheckedAt { get; set; }
        public DateTime? LastChangedAt { get; set; }
        public string? LastError { get; set; }
    }

    // GitHub'dan alınan commit: kim, ne zaman, ne yazdı, kaç satır değişti. Üye istatistiklerinin temeli.
    public class SourceCommit
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string Sha { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorLogin { get; set; }
        public string? AuthorEmail { get; set; }
        public DateTime CommittedAt { get; set; }
        public DateTime ImportedAt { get; set; }
        public int Additions { get; set; }
        public int Deletions { get; set; }
        public int ChangedFiles { get; set; }
        public ICollection<SourceCommitFile> Files { get; set; } = new List<SourceCommitFile>();
    }

    public class SourceCommitFile
    {
        public int Id { get; set; }
        public int CommitId { get; set; }
        public string Path { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int Additions { get; set; }
        public int Deletions { get; set; }
    }

    // Kullanıcının "güncellemeyi aldım" dediği son commit. Dalın başı bundan farklıysa proje açılınca uyarı çıkar.
    public class SourceSync
    {
        public int ProjectId { get; set; }
        public int UserId { get; set; }
        public string CommitSha { get; set; } = string.Empty;
        public DateTime SyncedAt { get; set; }
    }
}
