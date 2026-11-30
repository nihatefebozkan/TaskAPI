using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Core.Middleware
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class RequirePermissionAttribute(AppModule module, PermissionLevel level) : Attribute, IAsyncActionFilter
    {
        public AppModule Module { get; } = module;
        public PermissionLevel Level { get; } = level;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var roleService = context.HttpContext.RequestServices.GetRequiredService<IRoleService>();

            await roleService.EnsurePermission(Module, Level);

            await next();
        }
    }
}