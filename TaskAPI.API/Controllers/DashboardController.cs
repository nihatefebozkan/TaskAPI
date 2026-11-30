using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskAPI.Core.Helpers;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController(IDashboardService dashboardService, ILogger<DashboardController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("Summary")]
        // managed=true: yönettiğim projelerdeki bütün görevler (kime atandığına bakılmaksızın).
        public async Task<IActionResult> Summary(int? projectId, bool managed = false)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var summary = await dashboardService.GetSummary(projectId, managed);

                    return Ok(summary);

                }, logger, httpContextAccessor, nameof(Summary));
        }
    }
}
