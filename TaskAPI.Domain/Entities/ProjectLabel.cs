namespace TaskAPI.Domain.Entities
{
    // Projeye özel etiket; yönetici tanımlar, görevlere takılır.
    public class ProjectLabel
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
    }
}
