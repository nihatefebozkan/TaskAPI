using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Middleware;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProjectController(IProjectService projectService, ILogger<ProjectController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpPost("Create")]
        public async Task<IActionResult> Create(ProjectDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var project = await projectService.Add(dto);

                    return Ok(project);

                }, logger, httpContextAccessor, nameof(Create));
        }

        [HttpPost("Update")]
        public async Task<IActionResult> Update(int id, ProjectDto dto, bool adjustTasks = false)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var project = await projectService.Update(id, dto, adjustTasks);

                    return Ok(project);

                }, logger, httpContextAccessor, nameof(Update));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var project = await projectService.Get(id);

                    return Ok(project);

                }, logger, httpContextAccessor, nameof(Get));
        }

        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll()
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var projects = await projectService.GetAll();

                    return Ok(projects);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        [HttpGet("Members")]
        public async Task<IActionResult> Members(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var members = await projectService.GetMembers(id);

                    return Ok(members);

                }, logger, httpContextAccessor, nameof(Members));
        }

        [HttpGet("FindUser")]
        public async Task<IActionResult> FindUser(int id, int userId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var user = await projectService.FindUser(id, userId);

                    return Ok(user);

                }, logger, httpContextAccessor, nameof(FindUser));
        }

        [HttpGet("Summary")]
        public async Task<IActionResult> Summary(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.GetSummary(id)),
                logger, httpContextAccessor, nameof(Summary));
        }

        [HttpGet("Columns")]
        public async Task<IActionResult> Columns(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.GetColumns(id)),
                logger, httpContextAccessor, nameof(Columns));
        }

        [HttpPost("AddColumn")]
        public async Task<IActionResult> AddColumn(ProjectColumnDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.AddColumn(dto)),
                logger, httpContextAccessor, nameof(AddColumn));
        }

        [HttpPut("RenameColumn")]
        public async Task<IActionResult> RenameColumn(int columnId, string? name)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.RenameColumn(columnId, name)),
                logger, httpContextAccessor, nameof(RenameColumn));
        }

        [HttpPut("ReorderColumns")]
        public async Task<IActionResult> ReorderColumns(ColumnOrderDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.ReorderColumns(dto)),
                logger, httpContextAccessor, nameof(ReorderColumns));
        }

        [HttpDelete("DeleteColumn")]
        public async Task<IActionResult> DeleteColumn(int columnId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.DeleteColumn(columnId)),
                logger, httpContextAccessor, nameof(DeleteColumn));
        }

        [HttpGet("SearchUsers")]
        public async Task<IActionResult> SearchUsers(int id, string? search)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var users = await projectService.SearchUsers(id, search);

                    return Ok(users);

                }, logger, httpContextAccessor, nameof(SearchUsers));
        }

        [HttpPost("AddMember")]
        public async Task<IActionResult> AddMember(int id, int userId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var members = await projectService.AddMember(id, userId);

                    return Ok(members);

                }, logger, httpContextAccessor, nameof(AddMember));
        }

        [HttpPost("Leave")]
        public async Task<IActionResult> Leave(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var left = await projectService.Leave(id);

                    return Ok(left);

                }, logger, httpContextAccessor, nameof(Leave));
        }

        [HttpDelete("RemoveMember")]
        public async Task<IActionResult> RemoveMember(int id, int userId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.RemoveMember(id, userId)),
                logger, httpContextAccessor, nameof(RemoveMember));
        }

        [HttpPost("Close")]
        public async Task<IActionResult> Close(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.Close(id)),
                logger, httpContextAccessor, nameof(Close));
        }

        [HttpPost("Reopen")]
        public async Task<IActionResult> Reopen(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.Reopen(id)),
                logger, httpContextAccessor, nameof(Reopen));
        }

        // Kullanıcılar ekranı → detay: kullanıcının projeleri ve yetkileri.
        [HttpGet("UserProjects")]
        [RequirePermission(AppModule.Users, PermissionLevel.View)]
        public async Task<IActionResult> UserProjects(int userId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await projectService.GetUserProjects(userId)),
                logger, httpContextAccessor, nameof(UserProjects));
        }

        [HttpPost("TransferManager")]
        public async Task<IActionResult> TransferManager(int id, int userId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var project = await projectService.TransferManager(id, userId);

                    return Ok(project);

                }, logger, httpContextAccessor, nameof(TransferManager));
        }
    }
}