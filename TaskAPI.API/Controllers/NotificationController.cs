using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskAPI.Core.Helpers;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationController(INotificationService notificationService, ILogger<NotificationController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("Mine")]
        public async Task<IActionResult> Mine()
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await notificationService.GetMine()),
                logger, httpContextAccessor, nameof(Mine));
        }

        [HttpGet("UnreadCount")]
        public async Task<IActionResult> UnreadCount()
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await notificationService.GetUnreadCount()),
                logger, httpContextAccessor, nameof(UnreadCount));
        }

        [HttpPost("MarkRead")]
        public async Task<IActionResult> MarkRead(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await notificationService.MarkRead(id)),
                logger, httpContextAccessor, nameof(MarkRead));
        }

        [HttpPost("MarkAllRead")]
        public async Task<IActionResult> MarkAllRead()
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await notificationService.MarkAllRead()),
                logger, httpContextAccessor, nameof(MarkAllRead));
        }
    }
}
