namespace TaskAPI.Domain.Dtos
{
    public class MyPermissionsDto
    {
        public List<RolePermissionDto> Permissions { get; set; } = new();
        public bool IsAdmin { get; set; }
        public bool IsMainAdmin { get; set; }
    }
}