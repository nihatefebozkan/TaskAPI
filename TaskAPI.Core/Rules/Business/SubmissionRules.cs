using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Core.Rules.Business
{
    public static class SubmissionRules
    {
        public const int MaxNoteLength = 2000;
        public const int MaxReviewNoteLength = 1000;

        // Kaynağı olan projede panoda elle taşıma kuralları.
        public static void EnsureManualMove(bool toReview, bool toCompleted, bool canManage)
        {
            if (toReview)
                throw new TaskApiException(ErrorCodes.ReviewViaSubmit, "Submit your changes to send the task for review.", 409);

            if (toCompleted && !canManage)
                throw new TaskApiException(ErrorCodes.ReviewRequired, "Only the project manager can complete tasks in a project with sources.", 409);
        }

        public static void EnsureCanSubmit(Domain.Entities.Task task, int userId)
        {
            if (task.AssigneeId != userId)
                throw new TaskApiException(ErrorCodes.SubmissionNotAllowed, "Only the assignee can submit this task.", 403);

            if (task.State == TaskState.Completed)
                throw new TaskApiException(ErrorCodes.SubmissionNotAllowed, "This task is already completed.", 409);
        }

        public static void EnsureNoPending(bool hasPending)
        {
            if (hasPending)
                throw new TaskApiException(ErrorCodes.SubmissionPending, "This task already has a submission waiting for review.", 409);
        }

        public static string NormalizeNote(string? note)
        {
            var trimmed = note?.Trim() ?? string.Empty;
            if (trimmed.Length == 0 || trimmed.Length > MaxNoteLength)
                throw new TaskApiException(ErrorCodes.BadRequest, $"Describe your changes (1-{MaxNoteLength} characters).", 400);

            return trimmed;
        }

        public static string? NormalizeReviewNote(string? note, bool required)
        {
            var trimmed = note?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                if (required)
                    throw new TaskApiException(ErrorCodes.ReviewNoteRequired, "Write why the submission is rejected.", 400);
                return null;
            }

            if (trimmed.Length > MaxReviewNoteLength)
                throw new TaskApiException(ErrorCodes.BadRequest, $"Review note can be at most {MaxReviewNoteLength} characters.", 400);

            return trimmed;
        }

        public static void EnsureHasChanges(int changedFiles)
        {
            if (changedFiles == 0)
                throw new TaskApiException(ErrorCodes.NoChanges, "There are no changes compared to your synchronized version.", 400);
        }

        public static TaskSubmission RequireSubmission(TaskSubmission? submission)
        {
            return submission ?? throw new TaskApiException(ErrorCodes.SubmissionNotFound, "Submission not found.", 404);
        }

        public static void EnsurePending(TaskSubmission submission)
        {
            if (submission.Status != SubmissionStatus.Pending)
                throw new TaskApiException(ErrorCodes.SubmissionClosed, "This submission was already reviewed.", 409);
        }

        // Yüklenmeyen dosya, üyenin sürümünde aynı içerikle bulunmalı; yoksa istemci eski bilgiyle çalışıyordur.
        public static void EnsureKnownBlob(bool known)
        {
            if (!known)
                throw new TaskApiException(ErrorCodes.SourceStale, "Your file list is out of date; try submitting again.", 409);
        }
    }
}
