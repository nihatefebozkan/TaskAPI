using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Middleware;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UserController(IUserService userService, ILogger<UserController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("GetAll")]
        [RequirePermission(AppModule.Users, PermissionLevel.View)]
        public async Task<IActionResult> GetAll([FromQuery] UserFilterDto filter)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var users = await userService.GetAll(filter);

                    return Ok(users);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        [HttpGet("Avatar")]
        public async Task<IActionResult> GetAvatar(string username)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var avatar = await userService.GetAvatar(username);

                    if (avatar is null)
                        return NoContent();

                    // Resim değişince/silinince eski hali önbellekten gösterilmesin.
                    Response.Headers.CacheControl = "private, no-cache";
                    return File(avatar.Content, avatar.ContentType);

                }, logger, httpContextAccessor, nameof(GetAvatar));
        }

        [HttpPost("Avatar")]
        [RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<IActionResult> UploadAvatar(IFormFile file)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    AvatarRules.EnsureSize(file?.Length ?? 0);

                    using var stream = new MemoryStream();
                    await file!.CopyToAsync(stream);

                    return Ok(await userService.UploadAvatar(stream.ToArray()));

                }, logger, httpContextAccessor, nameof(UploadAvatar));
        }

        [HttpDelete("Avatar")]
        public async Task<IActionResult> DeleteAvatar()
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () => Ok(await userService.DeleteAvatar()),
                logger, httpContextAccessor, nameof(DeleteAvatar));
        }

        [HttpGet("{id}")]
        [RequirePermission(AppModule.Users, PermissionLevel.View)]
        public async Task<IActionResult> Get(int id)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var user = await userService.Get(id);

                    return Ok(user);

                }, logger, httpContextAccessor, nameof(Get));
        }
    }
}