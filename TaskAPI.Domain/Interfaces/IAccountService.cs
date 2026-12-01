using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface IAccountService
    {
        Task<ProfileResponseDto> GetProfile();
        Task<bool> ChangePassword(ChangePasswordRequestDto dto, string? currentRefreshToken);
        Task<bool> Register(LoginRequestDto loginRequestDto);
        Task<(LoginResponseDto Response, string RefreshToken, DateTime RefreshTokenExpireAt)> Login(LoginRequestDto loginRequestDto);
        Task<(LoginResponseDto Response, string RefreshToken, DateTime RefreshTokenExpireAt)> Refresh(string refreshToken);
        Task<bool> Logout(string refreshToken);
        Task<bool> ChangeCulture(string culture);
        Task<bool> ChangeTheme(string theme);
        Task<ProfileResponseDto> ChangeGitHubLogin(string? login);
    }
}
