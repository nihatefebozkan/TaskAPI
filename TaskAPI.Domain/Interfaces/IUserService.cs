using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface IUserService
    {
        Task<List<UserDto>> GetAll(UserFilterDto filter);
        Task<UserDto> Get(int id);
        Task<bool> UploadAvatar(byte[] content);
        Task<bool> DeleteAvatar();
        Task<AvatarDto?> GetAvatar(string username);
    }
}