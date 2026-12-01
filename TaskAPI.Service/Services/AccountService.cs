using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Core.Rules.Technical;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;


namespace TaskAPI.Service.Services
{
    public class AccountService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ILogger<AccountService> logger,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration,
        JwtHelper jwtHelper) : IAccountService //dependency injection for IUserRepository
    {

        private const string DummyHash =
            "v1.600000.AAAAAAAAAAAAAAAAAAAAAA==.AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";
        public async Task<bool> ChangePassword(ChangePasswordRequestDto dto, string? currentRefreshToken)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    AccountRules.EnsurePasswordChange(dto);

                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var user = UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    var verified = passwordHasher.Verify(dto.CurrentPassword, user.PasswordHash);
                    AccountAccessRules.EnsureCurrentPassword(verified);
                    AccountAccessRules.EnsureNewPassword(passwordHasher.Verify(dto.NewPassword, user.PasswordHash));

                    var newPasswordHash = passwordHasher.Hash(dto.NewPassword);
                    AccountRules.EnsurePasswordHash(newPasswordHash);

                    var changed = await userRepository.ChangePassword(userId, user.PasswordHash, newPasswordHash);
                    AccountAccessRules.EnsurePasswordChanged(changed);

                    var keepTokenHash = string.IsNullOrWhiteSpace(currentRefreshToken) ? null : jwtHelper.HashRefreshToken(currentRefreshToken);
                    await userRepository.DeleteOtherSessions(userId, keepTokenHash);

                    return true;

                }, logger, httpContextAccessor, nameof(ChangePassword));
        }
        // Dil tercihi kaydedilir; yeni erişim anahtarı (Refresh) culture claim'ini taşır.
        public async Task<bool> ChangeCulture(string culture)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var normalizedCulture = AccountRules.NormalizeCulture(culture);

                    UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    return await userRepository.SetCulture(userId, normalizedCulture);

                }, logger, httpContextAccessor, nameof(ChangeCulture));
        }

        // Tema tercihi kaydedilir; erişim anahtarına yazılmaz, arayüz profilden okur.
        public async Task<bool> ChangeTheme(string theme)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var normalizedTheme = AccountRules.NormalizeTheme(theme);

                    UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    return await userRepository.SetTheme(userId, normalizedTheme);

                }, logger, httpContextAccessor, nameof(ChangeTheme));
        }

        public async Task<ProfileResponseDto> GetProfile()
        {
            return await MethodExecutor.ExecuteAsync<ProfileResponseDto>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var user = UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    return new ProfileResponseDto
                    {
                        Id = user.Id,
                        Username = user.Username,
                        Culture = user.Culture,
                        Theme = user.Theme,
                        GitHubLogin = user.GitHubLogin,
                    };

                }, logger, httpContextAccessor, nameof(GetProfile));
        }

        // Commit'ler bu kullanıcı adıyla kişiye bağlanır; geçmiş commit'ler de hemen bu kişiye sayılır.
        public async Task<ProfileResponseDto> ChangeGitHubLogin(string? login)
        {
            return await MethodExecutor.ExecuteAsync<ProfileResponseDto>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var user = UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));
                    var normalized = AccountRules.NormalizeGitHubLogin(login);

                    if (normalized is not null)
                        AccountRules.EnsureGitHubLoginFree(await userRepository.IsGitHubLoginTaken(normalized, userId));

                    await userRepository.SetGitHubLogin(userId, normalized);

                    return new ProfileResponseDto
                    {
                        Id = user.Id,
                        Username = user.Username,
                        Culture = user.Culture,
                        Theme = user.Theme,
                        GitHubLogin = normalized,
                    };

                }, logger, httpContextAccessor, nameof(ChangeGitHubLogin));
        }
        public async Task<bool> Register(LoginRequestDto loginRequestDto)
        {
            return await MethodExecutor.ExecuteAsync(async () =>
            {
                AccountRules.EnsureRegistration(loginRequestDto);

                if (AccountRules.IsReservedUsername(loginRequestDto.Username, configuration["Admin:Username"]))
                {
                    return false; // Reserved username
                }

                var existingUser = await userRepository.GetByUsername(loginRequestDto.Username);
                if (!AccountRules.IsUsernameAvailable(existingUser))
                {
                    return false; // User already exists
                }

                var passwordHash = passwordHasher.Hash(loginRequestDto.Password);
                AccountRules.EnsurePasswordHash(passwordHash);
                var user = new TaskAPI.Domain.Entities.User(loginRequestDto.Username, passwordHash, DateTime.UtcNow);
                await userRepository.AddAsync(user, RoleRules.DefaultRoleId);
                return true; // User registered successfully
            }, logger, httpContextAccessor, "Register");
            // burda tek tek tanımlama useri direkt altına yaz
        }

        public async Task<(LoginResponseDto Response, string RefreshToken, DateTime RefreshTokenExpireAt)> Login(LoginRequestDto loginRequestDto)
        {
            return await MethodExecutor.ExecuteAsync<(LoginResponseDto Response, string RefreshToken, DateTime RefreshTokenExpireAt)>(
                async () =>
                {
                    AccountRules.EnsureCredentials(loginRequestDto);

                    var existingUser = await userRepository.GetByUsername(loginRequestDto.Username);
                    var verified = passwordHasher.Verify(loginRequestDto.Password, existingUser?.PasswordHash ?? DummyHash);
                    var user = AccountAccessRules.RequireLoginUser(existingUser);
                    AccountAccessRules.EnsurePassword(verified);

                    var refreshTokenLifeTimeSeconds = configuration.GetValue<int>("Jwt:RefreshTokenLifeTimeSeconds");

                    TokenRules.EnsureRefreshTokenLifetime(refreshTokenLifeTimeSeconds);

                    var accessToken = jwtHelper.CreateAccessToken(user.Id, user.Culture);
                    var response = new LoginResponseDto
                    {
                        AccessToken = accessToken.AccessToken,
                        //ExpireAt = accessToken.ExpireAt
                    };
                    var refreshToken = jwtHelper.CreateRefreshToken();
                    var refreshTokenExpireAt = DateTime.UtcNow.AddSeconds(refreshTokenLifeTimeSeconds);

                    var now = DateTime.UtcNow;
                    await userRepository.AddSession(new TaskAPI.Domain.Entities.UserSession
                    {
                        UserId = user.Id,
                        TokenHash = jwtHelper.HashRefreshToken(refreshToken),
                        ExpireAt = refreshTokenExpireAt,
                        CreatedAt = now,
                        LastUsedAt = now
                    }, AccountAccessRules.MaxSessionsPerUser);

                    //response.RefreshToken = refreshToken;
                    //response.RefreshTokenExpireAt = refreshTokenExpireAt;

                    return (Response: response, RefreshToken: refreshToken, RefreshTokenExpireAt: refreshTokenExpireAt);
                }, logger, httpContextAccessor, nameof(Login));
        }

        public async Task<(LoginResponseDto Response, string RefreshToken, DateTime RefreshTokenExpireAt)> Refresh(string refreshToken)
        {
            return await MethodExecutor.ExecuteAsync<(LoginResponseDto Response, string RefreshToken, DateTime RefreshTokenExpireAt)>(
                async () =>
                {
                    var tokenHash = jwtHelper.HashRefreshToken(refreshToken);
                    var now = DateTime.UtcNow;
                    var session = AccountAccessRules.RequireSession(await userRepository.GetSession(tokenHash), now);
                    var user = AccountAccessRules.RequireRefreshUser(await userRepository.GetById(session.UserId));

                    var accessToken = jwtHelper.CreateAccessToken(user.Id, user.Culture);
                    var response = new LoginResponseDto
                    {
                        AccessToken = accessToken.AccessToken,
                        //ExpireAt = accessToken.ExpireAt
                    };
                    var newRefreshToken = jwtHelper.CreateRefreshToken();

                    var rotated = await userRepository.RotateSession(tokenHash, jwtHelper.HashRefreshToken(newRefreshToken), now);

                    AccountAccessRules.EnsureRefreshRotation(rotated);

                    //response.RefreshToken = newRefreshToken;
                    //response.RefreshTokenExpireAt = DateTime.SpecifyKind(user.RefreshTokenExpireAt!.Value, DateTimeKind.Utc);

                    return (Response: response, RefreshToken: newRefreshToken, RefreshTokenExpireAt: DateTime.SpecifyKind(session.ExpireAt, DateTimeKind.Utc));

                }, logger, httpContextAccessor, nameof(Refresh));
        }

        public async Task<bool> Logout(string refreshToken)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var tokenHash = jwtHelper.HashRefreshToken(refreshToken);

                    await userRepository.DeleteSession(tokenHash);

                    return true;

                }, logger, httpContextAccessor, nameof(Logout));
        }

    }
}
