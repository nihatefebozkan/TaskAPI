namespace TaskAPI.Domain.Dtos
{
    public class ProfileResponseDto
    {
        public int Id { get; set; }
        public required string Username { get; set; }
        public string Culture { get; set; } = "tr";
        public string Theme { get; set; } = "system";
        public string? GitHubLogin { get; set; }
    }
}