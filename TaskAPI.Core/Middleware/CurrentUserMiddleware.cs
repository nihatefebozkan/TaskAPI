using Microsoft.AspNetCore.Http;
using TaskAPI.Core.Rules.Access;

namespace TaskAPI.Core.Middleware
{
    public class CurrentUserMiddleware(RequestDelegate next)
    {
        public async Task Invoke(HttpContext context)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var userId = UserAccessRules.GetCurrentUserId(context.User);

                context.Items[UserAccessRules.CurrentUserIdKey] = userId;
            }

            await next(context);

        }
    }
}