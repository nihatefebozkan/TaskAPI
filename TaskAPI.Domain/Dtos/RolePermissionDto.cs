using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Dtos
{
    public class RolePermissionDto
    {
        public AppModule Module { get; set; }
        public PermissionLevel Level { get; set; }
    }
}