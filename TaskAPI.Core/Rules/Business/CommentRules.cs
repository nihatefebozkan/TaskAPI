using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Rules.Business
{
    public static class CommentRules
    {
        public const int MaxBodyLength = 2000;

        public static string NormalizeBody(string? body)
        {
            var trimmed = body?.Trim() ?? string.Empty;

            if (trimmed.Length == 0 || trimmed.Length > MaxBodyLength)
                throw new TaskApiException(ErrorCodes.InvalidComment, $"Comment must be 1-{MaxBodyLength} characters.", 400);

            return trimmed;
        }

        public static TaskComment RequireComment(TaskComment? comment)
        {
            return comment ?? throw new TaskApiException(ErrorCodes.CommentNotFound, "Comment not found.", 404);
        }

        // Yorumu yalnız yazan düzenler.
        public static bool CanEdit(TaskComment comment, int userId)
        {
            return comment.UserId == userId;
        }

        // Yazan kendi yorumunu, yönetici herkesinkini siler.
        public static bool CanDelete(TaskComment comment, int userId, bool canManage)
        {
            return canManage || comment.UserId == userId;
        }

        public static void EnsureCanEdit(TaskComment comment, int userId)
        {
            if (!CanEdit(comment, userId))
                throw new TaskApiException(ErrorCodes.Forbidden, "You can only edit your own comments.", 403);
        }

        public static void EnsureCanDelete(TaskComment comment, int userId, bool canManage)
        {
            if (!CanDelete(comment, userId, canManage))
                throw new TaskApiException(ErrorCodes.Forbidden, "You cannot delete this comment.", 403);
        }
    }
}
