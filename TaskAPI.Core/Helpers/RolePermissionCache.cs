using Microsoft.AspNetCore.Http;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Helpers
{
    public static class RolePermissionCache
    {
        public static async Task<List<RolePermission>> GetOrLoad(HttpContext? context, Func<Task<List<RolePermission>>> load)
        {
            if (context?.Items[UserAccessRules.RolePermissionsKey] is List<RolePermission> cachedPermissions)
                return cachedPermissions;

            var rolePermissions = await load();

            if (context is not null)
                context.Items[UserAccessRules.RolePermissionsKey] = rolePermissions;

            return rolePermissions;
        }
    }
}