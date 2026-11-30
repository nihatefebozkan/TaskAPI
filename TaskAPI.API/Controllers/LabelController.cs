using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskAPI.Core.Helpers;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class LabelController(ILabelService labelService, ILogger<LabelController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await labelService.GetAll(projectId)),
                logger, httpContextAccessor, nameof(GetAll));
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create(ProjectLabelDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await labelService.Add(dto)),
                logger, httpContextAccessor, nameof(Create));
        }

        [HttpPut("Update")]
        public async Task<IActionResult> Update(int id, ProjectLabelDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await labelService.Update(id, dto)),
                logger, httpContextAccessor, nameof(Update));
        }

        [HttpDelete("Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await labelService.Delete(id)),
                logger, httpContextAccessor, nameof(Delete));
        }

        [HttpPut("SetTaskLabels")]
        public async Task<IActionResult> SetTaskLabels(int taskId, List<int> labelIds)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await labelService.SetTaskLabels(taskId, labelIds)),
                logger, httpContextAccessor, nameof(SetTaskLabels));
        }
    }
}
