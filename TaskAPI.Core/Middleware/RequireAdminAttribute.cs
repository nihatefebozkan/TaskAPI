using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Core.Middleware
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class RequireAdminAttribute : Attribute, IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var roleService = context.HttpContext.RequestServices.GetRequiredService<IRoleService>();

            await roleService.EnsureAdmin();

            await next();
        }
    }
}