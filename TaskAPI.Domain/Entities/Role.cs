namespace TaskAPI.Domain.Entities
{
    public class Role
    {
        public Role(string name, DateTime createdAt)
        {
            Name = name;
            CreatedAt = createdAt;
        }
        private Role() { } // for EF Core

        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
        public DateTime CreatedAt { get; set; }
        public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
    }
}