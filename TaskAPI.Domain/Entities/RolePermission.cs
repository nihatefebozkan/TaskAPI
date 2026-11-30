using TaskAPI.Domain.Enums;

namespace TaskAPI.Domain.Entities
{
    public class RolePermission
    {
        public int RoleId { get; set; }
        public AppModule Module { get; set; }
        public PermissionLevel Level { get; set; }
    }
}