using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    // Kullanıcı detayı: kullanıcının kayıtlı olduğu projeler ve o projelerdeki yetkileri (tek istekte).
    public class UserProjectDto
    {
        public int ProjectId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsPersonal { get; set; }
        public bool IsClosed { get; set; }
        public bool IsManager { get; set; }
        public DateTime? AddedAt { get; set; }
        public List<ProjectPermission> Permissions { get; set; } = new();
    }
}
