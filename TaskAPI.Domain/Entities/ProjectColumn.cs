namespace TaskAPI.Domain.Entities
{
    // Projenin pano sütunu. Türü sıradaki yerinden çıkar: ilk = başlangıç, son = tamamlandı, aradakiler = devam ediyor.
    public class ProjectColumn
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Order { get; set; }
        // Kaynağı olan projede sistem sütunu "Onay bekliyor": teslim edilen görevler burada durur.
        public bool IsReview { get; set; }
    }
}
