namespace TaskAPI.Domain.Dtos
{
    public class AvatarDto
    {
        public byte[] Content { get; set; } = [];
        public string ContentType { get; set; } = "image/jpeg";
    }
}
