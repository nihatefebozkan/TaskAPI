using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Rules.Business
{
    public static class SubTaskRules
    {
        public const int MaxTitleLength = 200;
        public const int MaxPerTask = 50;

        public static string NormalizeTitle(string? title)
        {
            var trimmed = title?.Trim() ?? string.Empty;

            if (trimmed.Length == 0 || trimmed.Length > MaxTitleLength)
                throw new TaskApiException(ErrorCodes.InvalidSubTask, $"Subtask title must be 1-{MaxTitleLength} characters.", 400);

            return trimmed;
        }

        public static void EnsureCanAdd(int count)
        {
            if (count >= MaxPerTask)
                throw new TaskApiException(ErrorCodes.InvalidSubTask, $"A task can have at most {MaxPerTask} subtasks.", 400);
        }

        public static SubTask RequireSubTask(SubTask? subTask)
        {
            return subTask ?? throw new TaskApiException(ErrorCodes.SubTaskNotFound, "Subtask not found.", 404);
        }
    }
}
