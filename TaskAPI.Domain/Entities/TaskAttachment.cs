namespace TaskAPI.Domain.Entities
{
    // Görev eki: dosya sunucu diskinde StoredName adıyla durur; FileName kullanıcının yüklediği addır.
    public class TaskAttachment
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public int UserId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string StoredName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
