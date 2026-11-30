namespace TaskAPI.Domain.Entities
{
    // Alt görev: görevin içindeki yapılacaklar maddesi.
    public class SubTask
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsDone { get; set; }
        public int Order { get; set; }
        public int CreatedById { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
