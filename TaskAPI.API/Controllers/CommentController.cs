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
    public class CommentController(ICommentService commentService, ILogger<CommentController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll(int taskId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await commentService.GetAll(taskId)),
                logger, httpContextAccessor, nameof(GetAll));
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create(TaskCommentDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await commentService.Add(dto)),
                logger, httpContextAccessor, nameof(Create));
        }

        [HttpPut("Update")]
        public async Task<IActionResult> Update(int id, TaskCommentDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await commentService.Update(id, dto)),
                logger, httpContextAccessor, nameof(Update));
        }

        [HttpDelete("Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await commentService.Delete(id)),
                logger, httpContextAccessor, nameof(Delete));
        }
    }
}
