using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Core.Rules.Access
{
    public static class TaskAccessRules
    {
        public static bool CanEdit(TaskAPI.Domain.Entities.Task task, int userId, bool canManageProject)
        {
            return canManageProject || task.AssigneeId == userId;
        }

        public static void EnsureCanEdit(TaskAPI.Domain.Entities.Task task, int userId, bool canManageProject)
        {
            if (!CanEdit(task, userId, canManageProject))
                throw new TaskApiException(ErrorCodes.Forbidden, "You can only change tasks assigned to you.", 403);
        }
        public static bool CanTake(TaskAPI.Domain.Entities.Task task, int userId, IReadOnlyCollection<int> candidateIds)
        {
            return task.DeletedAt == null &&
                   !task.AssigneeId.HasValue &&
                   task.State == TaskState.Todo &&
                   candidateIds.Contains(userId);
        }

        public static void EnsureCandidate(bool isCandidate)
        {
            if (!isCandidate)
                throw new TaskApiException(ErrorCodes.Forbidden, "Only candidates can take this task.", 403);
        }

        public static bool CanRelease(TaskAPI.Domain.Entities.Task task, int userId, bool canManageProject, IReadOnlySet<ProjectPermission>? permissions)
        {
            if (task.DeletedAt != null || !task.AssigneeId.HasValue || task.State == TaskState.Completed)
                return false;

            return canManageProject ||
                   (task.AssigneeId == userId && ProjectAccessRules.HasPermission(false, permissions, ProjectPermission.ReleaseTask));
        }

        public static void EnsureCanRelease(TaskAPI.Domain.Entities.Task task, int userId, bool canManageProject, IReadOnlySet<ProjectPermission>? permissions)
        {
            if (!CanRelease(task, userId, canManageProject, permissions))
                throw new TaskApiException(ErrorCodes.Forbidden, "You cannot release this task.", 403);
        }

        public static TaskAPI.Domain.Entities.Task RequireTask(TaskAPI.Domain.Entities.Task? task)
        {
            return task ?? throw new TaskApiException(ErrorCodes.TaskNotFound, "Task not found.", 404);
        }
    }
}