using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Core.Rules.Access
{
    public static class ProjectAccessRules
    {
        public static void EnsureCanCreate(IReadOnlyDictionary<AppModule, PermissionLevel> permissions, bool isPersonal)
        {
            var requiredLevel = isPersonal ? PermissionLevel.View : PermissionLevel.Contributor;

            if (!permissions.TryGetValue(AppModule.Projects, out var level) || level < requiredLevel)
                throw new TaskApiException(ErrorCodes.Forbidden, "You do not have permission to create this project.", 403);
        }

        // Kişisel proje yalnız sahibine görünür (admin dahil).
        public static Project RequireVisible(Project? project, int userId, bool isAdmin, bool isMember)
        {
            if (project is null || (!(isAdmin && !project.IsPersonal) && !isMember && project.ManagerId != userId))
                throw new TaskApiException(ErrorCodes.ProjectNotFound, "Project not found.", 404);

            return project;
        }

        public static bool CanManage(Project project, int userId, bool isAdmin)
        {
            return isAdmin || project.ManagerId == userId;
        }

        public static void EnsureCanManage(Project project, int userId, bool isAdmin)
        {
            if (!CanManage(project, userId, isAdmin))
                throw new TaskApiException(ErrorCodes.Forbidden, "Only the project manager can change this project.", 403);
        }

        public static void EnsureCanAddMembers(Project project, int userId, bool isAdmin)
        {
            if (!CanManage(project, userId, isAdmin))
                throw new TaskApiException(ErrorCodes.Forbidden, "Only the project manager can add members.", 403);
        }

        public static bool HasPermission(bool canManage, IReadOnlySet<ProjectPermission>? permissions, ProjectPermission permission)
        {
            return canManage || (permissions?.Contains(permission) ?? false);
        }

        public static void EnsurePermission(bool canManage, IReadOnlySet<ProjectPermission>? permissions, ProjectPermission permission)
        {
            if (!HasPermission(canManage, permissions, permission))
                throw new TaskApiException(ErrorCodes.Forbidden, "You do not have this project permission.", 403);
        }

        public static List<ProjectPermission> ResolvePermissions(bool canManage, IReadOnlySet<ProjectPermission>? permissions)
        {
            return Enum.GetValues<ProjectPermission>()
                .Where(permission => HasPermission(canManage, permissions, permission))
                .ToList();
        }
    }
}