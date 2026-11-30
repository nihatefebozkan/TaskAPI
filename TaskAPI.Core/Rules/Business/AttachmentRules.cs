using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Rules.Business
{
    public static class AttachmentRules
    {
        public const long MaxFileBytes = 25L * 1024 * 1024;
        public const int MaxPerTask = 50;
        public const int MaxFileNameLength = 200;
        public const int MaxContentTypeLength = 100;

        public static void EnsureSize(long size)
        {
            if (size <= 0)
                throw new TaskApiException(ErrorCodes.InvalidAttachment, "The file is empty.", 400);

            if (size > MaxFileBytes)
                throw new TaskApiException(ErrorCodes.AttachmentTooLarge, "A file can be at most 25 MB.", 413);
        }

        public static void EnsureCanAdd(int count)
        {
            if (count >= MaxPerTask)
                throw new TaskApiException(ErrorCodes.InvalidAttachment, $"A task can have at most {MaxPerTask} attachments.", 400);
        }

        // Her uzantı kabul edilir; yalnız klasör kısmı atılır ve ad kısaltılır.
        public static string NormalizeFileName(string? fileName)
        {
            var name = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/').Split('/').Last()).Trim();

            if (name.Length == 0)
                throw new TaskApiException(ErrorCodes.InvalidAttachment, "The file name is empty.", 400);

            if (name.Length <= MaxFileNameLength)
                return name;

            var extension = Path.GetExtension(name);
            if (extension.Length > 20)
                extension = string.Empty;

            return name[..(MaxFileNameLength - extension.Length)] + extension;
        }

        public static string NormalizeContentType(string? contentType)
        {
            var value = contentType?.Trim() ?? string.Empty;
            return value.Length == 0 || value.Length > MaxContentTypeLength ? "application/octet-stream" : value;
        }

        public static TaskAttachment RequireAttachment(TaskAttachment? attachment)
        {
            return attachment ?? throw new TaskApiException(ErrorCodes.AttachmentNotFound, "Attachment not found.", 404);
        }

        // Yükleyen kendi ekini, yönetici herkesinkini siler.
        public static bool CanDelete(TaskAttachment attachment, int userId, bool canManage)
        {
            return canManage || attachment.UserId == userId;
        }

        public static void EnsureCanDelete(TaskAttachment attachment, int userId, bool canManage)
        {
            if (!CanDelete(attachment, userId, canManage))
                throw new TaskApiException(ErrorCodes.Forbidden, "You cannot delete this attachment.", 403);
        }
    }
}
