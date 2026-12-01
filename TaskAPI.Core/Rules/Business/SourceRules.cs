using System.Text.RegularExpressions;
using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Rules.Business
{
    public static class SourceRules
    {
        public const string GitHub = "github";
        // Kaynak gezgininde açılabilecek en büyük dosya ve indirilebilecek en büyük arşiv.
        public const long MaxViewBytes = 1L * 1024 * 1024;
        public const long MaxArchiveBytes = 200L * 1024 * 1024;
        // Bir senkronda ayrıntısı (satır, dosya) alınan en fazla commit; daha eskileri yalnız sayılır.
        public const int MaxImportedCommits = 50;
        public const int FirstImportCommits = 30;
        public const int MaxTokenLength = 400;

        private static readonly Regex NamePart = new("^[A-Za-z0-9._-]{1,100}$", RegexOptions.CultureInvariant);
        private static readonly Regex BranchName = new(@"^[A-Za-z0-9._/\-]{1,200}$", RegexOptions.CultureInvariant);

        // "https://github.com/sahip/depo(.git)(/...)", "git@github.com:sahip/depo.git" ya da "sahip/depo".
        public static (string Owner, string Repository) ParseRepository(string? value)
        {
            var text = (value ?? string.Empty).Trim();

            foreach (var prefix in new[] { "https://github.com/", "http://github.com/", "https://www.github.com/", "github.com/", "git@github.com:" })
            {
                if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    text = text[prefix.Length..];
                    break;
                }
            }

            var parts = text.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
                throw InvalidRepository();

            var owner = parts[0];
            var repository = parts[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? parts[1][..^4] : parts[1];

            if (!NamePart.IsMatch(owner) || !NamePart.IsMatch(repository) || repository is "." or "..")
                throw InvalidRepository();

            return (owner, repository);
        }

        private static TaskApiException InvalidRepository() =>
            new(ErrorCodes.InvalidRepository, "Enter the repository as https://github.com/owner/name.", 400);

        public static string? NormalizeBranch(string? branch)
        {
            var trimmed = branch?.Trim();
            if (string.IsNullOrEmpty(trimmed))
                return null;

            if (!BranchName.IsMatch(trimmed) || trimmed.Contains("..") || trimmed.StartsWith('/') || trimmed.EndsWith('/'))
                throw new TaskApiException(ErrorCodes.GitHubBranchNotFound, "Invalid branch name.", 400);

            return trimmed;
        }

        public static string NormalizeToken(string? token)
        {
            var trimmed = token?.Trim() ?? string.Empty;
            if (trimmed.Length < 10 || trimmed.Length > MaxTokenLength || trimmed.Any(char.IsWhiteSpace))
                throw new TaskApiException(ErrorCodes.InvalidGitHubToken, "Enter a valid GitHub access token.", 400);

            return trimmed;
        }

        // Ekranda anahtarın yalnız son dört karakteri görünür.
        public static string TokenHint(string token) => token.Length <= 4 ? "****" : "…" + token[^4..];

        public static SourceConnection RequireConnection(SourceConnection? connection)
        {
            return connection ?? throw new TaskApiException(ErrorCodes.SourceNotConnected, "This project is not connected to a repository.", 404);
        }

        public static string RequireHead(SourceConnection connection)
        {
            return connection.HeadCommit ?? throw new TaskApiException(ErrorCodes.GitHubUnavailable, "The repository has not been read yet. Try again shortly.", 409);
        }

        // Gezginden gelen yol: "\" → "/", baştaki "/" atılır; "..", boş parça kabul edilmez.
        public static string NormalizePath(string? path)
        {
            var normalized = (path ?? string.Empty).Replace('\\', '/').Trim().Trim('/');
            var parts = normalized.Split('/');

            if (normalized.Length == 0 || normalized.Length > 500 || parts.Any(part => part.Length == 0 || part == "." || part == ".."))
                throw new TaskApiException(ErrorCodes.InvalidSourcePath, "Invalid file path.", 400);

            return normalized;
        }

        public static void EnsureViewable(long size)
        {
            if (size > MaxViewBytes)
                throw new TaskApiException(ErrorCodes.SourceFileTooLarge, "This file is too large to view here. Open it on GitHub.", 413);
        }

        // Commit mesajının ilk satırı başlık olarak gösterilir.
        public static string Title(string message)
        {
            var line = message.Split('\n', 2)[0].Trim();
            return line.Length > 200 ? line[..200] : line;
        }

        public static string Clip(string? value, int max)
        {
            var text = value ?? string.Empty;
            return text.Length > max ? text[..max] : text;
        }

        public static string RepositoryUrl(SourceConnection connection) => $"https://github.com/{connection.Owner}/{connection.Repository}";
    }
}
