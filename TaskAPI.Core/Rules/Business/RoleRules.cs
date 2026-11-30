using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Core.Rules.Business
{
    public static class RoleRules
    {
        public const int AdminRoleId = 1;
        public const int DefaultRoleId = 2;
        public const string AdminRoleName = "Admin";
        public const string DefaultRoleName = "Kullanıcı";
        public const int MaxRoleNameLength = 100;
        public static readonly DateTime SystemRolesCreatedAt = new(2026, 11, 6, 0, 0, 0, DateTimeKind.Utc);

        public static void EnsureAdminSeedConfiguration(string? username, string? password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                throw new InvalidOperationException("Admin:Username and Admin:Password configuration is missing.");
        }

        public static void EnsureExistingAdmin(bool hasAdminRole, string username)
        {
            if (!hasAdminRole)
                throw new InvalidOperationException($"User '{username}' exists but is not an admin. The main admin account cannot be created.");
        }

        public static Dictionary<AppModule, PermissionLevel> ResolveEffectivePermissions(IEnumerable<RolePermission> rolePermissions)
        {
            var effectivePermissions = CreateEmptyPermissions();

            foreach (var permission in rolePermissions)
            {
                if (permission.Level > effectivePermissions[permission.Module])
                    effectivePermissions[permission.Module] = permission.Level;
            }

            return effectivePermissions;
        }

        public static Role RequireRole(Role? role)
        {
            return role ?? throw new TaskApiException(ErrorCodes.RoleNotFound, "Role not found.", 404);
        }

        public static string NormalizeName(string? name)
        {
            var trimmedName = name?.Trim();

            if (string.IsNullOrEmpty(trimmedName))
                throw new TaskApiException(ErrorCodes.InvalidRoleFormat, "Role name cannot be empty.", 400);

            if (trimmedName.Length > MaxRoleNameLength)
                throw new TaskApiException(ErrorCodes.InvalidRoleFormat, $"Role name cannot exceed {MaxRoleNameLength} characters.", 400);

            return trimmedName;
        }

        public static Dictionary<AppModule, PermissionLevel> NormalizePermissions(IEnumerable<RolePermissionDto>? permissions)
        {
            var normalizedPermissions = CreateEmptyPermissions();
            var listedModules = new HashSet<AppModule>();

            foreach (var permission in permissions ?? [])
            {
                if (!Enum.IsDefined(permission.Module))
                    throw new TaskApiException(ErrorCodes.InvalidRoleFormat, "Invalid module.", 400);

                if (!Enum.IsDefined(permission.Level))
                    throw new TaskApiException(ErrorCodes.InvalidRoleFormat, "Invalid permission level.", 400);

                if (!listedModules.Add(permission.Module))
                    throw new TaskApiException(ErrorCodes.InvalidRoleFormat, "Each module can only be listed once.", 400);

                if (permission.Module == AppModule.Users && permission.Level > PermissionLevel.View)
                    throw new TaskApiException(ErrorCodes.InvalidRoleFormat, "Users module can only have View or None.", 400);

                normalizedPermissions[permission.Module] = permission.Level;
            }

            return normalizedPermissions;
        }

        public static bool IsAdmin(IEnumerable<RolePermission> rolePermissions)
        {
            return rolePermissions.Any(permission => permission.RoleId == AdminRoleId);
        }

        public static bool IsMainAdmin(string username, string? mainAdminUsername)
        {
            return !string.IsNullOrWhiteSpace(mainAdminUsername) && string.Equals(username, mainAdminUsername, StringComparison.Ordinal);
        }

        public static void EnsureEditable(Role role)
        {
            if (role.Id == AdminRoleId)
                throw new TaskApiException(ErrorCodes.RoleLocked, "Admin role cannot be modified.", 409);
        }

        public static void EnsureDeletable(Role role)
        {
            if (role.IsSystem)
                throw new TaskApiException(ErrorCodes.RoleLocked, "System roles cannot be deleted.", 409);
        }

        public static void EnsureNotInUse(int userCount)
        {
            if (userCount > 0)
                throw new TaskApiException(ErrorCodes.RoleInUse, "Role is assigned to users and cannot be deleted.", 409);
        }

        public static void EnsureRoleDeleted(bool deleted)
        {
            if (!deleted)
                throw new TaskApiException(ErrorCodes.Conflict, "Role changed. Please try again.", 409);
        }

        public static List<int> NormalizeRoleIds(IEnumerable<int>? roleIds)
        {
            var ids = (roleIds ?? []).ToList();

            if (ids.Any(id => id <= 0))
                throw new TaskApiException(ErrorCodes.InvalidRoleAssignment, "Invalid role id.", 400);

            if (ids.Contains(AdminRoleId))
                throw new TaskApiException(ErrorCodes.InvalidRoleAssignment, "Admin role cannot be assigned here.", 400);

            if (ids.Distinct().Count() != ids.Count)
                throw new TaskApiException(ErrorCodes.InvalidRoleAssignment, "Each role can only be listed once.", 400);

            return ids;
        }

        public static void EnsureRolesExist(int requestedCount, int foundCount)
        {
            if (requestedCount != foundCount)
                throw new TaskApiException(ErrorCodes.InvalidRoleAssignment, "One or more roles do not exist.", 400);
        }

        public static void EnsureMainAdminNotRevoked(bool targetIsMainAdmin, bool isAdmin)
        {
            if (targetIsMainAdmin && !isAdmin)
                throw new TaskApiException(ErrorCodes.MainAdminLocked, "Main admin's admin role cannot be revoked.", 409);
        }

        private static Dictionary<AppModule, PermissionLevel> CreateEmptyPermissions()
        {
            return Enum.GetValues<AppModule>().ToDictionary(module => module, module => PermissionLevel.None);
        }
    }
}