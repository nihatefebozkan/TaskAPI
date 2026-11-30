using TaskAPI.Core.Exceptions;

namespace TaskAPI.Core.Rules.Business
{
    public static class AvatarRules
    {
        public const long MaxBytes = 2 * 1024 * 1024;

        public static void EnsureSize(long length)
        {
            if (length <= 0)
                throw new TaskApiException(ErrorCodes.InvalidAvatar, "Avatar file is empty.", 400);

            if (length > MaxBytes)
                throw new TaskApiException(ErrorCodes.AvatarTooLarge, "Avatar must be at most 2 MB.", 413);
        }

        // Tür dosya adından değil içeriğin ilk baytlarından belirlenir (jpg, png, webp).
        public static (string ContentType, string Extension) DetectImage(byte[] content)
        {
            if (content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
                return ("image/jpeg", "jpg");

            if (content.Length >= 8 && content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47 &&
                content[4] == 0x0D && content[5] == 0x0A && content[6] == 0x1A && content[7] == 0x0A)
                return ("image/png", "png");

            if (content.Length >= 12 && content[0] == 0x52 && content[1] == 0x49 && content[2] == 0x46 && content[3] == 0x46 &&
                content[8] == 0x57 && content[9] == 0x45 && content[10] == 0x42 && content[11] == 0x50)
                return ("image/webp", "webp");

            throw new TaskApiException(ErrorCodes.InvalidAvatar, "Avatar must be a JPG, PNG or WEBP image.", 400);
        }

        public static string ContentTypeOf(string fileName)
        {
            return Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg",
            };
        }
    }
}
