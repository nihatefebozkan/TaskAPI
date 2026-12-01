using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Rules.Business
{
    public static class AccountRules
    {
        public const int MaxUsernameLength = 256;
        public const string CultureClaim = "culture";
        public const string DefaultCulture = "tr";
        private static readonly string[] SupportedCultures = ["tr", "en"];

        public static string NormalizeCulture(string? culture)
        {
            var normalized = culture?.Trim().ToLowerInvariant();

            if (normalized is null || !SupportedCultures.Contains(normalized))
                throw new TaskApiException(ErrorCodes.InvalidCulture, "Culture must be 'tr' or 'en'.", 400);

            return normalized;
        }

        // GitHub kullanıcı adı: harf, rakam ve tek tire; en fazla 39 karakter. Başta "@" ya da profil adresi yazılırsa ayıklanır.
        private static readonly System.Text.RegularExpressions.Regex GitHubLogin =
            new("^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        public static string? NormalizeGitHubLogin(string? login)
        {
            var value = login?.Trim() ?? string.Empty;
            foreach (var prefix in new[] { "https://github.com/", "http://github.com/", "github.com/", "@" })
            {
                if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    value = value[prefix.Length..];
            }

            value = value.Trim('/');
            if (value.Length == 0)
                return null;

            if (!GitHubLogin.IsMatch(value))
                throw new TaskApiException(ErrorCodes.InvalidGitHubLogin, "Enter a valid GitHub username.", 400);

            return value;
        }

        public static void EnsureGitHubLoginFree(bool taken)
        {
            if (taken)
                throw new TaskApiException(ErrorCodes.GitHubLoginInUse, "This GitHub username belongs to another user.", 409);
        }

        public const string DefaultTheme = "system";
        private static readonly string[] SupportedThemes = ["system", "light", "dark"];

        public static string NormalizeTheme(string? theme)
        {
            var normalized = theme?.Trim().ToLowerInvariant();

            if (normalized is null || !SupportedThemes.Contains(normalized))
                throw new TaskApiException(ErrorCodes.InvalidTheme, "Theme must be 'system', 'light' or 'dark'.", 400);

            return normalized;
        }

        // Geçersiz ya da eksik değerde hata vermez, varsayılan kültüre düşer (middleware için).
        public static string ResolveCulture(string? culture)
        {
            var normalized = culture?.Trim().ToLowerInvariant();

            return normalized is not null && SupportedCultures.Contains(normalized) ? normalized : DefaultCulture;
        }

        public static void EnsureCredentials(LoginRequestDto dto)
        {
            if (dto is null || string.IsNullOrEmpty(dto.Username) || string.IsNullOrEmpty(dto.Password))
                throw new TaskApiException(ErrorCodes.BadRequest, "Username and password are required.", 400);

            if (dto.Username.Length > MaxUsernameLength)
                throw new TaskApiException(ErrorCodes.BadRequest, $"Username cannot exceed {MaxUsernameLength} characters.", 400);
        }

        public static void EnsureRegistration(LoginRequestDto dto)
        {
            EnsureCredentials(dto);
            EnsureNewPassword(dto.Password);
        }

        public static void EnsurePasswordChange(ChangePasswordRequestDto dto)
        {
            if (dto is null || string.IsNullOrEmpty(dto.CurrentPassword) || string.IsNullOrEmpty(dto.NewPassword))
                throw new TaskApiException(ErrorCodes.BadRequest, "Current and new passwords are required.", 400);

            EnsureNewPassword(dto.NewPassword);
        }

        public static void EnsureNewPassword(string password)
        {
            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                throw new TaskApiException(ErrorCodes.PasswordRequirementsNotMet, "Password must contain at least one letter and one digit.", 400);
        }

        public static bool IsUsernameAvailable(User? existingUser)
        {
            return existingUser is null;
        }

        public static bool IsReservedUsername(string username, string? reservedUsername)
        {
            return !string.IsNullOrEmpty(reservedUsername) &&
                   string.Equals(username, reservedUsername, StringComparison.OrdinalIgnoreCase);
        }

        public static void EnsurePasswordHash(string? passwordHash)
        {
            if (string.IsNullOrWhiteSpace(passwordHash))
                throw new TaskApiException(ErrorCodes.InternalServerError, "Internal Server Error");
        }
    }
}