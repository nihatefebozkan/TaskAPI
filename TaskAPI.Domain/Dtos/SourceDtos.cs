namespace TaskAPI.Domain.Dtos
{
    public class SourceUploadFile
    {
        public string Path { get; set; } = string.Empty;
        public byte[] Content { get; set; } = [];
    }

    public class SourceEntryDto
    {
        public string Path { get; set; } = string.Empty;
        public long Size { get; set; }
        public string Sha { get; set; } = string.Empty;
    }

    // Proje sayfası → Kaynaklar. Senkronize edilen sürüm indirilebilir.
    public class SourceStatusDto
    {
        public bool HasSource { get; set; }
        public bool CanManage { get; set; }
        public string? HeadCommit { get; set; }
        public int FileCount { get; set; }
        public long TotalBytes { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedByUsername { get; set; }
        public string? SyncedCommit { get; set; }
        public DateTime? SyncedAt { get; set; }
        public bool IsUpToDate { get; set; }
        public List<SourceEntryDto> Files { get; set; } = new();
    }

    // Teslim: tarayıcı klasördeki her dosyanın git özetini (blob sha) gönderir.
    public class SourceManifestEntry
    {
        public string Path { get; set; } = string.Empty;
        public string Sha { get; set; } = string.Empty;
    }

    public class SubmissionPrepareDto
    {
        public int TaskId { get; set; }
        // true: yalnız seçilen dosyalar eklenir/değişir, diğer dosyalara dokunulmaz (silme yok).
        // false: seçilen klasör projenin tam hali sayılır; listede olmayan dosyalar silinir.
        public bool Partial { get; set; }
        // Kısmi teslimde tamamen gönderilen klasörler: bu klasörlerin içinde listede olmayan dosyalar silinir.
        public List<string> Scopes { get; set; } = new();
        public List<SourceManifestEntry> Files { get; set; } = new();
    }

    // Sunucunun cevabı: yalnız bu dosyaların içeriği yüklenir; listede olmayan dosyalar silinmiş sayılır.
    public class SubmissionPlanDto
    {
        public string BaseCommit { get; set; } = string.Empty;
        public List<string> Needed { get; set; } = new();
        public List<string> Added { get; set; } = new();
        public List<string> Deleted { get; set; } = new();
        public int Unchanged { get; set; }
    }

    // Depoya yazılacak ağaç öğesi: ya mevcut blob (ExistingSha) ya da yeni içerik.
    public class SourceTreeItem
    {
        public string Path { get; set; } = string.Empty;
        public string? ExistingSha { get; set; }
        public byte[]? Content { get; set; }
    }

    public class SubmissionDto
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public Enums.SubmissionStatus Status { get; set; }
        public int ChangedFiles { get; set; }
        public string CommitSha { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? ReviewedByUsername { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewNote { get; set; }
    }

    public class SubmissionListDto
    {
        public bool HasSource { get; set; }
        public bool CanSubmit { get; set; }
        public bool CanReview { get; set; }
        public bool IsSynced { get; set; }
        public List<SubmissionDto> Items { get; set; } = new();
    }

    public class DiffFileDto
    {
        public string Path { get; set; } = string.Empty;
        public string? OldPath { get; set; }
        public string Status { get; set; } = string.Empty;
        public int Additions { get; set; }
        public int Deletions { get; set; }
        public bool IsBinary { get; set; }
    }

    // Değişiklikler güncel ana dala göre: yönetici onaylarsa ana dal tam olarak bu hale gelir.
    public class SubmissionDiffDto
    {
        public List<DiffFileDto> Files { get; set; } = new();
        public string Patch { get; set; } = string.Empty;
        public bool Truncated { get; set; }
    }

    public class SourceArchiveDto
    {
        public string FileName { get; set; } = string.Empty;
        public byte[] Content { get; set; } = [];
    }
}
