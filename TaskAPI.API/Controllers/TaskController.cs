using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Middleware;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;


namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TaskController(ITaskService taskService, ILogger<TaskController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpPost("Create")]
        public async Task<IActionResult> Create(TaskDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var task = await taskService.Add(dto) ?? throw new ArgumentException("Failed to create task.");

                    return Ok(task);

                }, logger, httpContextAccessor, nameof(Create));

        }

        [HttpPost("Update")] //post
        //[HttpPut("{id}")] //post
        public async Task<IActionResult> Update(int id, TaskDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                 {
                     var task = await taskService.Update(id, dto) ?? throw new ArgumentException("Task not found.");

                     return Ok(task);

                 }, logger, httpContextAccessor, nameof(Update));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id) //dto gidecek
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var task = await taskService.Get(id) ?? throw new ArgumentException("Task not found.");

                    return Ok(task);

                }, logger, httpContextAccessor, nameof(Get));
        }

        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll([FromQuery] TaskFilterDto filter)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var tasks = await taskService.GetAll(filter) ?? throw new ArgumentException("No tasks found.");

                    return Ok(tasks);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id) //dto gidecek
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var deletedTask = await taskService.Delete(id);
                    if (!deletedTask)
                        throw new ArgumentException("Task not found.");

                    return Ok(deletedTask);

                }, logger, httpContextAccessor, nameof(Delete));
        }

        [HttpGet("Deleted")]
        public async Task<IActionResult> Deleted(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var tasks = await taskService.GetDeleted(projectId);

                    return Ok(tasks);

                }, logger, httpContextAccessor, nameof(Deleted));
        }

        [HttpPost("Restore")]
        public async Task<IActionResult> Restore(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var task = await taskService.Restore(id);

                    return Ok(task);

                }, logger, httpContextAccessor, nameof(Restore));
        }

        [HttpPost("Take")]
        public async Task<IActionResult> Take(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var task = await taskService.Take(id);

                    return Ok(task);

                }, logger, httpContextAccessor, nameof(Take));
        }

        [RequireAdmin]
        [HttpGet("AdminList")]
        public async Task<IActionResult> AdminList([FromQuery] AdminTaskFilterDto filter)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var tasks = await taskService.GetAllForAdmin(filter);

                    return Ok(tasks);

                }, logger, httpContextAccessor, nameof(AdminList));
        }

        [HttpPost("Release")]
        public async Task<IActionResult> Release(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var task = await taskService.Release(id);

                    return Ok(task);

                }, logger, httpContextAccessor, nameof(Release));
        }
    }
}
