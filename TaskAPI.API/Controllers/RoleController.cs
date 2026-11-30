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
    public class RoleController(IRoleService roleService, ILogger<RoleController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("MyPermissions")]
        public async Task<IActionResult> MyPermissions()
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var permissions = await roleService.GetMyPermissions();

                    return Ok(permissions);

                }, logger, httpContextAccessor, nameof(MyPermissions));
        }

        [HttpPost("Create")]
        [RequireAdmin]
        public async Task<IActionResult> Create(RoleDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var role = await roleService.Add(dto);

                    return Ok(role);

                }, logger, httpContextAccessor, nameof(Create));
        }

        [HttpPost("Update")]
        [RequireAdmin]
        public async Task<IActionResult> Update(int id, RoleDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var role = await roleService.Update(id, dto);

                    return Ok(role);

                }, logger, httpContextAccessor, nameof(Update));
        }

        [HttpGet("{id}")]
        [RequireAdmin]
        public async Task<IActionResult> Get(int id)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var role = await roleService.Get(id);

                    return Ok(role);

                }, logger, httpContextAccessor, nameof(Get));
        }

        [HttpGet("GetAll")]
        [RequireAdmin]
        public async Task<IActionResult> GetAll()
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var roles = await roleService.GetAll();

                    return Ok(roles);

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        [HttpDelete("{id}")]
        [RequireAdmin]
        public async Task<IActionResult> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var deleted = await roleService.Delete(id);

                    return Ok(deleted);

                }, logger, httpContextAccessor, nameof(Delete));
        }

        [HttpPost("SetUserRoles")]
        [RequireAdmin]
        public async Task<IActionResult> SetUserRoles(int userId, [FromBody] List<int> roleIds)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var user = await roleService.SetUserRoles(userId, roleIds);

                    return Ok(user);

                }, logger, httpContextAccessor, nameof(SetUserRoles));
        }

        [HttpPost("SetAdmin")]
        [RequireAdmin]
        public async Task<IActionResult> SetAdmin(int userId, bool isAdmin)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var user = await roleService.SetAdmin(userId, isAdmin);

                    return Ok(user);

                }, logger, httpContextAccessor, nameof(SetAdmin));
        }

        [HttpGet("ManagedProjects")]
        [RequirePermission(AppModule.Roles, PermissionLevel.View)]
        public async Task<IActionResult> ManagedProjects()
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var projects = await roleService.GetManagedProjects();

                    return Ok(projects);

                }, logger, httpContextAccessor, nameof(ManagedProjects));
        }

        [HttpGet("ProjectMembers")]
        [RequirePermission(AppModule.Roles, PermissionLevel.View)]
        public async Task<IActionResult> ProjectMembers(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var members = await roleService.GetProjectMembers(projectId);

                    return Ok(members);

                }, logger, httpContextAccessor, nameof(ProjectMembers));
        }

        [HttpPost("SetMemberPermissions")]
        [RequirePermission(AppModule.Roles, PermissionLevel.Contributor)]
        public async Task<IActionResult> SetMemberPermissions(int projectId, int userId, [FromBody] List<ProjectPermission> permissions)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var members = await roleService.SetMemberPermissions(projectId, userId, permissions);

                    return Ok(members);

                }, logger, httpContextAccessor, nameof(SetMemberPermissions));
        }
    }
}