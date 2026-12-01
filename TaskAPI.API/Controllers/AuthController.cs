using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(
        IAccountService authService,
        ILogger<AuthController> logger,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration) : ControllerBase
    {
        private const string RefreshCookieName = "TaskAPI.Refresh";
        [HttpPost("ChangePassword")]
        public async Task<IActionResult> ChangePassword(ChangePasswordRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    dto.CurrentPassword = DecodePassword(dto.CurrentPassword);
                    dto.NewPassword = DecodePassword(dto.NewPassword);

                    // Bu cihazın oturumu korunur, diğer cihazlar çıkış yapar.
                    var changed = await authService.ChangePassword(dto, Request.Cookies[RefreshCookieName]);

                    return Ok(changed);

                }, logger, httpContextAccessor, nameof(ChangePassword));
        }

        [HttpPost("Culture")]
        public async Task<IActionResult> ChangeCulture(string culture)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var changed = await authService.ChangeCulture(culture);

                    return Ok(changed);

                }, logger, httpContextAccessor, nameof(ChangeCulture));
        }

        // GitHub kullanıcı adı: commit'ler bu adla kişiye bağlanır. Boş gönderilirse kaldırılır.
        [HttpPost("GitHub")]
        public async Task<IActionResult> ChangeGitHubLogin(string? login)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () => Ok(await authService.ChangeGitHubLogin(login)),
                logger, httpContextAccessor, nameof(ChangeGitHubLogin));
        }

        // Tema tercihi (system / light / dark) hesapta saklanır; arayüz açılışta profilden okur.
        [HttpPost("Theme")]
        public async Task<IActionResult> ChangeTheme(string theme)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var changed = await authService.ChangeTheme(theme);

                    return Ok(changed);

                }, logger, httpContextAccessor, nameof(ChangeTheme));
        }

        [HttpGet("Profile")]
        public async Task<IActionResult> GetProfile()
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var profile = await authService.GetProfile();

                    return Ok(profile);

                }, logger, httpContextAccessor, nameof(GetProfile));
        }

        [AllowAnonymous]
        [HttpPost("Register")]
        public async Task<IActionResult> Register(LoginRequestDto loginRequestDto)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    EnsureRequestHeader();

                    loginRequestDto.Password = DecodePassword(loginRequestDto.Password);

                    var isRegistered = await authService.Register(loginRequestDto);

                    if (!isRegistered)
                        throw new TaskApiException(ErrorCodes.Conflict, "Username already exists.", 409);

                    return Ok(isRegistered);

                }, logger, httpContextAccessor, nameof(Register));
        }

        [AllowAnonymous]
        [HttpPost("Login")]
        public async Task<IActionResult> Login(LoginRequestDto loginRequestDto)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    EnsureRequestHeader();

                    loginRequestDto.Password = DecodePassword(loginRequestDto.Password);

                    var result = await authService.Login(loginRequestDto);

                    WriteRefreshCookie(result.RefreshToken, result.RefreshTokenExpireAt);

                    return Ok(result.Response);

                }, logger, httpContextAccessor, nameof(Login));
        }

        [AllowAnonymous]
        [HttpPost("Refresh")]
        public async Task<IActionResult> Refresh()
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    EnsureRequestHeader();

                    var refreshToken = Request.Cookies[RefreshCookieName];

                    if (string.IsNullOrWhiteSpace(refreshToken))
                        throw new TaskApiException(ErrorCodes.Unauthorized, "Session has expired.", 401);

                    try
                    {
                        var result = await authService.Refresh(refreshToken);

                        WriteRefreshCookie(result.RefreshToken, result.RefreshTokenExpireAt);

                        return Ok(result.Response);
                    }
                    catch (TaskApiException exception)
                        when (exception.errorModel.StatusCode == 400 ||
                              exception.errorModel.StatusCode == 401)
                    {
                        DeleteRefreshCookie();
                        throw;
                    }

                }, logger, httpContextAccessor, nameof(Refresh));
        }

        [AllowAnonymous]
        [HttpPost("Logout")]
        public async Task<IActionResult> Logout()
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    EnsureRequestHeader();

                    var refreshToken = Request.Cookies[RefreshCookieName];

                    try
                    {
                        if (!string.IsNullOrWhiteSpace(refreshToken))
                            await authService.Logout(refreshToken);

                        return Ok(true);
                    }
                    finally
                    {
                        DeleteRefreshCookie();
                    }

                }, logger, httpContextAccessor, nameof(Logout));
        }

        private static string DecodePassword(string? password)
        {
            if (string.IsNullOrEmpty(password))
                return string.Empty;

            try
            {
                var passwordBytes = Convert.FromBase64String(password);

                return new UTF8Encoding(false, true).GetString(passwordBytes);
            }
            catch (Exception ex) when (ex is FormatException or DecoderFallbackException)
            {
                throw new TaskApiException(ErrorCodes.BadRequest, "Password encoding is invalid.", 400);
            }
        }

        private void EnsureRequestHeader()
        {
            if (Request.Headers["X-TaskAPI-Request"] != "1")
                throw new TaskApiException(ErrorCodes.BadRequest, "Required request header is missing or invalid.", 400);
        }

        // Auth:SecureCookie=false yalnız HTTPS'siz yayında (ör. yerel ağ IP'si) kullanılır; o durumda çerez aynı site içindir.
        private CookieOptions CreateRefreshCookieOptions()
        {
            var secure = configuration.GetValue("Auth:SecureCookie", true);

            return new CookieOptions
            {
                HttpOnly = true,
                Secure = secure,
                SameSite = secure ? SameSiteMode.None : SameSiteMode.Lax,
                Path = "/api/Auth"
            };
        }

        private void WriteRefreshCookie(string refreshToken, DateTime expireAt)
        {
            var options = CreateRefreshCookieOptions();

            options.Expires = new DateTimeOffset(expireAt);

            Response.Cookies.Append(RefreshCookieName, refreshToken, options);
            Response.Headers["Cache-Control"] = "no-store";
        }

        private void DeleteRefreshCookie()
        {
            Response.Cookies.Delete(
                RefreshCookieName,
                CreateRefreshCookieOptions());

            Response.Headers["Cache-Control"] = "no-store";
        }
    }
}