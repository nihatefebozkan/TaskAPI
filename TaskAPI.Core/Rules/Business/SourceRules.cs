using System.Text.RegularExpressions;
using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Dtos;

namespace TaskAPI.Core.Rules.Business
{
    public static class SourceRules
    {
        public const long MaxFileBytes = 20L * 1024 * 1024;
        public const long MaxTotalBytes = 200L * 1024 * 1024;
        public const string GitignoreName = ".gitignore";

        // .gitignore ne derse desin depoya hiç girmeyen klasörler (arayüzdeki listeyle aynı).
        private static readonly HashSet<string> SkippedFolders = new(StringComparer.OrdinalIgnoreCase)
        {
            "node_modules", ".git", "bin", "obj", "dist", "build", ".vs", ".idea"
        };

        // Ham yol da gelebilir ("\" ayraçlı, "/" ile başlayan); yol doğrulamasından önce elemek için normalize edilmeden bakılır.
        public static bool IsAlwaysSkipped(string? path)
        {
            var segments = (path ?? string.Empty).Replace('\\', '/').Trim('/').Split('/');
            return segments.Take(segments.Length - 1).Any(SkippedFolders.Contains);
        }

        // Proje .gitignore getirmezse depoya bu eklenir; paketleri üye kendi bilgisayarında kurar.
        public const string DefaultGitignore =
            "node_modules/\nbin/\nobj/\ndist/\nbuild/\n.vs/\n.idea/\n.vscode/\n*.user\n*.suo\n*.log\n.env\n";

        public static void EnsureFileSize(long length)
        {
            if (length > MaxFileBytes)
                throw new TaskApiException(ErrorCodes.SourceTooLarge, "A file can be at most 20 MB.", 413);
        }

        public static void EnsureTotalSize(long length)
        {
            if (length > MaxTotalBytes)
                throw new TaskApiException(ErrorCodes.SourceTooLarge, "Sources can be at most 200 MB in total.", 413);
        }

        public static void EnsureHasFiles(int count)
        {
            if (count == 0)
                throw new TaskApiException(ErrorCodes.SourceEmpty, "No files to upload (all files were empty or ignored).", 400);
        }

        public static void EnsureSourceExists(ProjectSourceState state)
        {
            if (state == ProjectSourceState.Missing)
                throw new TaskApiException(ErrorCodes.SourceNotFound, "This project has no sources yet.", 404);
        }

        public static void EnsureSynced(string? syncedCommit)
        {
            if (string.IsNullOrEmpty(syncedCommit))
                throw new TaskApiException(ErrorCodes.SourceNotSynced, "Synchronize before downloading.", 409);
        }

        // Tarayıcıdan gelen göreli yol: "\" → "/", baştaki "/" atılır; "..", ".git" ve boş parça kabul edilmez.
        public static string NormalizePath(string? path)
        {
            var normalized = (path ?? string.Empty).Replace('\\', '/').Trim().TrimStart('/');
            var parts = normalized.Split('/');

            if (normalized.Length == 0 || normalized.Length > 400 ||
                parts.Any(part => part.Length == 0 || part == "." || part == ".." || part == ".git" || part.Contains(':')))
                throw new TaskApiException(ErrorCodes.InvalidSourcePath, $"Invalid file path: {path}", 400);

            return normalized;
        }

        // Klasör seçilince bütün yollar klasör adıyla başlar (ör. "TaskAPI/src/a.ts"); ortak kök atılır.
        public static List<SourceUploadFile> StripCommonRoot(List<SourceUploadFile> files)
        {
            if (files.Count == 0 || files.Any(file => !file.Path.Contains('/')))
                return files;

            var root = files[0].Path[..(files[0].Path.IndexOf('/') + 1)];
            if (files.Any(file => !file.Path.StartsWith(root, StringComparison.Ordinal)))
                return files;

            foreach (var file in files)
                file.Path = file.Path[root.Length..];

            return files;
        }

        // .gitignore'un yaygın alt kümesi: "ad", "ad/", "/kök", "*.uzantı", "klasör/**", "#" yorum, "!" desteklenmez.
        public static List<Regex> ParseGitignore(string content)
        {
            var patterns = new List<Regex>();

            foreach (var raw in content.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#') || line.StartsWith('!'))
                    continue;

                var directoryOnly = line.EndsWith('/');
                var anchored = line.StartsWith('/') || line.TrimEnd('/').Contains('/');
                var body = line.Trim('/');

                var regex = Regex.Escape(body)
                    .Replace(@"\*\*", ".*")
                    .Replace(@"\*", "[^/]*")
                    .Replace(@"\?", "[^/]");

                var prefix = anchored ? "^" : "(^|/)";
                var suffix = directoryOnly ? "/" : "($|/)";
                patterns.Add(new Regex(prefix + regex + suffix, RegexOptions.CultureInvariant));
            }

            return patterns;
        }

        public static bool IsIgnored(string path, IReadOnlyList<Regex> patterns)
        {
            return patterns.Any(pattern => pattern.IsMatch(path));
        }
    }

    public enum ProjectSourceState
    {
        Missing,
        Ready,
    }
}
