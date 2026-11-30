namespace TaskAPI.Domain.Dtos
{
    public class RoleDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public bool IsSystem { get; set; }
        public DateTime CreatedAt { get; set; }
        public int UserCount { get; set; }
        public List<RolePermissionDto> Permissions { get; set; } = new();
    }
}