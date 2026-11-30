using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Core.Rules.Business
{
    public static class ProjectRules
    {
        public const int MaxNameLength = 200;
        public const int MaxDescriptionLength = 2000;

        public static string NormalizeName(string? name)
        {
            var trimmedName = name?.Trim();

            if (string.IsNullOrEmpty(trimmedName))
                throw new TaskApiException(ErrorCodes.InvalidProjectFormat, "Project name cannot be empty.", 400);

            if (trimmedName.Length > MaxNameLength)
                throw new TaskApiException(ErrorCodes.InvalidProjectFormat, $"Project name cannot exceed {MaxNameLength} characters.", 400);

            return trimmedName;
        }

        public static string NormalizeDescription(string? description)
        {
            var trimmedDescription = description?.Trim() ?? string.Empty;

            if (trimmedDescription.Length > MaxDescriptionLength)
                throw new TaskApiException(ErrorCodes.InvalidProjectFormat, $"Project description cannot exceed {MaxDescriptionLength} characters.", 400);

            return trimmedDescription;
        }

        public static void EnsureDates(DateTime startDate, DateTime endDate, DateTime createdAt)
        {
            if (startDate == default || endDate == default)
                throw new TaskApiException(ErrorCodes.InvalidProjectFormat, "Start date and end date are required.", 400);

            if (UtcDate.TruncateToMinute(startDate) < UtcDate.TruncateToMinute(createdAt))
                throw new TaskApiException(ErrorCodes.InvalidProjectFormat, "Start date cannot be before the project was created.", 400);

            if (endDate < startDate)
                throw new TaskApiException(ErrorCodes.InvalidProjectFormat, "End date cannot be before start date.", 400);
        }

        public static bool IsClosed(Project project, DateTime now)
        {
            return !project.IsPersonal && (project.ClosedAt != null || project.EndDate < now);
        }
        public static void EnsureOpen(Project project, DateTime now)
        {
            if (IsClosed(project, now))
                throw new TaskApiException(ErrorCodes.ProjectClosed, "This project is closed. Reopen it or extend the end date to make changes.", 409);
        }

        // Elle kapatma: kişisel proje kapatılmaz; zaten kapalıysa tekrar kapatılmaz.
        public static void EnsureCanClose(Project project, DateTime now)
        {
            if (project.IsPersonal)
                throw new TaskApiException(ErrorCodes.PersonalProjectCannotClose, "A personal project cannot be closed.", 400);

            EnsureOpen(project, now);
        }

        // Yeniden açma yalnız elle kapatılmış projede yapılır; tarihi geçmişse ayrıca bitiş tarihi uzatılmalı.
        public static void EnsureCanReopen(Project project)
        {
            if (project.ClosedAt == null)
                throw new TaskApiException(ErrorCodes.ProjectNotClosed, "This project was not closed manually.", 409);
        }

        // Yöneticinin üye çıkarması: yönetici kendini çıkaramaz.
        public static void EnsureCanRemove(Project project, int userId, bool isMember)
        {
            if (project.ManagerId == userId)
                throw new TaskApiException(ErrorCodes.ProjectManagerCannotLeave, "The project manager cannot be removed. Transfer the management first.", 409);

            if (!isMember)
                throw new TaskApiException(ErrorCodes.InvalidProjectMember, "User is not a member of this project.", 400);
        }

        public static void EnsureProjectSaved(bool saved)
        {
            if (!saved)
                throw new TaskApiException(ErrorCodes.ProjectNotFound, "Project not found.", 404);
        }

        // Yöneticinin projede olduğu tarih: devir tarihi, yoksa proje oluşturma tarihi.
        public static DateTime ManagerSince(Project project)
        {
            return project.ManagerSince ?? project.CreatedAt;
        }

        // Kapalı projede yalnız bitiş tarihi uzatılabilir; yeni bitiş şimdiden sonra olmalı (proje yeniden açılır).
        public static void EnsureClosedProjectUpdate(Project project, string name, string description, DateTime startDate, DateTime endDate, DateTime now)
        {
            if (!IsClosed(project, now))
                return;

            if (project.ClosedAt != null)
                throw new TaskApiException(ErrorCodes.ProjectClosed, "This project was closed by its manager. Reopen it first.", 409);

            if (name != project.Name || description != project.Description || startDate != project.StartDate || endDate <= now)
                throw new TaskApiException(ErrorCodes.ProjectClosed, "A closed project can only be reopened by extending its end date.", 409);
        }

        public const int MinUserSearchLength = 2;
        public const int MaxUserSearchResults = 10;

        public static string NormalizeUserSearch(string? search)
        {
            var trimmed = search?.Trim() ?? string.Empty;

            if (trimmed.Length < MinUserSearchLength)
                throw new TaskApiException(ErrorCodes.BadRequest, $"Search must be at least {MinUserSearchLength} characters.", 400);

            return trimmed;
        }

        public static void EnsureSaved(ProjectSaveResult result)
        {
            if (result == ProjectSaveResult.NameInUse)
                throw new TaskApiException(ErrorCodes.ProjectNameExists, "You already have an open project with this name.", 409);

            if (result == ProjectSaveResult.TasksExceedEnd)
                throw new TaskApiException(ErrorCodes.TasksExceedProjectEnd, "Some tasks end after the new project end date.", 409);

            if (result == ProjectSaveResult.TasksBeforeStart)
                throw new TaskApiException(ErrorCodes.TasksBeforeProjectStart, "Some tasks start before the new project start date.", 409);
        }

        public static void EnsureNoPersonalProject(bool hasPersonalProject)
        {
            if (hasPersonalProject)
                throw new TaskApiException(ErrorCodes.PersonalProjectExists, "You already have a personal project.", 409);
        }

        public static void EnsureNameAvailable(bool saved)
        {
            if (!saved)
                throw new TaskApiException(ErrorCodes.ProjectNameExists, "You already have an open project with this name.", 409);
        }

        public static void EnsureAcceptsMembers(Project project)
        {
            if (project.IsPersonal)
                throw new TaskApiException(ErrorCodes.InvalidProjectMember, "A personal project cannot have members or a new manager.", 400);
        }

        public static void EnsureCanBeAdded(Project project, int userId, bool isMember)
        {
            if (project.ManagerId == userId || isMember)
                throw new TaskApiException(ErrorCodes.ProjectMemberExists, "User is already in this project.", 409);
        }

        public static void EnsureCanLeave(Project project, int userId, bool isMember)
        {
            if (project.ManagerId == userId)
                throw new TaskApiException(ErrorCodes.ProjectManagerCannotLeave, "The project manager cannot leave the project. Transfer the management first.", 409);

            if (!isMember)
                throw new TaskApiException(ErrorCodes.InvalidProjectMember, "You are not a member of this project.", 400);
        }

        public static void EnsureCanReceiveManagement(bool isMember)
        {
            if (!isMember)
                throw new TaskApiException(ErrorCodes.InvalidProjectMember, "The new manager must be a member of the project.", 400);
        }

        public static void EnsureMembersUnchanged(bool changed)
        {
            if (!changed)
                throw new TaskApiException(ErrorCodes.Conflict, "Project members changed. Please try again.", 409);
        }

        public static List<ProjectPermission> NormalizePermissions(IEnumerable<ProjectPermission>? permissions)
        {
            var normalized = (permissions ?? []).ToList();

            if (normalized.Any(permission => !Enum.IsDefined(permission)))
                throw new TaskApiException(ErrorCodes.InvalidProjectPermission, "Invalid project permission.", 400);

            if (normalized.Distinct().Count() != normalized.Count)
                throw new TaskApiException(ErrorCodes.InvalidProjectPermission, "Each permission can only be listed once.", 400);

            return normalized;
        }

        public static void EnsureMember(bool isMember)
        {
            if (!isMember)
                throw new TaskApiException(ErrorCodes.InvalidProjectMember, "User is not a member of this project.", 400);
        }
    }
}