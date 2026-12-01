using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Core.Rules.Business
{
    public static class TaskRules
    {
        public const string NumberPrefix = "T-";
        private static readonly System.Text.RegularExpressions.Regex SearchNumber =
            new(@"^(?:[Tt]-?|#)?(\d{1,7})$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        // Commit mesajındaki görev numaraları: "T-3", "t-12". Önünde harf/rakam olan (ör. "AT-3", "UTF-8") sayılmaz.
        private static readonly System.Text.RegularExpressions.Regex MessageNumber =
            new(@"(?<![A-Za-z0-9_])[Tt]-(\d{1,7})(?![0-9])", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        // Aramada "T-3", "t3", "#3" ya da "3" yazılırsa görev numarası olarak da aranır.
        public static int? ParseTaskNumber(string? text)
        {
            var match = SearchNumber.Match(text?.Trim() ?? string.Empty);
            return match.Success && int.TryParse(match.Groups[1].Value, out var number) && number > 0 ? number : null;
        }

        public static List<int> FindTaskNumbers(string? message)
        {
            return MessageNumber.Matches(message ?? string.Empty)
                .Select(match => int.TryParse(match.Groups[1].Value, out var number) ? number : 0)
                .Where(number => number > 0)
                .Distinct()
                .Take(20)
                .ToList();
        }

        public static void EnsureTitle(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Title cannot be empty.", 400);

            if (title.Length > 200)
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Title cannot exceed 200 characters.", 400);
        }

        public static void EnsureDescription(string? description)
        {
            // Açıklama isteğe bağlıdır; yalnız uzunluğu sınırlıdır.
            if (description is not null && description.Length > 2000)
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Description cannot exceed 2000 characters.", 400);
        }
        // Yönetici olmayan üye görevi yalnız kendine açabilir; başkasını seçerse sessizce değiştirilmez, reddedilir.
        public static void EnsureMemberAssignee(bool canManage, int? assigneeId, int userId)
        {
            if (!canManage && assigneeId.HasValue && assigneeId.Value != userId)
                throw new TaskApiException(ErrorCodes.Forbidden, "Members can only create tasks assigned to themselves.", 403);
        }

        public static void EnsureDates(DateTime startDate, DateTime dueDate)
        {
            if (startDate == default || dueDate == default)
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Start date and due date are required.", 400);

            if (dueDate < startDate)
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Due date cannot be before start date.", 400);
        }
        public static void EnsureProjectId(int projectId)
        {
            if (projectId <= 0)
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Project is required.", 400);
        }

        public static void EnsureStartNotBeforeCreation(DateTime startDate, DateTime createdAt)
        {
            if (UtcDate.TruncateToMinute(startDate) < UtcDate.TruncateToMinute(createdAt))
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Start date cannot be before the task was created.", 400);
        }

        public static void EnsureWithinProject(DateTime startDate, DateTime dueDate, Project project)
        {
            if (UtcDate.AsUtc(startDate) < UtcDate.AsUtc(project.StartDate))
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Task start date cannot be before the project start date.", 400);

            if (UtcDate.AsUtc(dueDate) > UtcDate.AsUtc(project.EndDate))
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Task due date cannot be after the project end date.", 400);
        }

        public static void EnsureAssigneeInProject(bool isInProject)
        {
            if (!isInProject)
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Assignee must be a member of the project.", 400);
        }

        public static void EnsureState(TaskState state)
        {
            if (!Enum.IsDefined(state))
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Invalid task state.", 400);
        }

        public static void EnsurePriority(TaskPriority priority)
        {
            if (!Enum.IsDefined(priority))
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Invalid task priority.", 400);
        }
        public static void EnsureFilterDateRange(DateTime? from, DateTime? to)
        {
            if (from.HasValue && to.HasValue && from.Value > to.Value)
                throw new TaskApiException(ErrorCodes.InvalidTaskFormat, "Filter 'from' date cannot be after 'to' date.", 400);
        }
        public static DateTime? ResolveCompletedAt(TaskState currentState, TaskState newState, DateTime? currentCompletedAt, DateTime now)
        {
            if (newState != TaskState.Completed)
                return null;

            return currentState == TaskState.Completed ? currentCompletedAt : now;
        }
        public static void EnsureCompletedTaskUnchanged(TaskAPI.Domain.Entities.Task task, TaskDto dto)
        {
            if (task.State != TaskState.Completed)
                return;

            if (dto.Title != task.Title ||
                (dto.Description?.Trim() ?? string.Empty) != task.Description ||
                dto.StartDate != task.StartDate ||
                dto.DueDate != task.DueDate)
                throw new TaskApiException(ErrorCodes.TaskCompletedLocked, "Completed task title, description and dates cannot be changed.", 409);
        }

        public static void FitIntoProject(TaskAPI.Domain.Entities.Task task, Project project)
        {
            var projectStart = UtcDate.AsUtc(project.StartDate);
            var projectEnd = UtcDate.AsUtc(project.EndDate);
            var startDate = UtcDate.AsUtc(task.StartDate);
            var dueDate = UtcDate.AsUtc(task.DueDate);

            if (startDate < projectStart)
                startDate = projectStart;

            if (startDate > projectEnd)
                startDate = projectEnd;

            if (dueDate < startDate)
                dueDate = startDate;

            if (dueDate > projectEnd)
                dueDate = projectEnd;

            task.StartDate = startDate;
            task.DueDate = dueDate;
        }

        public static List<int> NormalizeCandidates(IEnumerable<int>? candidateIds)
        {
            var normalized = (candidateIds ?? []).ToList();

            if (normalized.Any(candidateId => candidateId <= 0) || normalized.Distinct().Count() != normalized.Count)
                throw new TaskApiException(ErrorCodes.InvalidCandidates, "Candidates are invalid.", 400);

            return normalized;
        }

        public static void EnsureCandidatesAllowed(int? assigneeId, TaskState state)
        {
            if (assigneeId.HasValue)
                throw new TaskApiException(ErrorCodes.InvalidCandidates, "A task cannot have both an assignee and candidates.", 400);

            if (state != TaskState.Todo)
                throw new TaskApiException(ErrorCodes.InvalidCandidates, "Candidates can only be selected while the task is To Do.", 400);
        }

        public static void EnsureCandidatesInProject(bool allInProject)
        {
            if (!allInProject)
                throw new TaskApiException(ErrorCodes.InvalidCandidates, "Candidates must be members of the project.", 400);
        }

        public static void EnsureTaken(bool taken)
        {
            if (!taken)
                throw new TaskApiException(ErrorCodes.TaskAlreadyTaken, "The task has already been taken.", 409);
        }

        public static void EnsureReleasable(TaskAPI.Domain.Entities.Task task)
        {
            if (!task.AssigneeId.HasValue)
                throw new TaskApiException(ErrorCodes.Conflict, "The task is not assigned.", 409);

            if (task.State == TaskState.Completed)
                throw new TaskApiException(ErrorCodes.TaskCompletedLocked, "A completed task cannot be released.", 409);
        }

        public static void EnsureReleased(bool released)
        {
            if (!released)
                throw new TaskApiException(ErrorCodes.Conflict, "The task changed. Please refresh and try again.", 409);
        }
    }
}
