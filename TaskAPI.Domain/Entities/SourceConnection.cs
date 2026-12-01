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
        // Birleştirme commit'i istatistiğe katılmaz (birleştireni şişirmesin).
        public bool IsMerge { get; set; }
        // Mesajdaki görev numaraları (T-3) okundu mu; eski kayıtlar açılışta bir kez okunur.
        public bool RefsParsed { get; set; }
        public ICollection<SourceCommitFile> Files { get; set; } = new List<SourceCommitFile>();
        public ICollection<SourceCommitTask> TaskRefs { get; set; } = new List<SourceCommitTask>();
    }

    // Commit ↔ görev bağı. Görev numarasıyla tutulur: görev sonradan açılsa da (önce commit, sonra görev) kendiliğinden bağlanır.
    public class SourceCommitTask
    {
        public int Id { get; set; }
        public int CommitId { get; set; }
        public int ProjectId { get; set; }
        public int TaskNumber { get; set; }
    }

    // Yöneticinin elle bağladığı yazar: GitHub kimliği (kullanıcı adı, yoksa e-posta ya da isim) → proje üyesi.
    public class SourceAuthorLink
    {
        public int ProjectId { get; set; }
        public string AuthorKey { get; set; } = string.Empty;
        public int UserId { get; set; }
    }

    // Webhook'tan gelen push: gerçek push anı ve push eden kişi.
    public class SourcePush
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string? PusherLogin { get; set; }
        public string PusherName { get; set; } = string.Empty;
        public string? PusherEmail { get; set; }
        public DateTime PushedAt { get; set; }
        public string HeadSha { get; set; } = string.Empty;
        public ICollection<SourcePushCommit> Commits { get; set; } = new List<SourcePushCommit>();
    }

    public class SourcePushCommit
    {
        public int PushId { get; set; }
        public string Sha { get; set; } = string.Empty;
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
