namespace TaskAPI.Domain.Dtos
{
    public class UserFilterDto
    {
        public string? Username { get; set; }
        public int? RoleId { get; set; }
        public DateTime? CreatedFrom { get; set; }
        public DateTime? CreatedTo { get; set; }
    }
}