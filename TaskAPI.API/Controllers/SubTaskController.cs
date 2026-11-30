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
    public class SubTaskController(ISubTaskService subTaskService, ILogger<SubTaskController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll(int taskId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await subTaskService.GetAll(taskId)),
                logger, httpContextAccessor, nameof(GetAll));
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create(SubTaskDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await subTaskService.Add(dto)),
                logger, httpContextAccessor, nameof(Create));
        }

        [HttpPut("Update")]
        public async Task<IActionResult> Update(int id, SubTaskDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await subTaskService.Update(id, dto)),
                logger, httpContextAccessor, nameof(Update));
        }

        [HttpDelete("Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await subTaskService.Delete(id)),
                logger, httpContextAccessor, nameof(Delete));
        }
    }
}
