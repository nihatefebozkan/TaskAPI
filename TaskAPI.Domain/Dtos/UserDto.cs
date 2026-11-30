namespace TaskAPI.Domain.Dtos
{
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsMainAdmin { get; set; }
        public List<RoleSummaryDto> Roles { get; set; } = new();
    }
}