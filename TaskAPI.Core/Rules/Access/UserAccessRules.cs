using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Core.Rules.Access
{
    public static class UserAccessRules
    {
        public const string CurrentUserIdKey = "TaskAPI.UserId";
        public const string RolePermissionsKey = "TaskAPI.RolePermissions";

        public static int GetCurrentUserId(ClaimsPrincipal? principal)
        {
            var subject = principal?.FindFirst("sub")?.Value ?? throw new TaskApiException(ErrorCodes.Unauthorized, "User is not authenticated.", 401);

            if (principal?.Identity?.IsAuthenticated != true || !int.TryParse(subject, out var userId) || userId <= 0)
                throw new TaskApiException(ErrorCodes.Unauthorized, "Invalid user identity.", 401);

            return userId;
        }

        public static int GetPreparedUserId(HttpContext? context)
        {
            if (context?.Items[CurrentUserIdKey] is not int userId || userId <= 0)
                throw new TaskApiException(ErrorCodes.Unauthorized, "User is not authenticated.", 401);

            return userId;
        }

        public static User RequireExistingUser(User? user)
        {
            return user ?? throw new TaskApiException(ErrorCodes.Unauthorized, "User no longer exists.", 401);
        }

        public static void EnsureUserSaved(bool saved)
        {
            if (!saved)
                throw new TaskApiException(ErrorCodes.Unauthorized, "User no longer exists.", 401);
        }

        public static void EnsurePermission(IReadOnlyDictionary<AppModule, PermissionLevel> permissions, AppModule module, PermissionLevel requiredLevel)
        {
            if (!permissions.TryGetValue(module, out var level) || level < requiredLevel)
                throw new TaskApiException(ErrorCodes.Forbidden, "You do not have permission for this operation.", 403);
        }
        public static void EnsureAdmin(bool isAdmin)
        {
            if (!isAdmin)
                throw new TaskApiException(ErrorCodes.Forbidden, "Only admins can perform this operation.", 403);
        }

        public static void EnsureMainAdmin(bool isMainAdmin)
        {
            if (!isMainAdmin)
                throw new TaskApiException(ErrorCodes.Forbidden, "Only the main admin can perform this operation.", 403);
        }

        public static void EnsureCanManageMainAdmin(bool targetIsMainAdmin, bool isSelf)
        {
            if (targetIsMainAdmin && !isSelf)
                throw new TaskApiException(ErrorCodes.Forbidden, "Only the main admin can change the main admin's roles.", 403);
        }
    }
}