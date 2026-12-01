using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.External
{
    // GitHub REST API'sinin kullandığımız küçük parçası. Hatalar uygulamanın hata kodlarına çevrilir;
    // GitHub'ın 401'i istemciye 401 olarak gitmez (yoksa arayüz oturumu yenilemeye çalışır).
    public class GitHubClient(HttpClient http) : IGitHubClient
    {
        public const string ApiBase = "https://api.github.com/";

        public async Task<GitHubRepositoryInfo> GetRepository(GitHubCredentials credentials, CancellationToken cancellationToken = default)
        {
            using var document = await GetJson(credentials, Repo(credentials), cancellationToken, notFound: ErrorCodes.GitHubRepositoryNotFound);
            var root = document.RootElement;

            return new GitHubRepositoryInfo
            {
                Owner = root.GetProperty("owner").GetProperty("login").GetString() ?? credentials.Owner,
                Name = root.GetProperty("name").GetString() ?? credentials.Repository,
                DefaultBranch = root.GetProperty("default_branch").GetString() ?? "main",
                IsPrivate = root.TryGetProperty("private", out var isPrivate) && isPrivate.GetBoolean(),
            };
        }

        public async Task<bool> BranchExists(GitHubCredentials credentials, string branch, CancellationToken cancellationToken = default)
        {
            using var request = Request(credentials, HttpMethod.Get, $"{Repo(credentials)}/branches/{Segments(branch)}");
            using var response = await Send(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return false;

            await EnsureSuccess(response, ErrorCodes.GitHubRepositoryNotFound);
            return true;
        }

        // Yalnız sha istenir; ETag aynıysa GitHub 304 döner ve bu istek API kotasından düşmez.
        public async Task<GitHubHead> GetHead(GitHubCredentials credentials, string branch, string? etag, CancellationToken cancellationToken = default)
        {
            using var request = Request(credentials, HttpMethod.Get, $"{Repo(credentials)}/commits/{Segments(branch)}");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github.sha"));
            if (!string.IsNullOrEmpty(etag))
                request.Headers.TryAddWithoutValidation("If-None-Match", etag);

            using var response = await Send(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotModified)
                return new GitHubHead { NotModified = true, ETag = etag };

            await EnsureSuccess(response, ErrorCodes.GitHubBranchNotFound);
            var sha = (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();

            return new GitHubHead { Sha = sha, ETag = response.Headers.ETag?.ToString() };
        }

        public async Task<List<string>> ListCommitShas(GitHubCredentials credentials, string branch, int max, CancellationToken cancellationToken = default)
        {
            var url = $"{Repo(credentials)}/commits?sha={Uri.EscapeDataString(branch)}&per_page={Math.Clamp(max, 1, 100)}";
            using var document = await GetJson(credentials, url, cancellationToken, notFound: ErrorCodes.GitHubBranchNotFound);

            return document.RootElement.EnumerateArray()
                .Select(item => item.GetProperty("sha").GetString() ?? string.Empty)
                .Where(sha => sha.Length > 0)
                .ToList();
        }

        public async Task<List<string>?> CompareShas(GitHubCredentials credentials, string baseSha, string headSha, CancellationToken cancellationToken = default)
        {
            using var request = Request(credentials, HttpMethod.Get, $"{Repo(credentials)}/compare/{baseSha}...{headSha}?per_page=100");
            using var response = await Send(request, cancellationToken);

            // Eski commit artık dalda yoksa (force push) karşılaştırma yapılamaz; çağıran son commit'leri alır.
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
                return null;

            await EnsureSuccess(response, ErrorCodes.GitHubRepositoryNotFound);
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var status = document.RootElement.GetProperty("status").GetString();

            if (status is not ("ahead" or "identical"))
                return null;

            return document.RootElement.GetProperty("commits").EnumerateArray()
                .Select(item => item.GetProperty("sha").GetString() ?? string.Empty)
                .Where(sha => sha.Length > 0)
                .ToList();
        }

        public async Task<GitHubCommitInfo> GetCommit(GitHubCredentials credentials, string sha, CancellationToken cancellationToken = default)
        {
            using var document = await GetJson(credentials, $"{Repo(credentials)}/commits/{sha}", cancellationToken, notFound: ErrorCodes.GitHubRepositoryNotFound);
            var root = document.RootElement;
            var commit = root.GetProperty("commit");
            var author = commit.GetProperty("author");
            var committer = commit.TryGetProperty("committer", out var committerElement) ? committerElement : author;
            var stats = root.TryGetProperty("stats", out var statsElement) ? statsElement : default;

            var info = new GitHubCommitInfo
            {
                Sha = root.GetProperty("sha").GetString() ?? sha,
                Message = commit.GetProperty("message").GetString() ?? string.Empty,
                AuthorName = author.TryGetProperty("name", out var name) ? name.GetString() ?? string.Empty : string.Empty,
                AuthorEmail = author.TryGetProperty("email", out var email) ? email.GetString() : null,
                AuthorLogin = root.TryGetProperty("author", out var account) && account.ValueKind == JsonValueKind.Object && account.TryGetProperty("login", out var login)
                    ? login.GetString()
                    : null,
                CommittedAt = ReadDate(committer) ?? ReadDate(author) ?? DateTime.UtcNow,
                ParentCount = root.TryGetProperty("parents", out var parents) && parents.ValueKind == JsonValueKind.Array ? parents.GetArrayLength() : 1,
                Additions = stats.ValueKind == JsonValueKind.Object ? stats.GetProperty("additions").GetInt32() : 0,
                Deletions = stats.ValueKind == JsonValueKind.Object ? stats.GetProperty("deletions").GetInt32() : 0,
            };

            if (root.TryGetProperty("files", out var files) && files.ValueKind == JsonValueKind.Array)
            {
                info.Files = files.EnumerateArray().Select(file => new GitHubCommitFileInfo
                {
                    Path = file.GetProperty("filename").GetString() ?? string.Empty,
                    Status = file.TryGetProperty("status", out var status) ? status.GetString() ?? string.Empty : string.Empty,
                    Additions = file.TryGetProperty("additions", out var additions) ? additions.GetInt32() : 0,
                    Deletions = file.TryGetProperty("deletions", out var deletions) ? deletions.GetInt32() : 0,
                }).ToList();
            }

            return info;
        }

        public async Task<GitHubTree> GetTree(GitHubCredentials credentials, string sha, CancellationToken cancellationToken = default)
        {
            using var document = await GetJson(credentials, $"{Repo(credentials)}/git/trees/{sha}?recursive=1", cancellationToken, notFound: ErrorCodes.GitHubRepositoryNotFound);
            var root = document.RootElement;

            return new GitHubTree
            {
                Truncated = root.TryGetProperty("truncated", out var truncated) && truncated.GetBoolean(),
                Files = root.GetProperty("tree").EnumerateArray()
                    .Where(item => item.GetProperty("type").GetString() == "blob")
                    .Select(item => new SourceEntryDto
                    {
                        Path = item.GetProperty("path").GetString() ?? string.Empty,
                        Size = item.TryGetProperty("size", out var size) ? size.GetInt64() : 0,
                        Sha = item.GetProperty("sha").GetString() ?? string.Empty,
                    })
                    .ToList(),
            };
        }

        public async Task<byte[]?> GetFile(GitHubCredentials credentials, string sha, string path, long maxBytes, CancellationToken cancellationToken = default)
        {
            using var request = Request(credentials, HttpMethod.Get, $"{Repo(credentials)}/contents/{Segments(path)}?ref={sha}");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github.raw"));

            using var response = await Send(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            await EnsureSuccess(response, ErrorCodes.SourceFileNotFound);
            return await ReadLimited(response, maxBytes, cancellationToken);
        }

        public async Task<byte[]> GetZip(GitHubCredentials credentials, string sha, CancellationToken cancellationToken = default)
        {
            using var request = Request(credentials, HttpMethod.Get, $"{Repo(credentials)}/zipball/{sha}");
            using var response = await Send(request, cancellationToken);

            await EnsureSuccess(response, ErrorCodes.GitHubRepositoryNotFound);
            return await ReadLimited(response, Core.Rules.Business.SourceRules.MaxArchiveBytes, cancellationToken)
                ?? throw new TaskApiException(ErrorCodes.SourceTooLarge, "The repository is too large to download here. Use git clone.", 413);
        }

        // ---------------- yardımcılar ----------------

        private static string Repo(GitHubCredentials credentials) =>
            $"repos/{Uri.EscapeDataString(credentials.Owner)}/{Uri.EscapeDataString(credentials.Repository)}";

        private static string Segments(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

        private static DateTime? ReadDate(JsonElement element)
        {
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty("date", out var date) && date.TryGetDateTime(out var value)
                ? value.ToUniversalTime()
                : null;
        }

        private static HttpRequestMessage Request(GitHubCredentials credentials, HttpMethod method, string url)
        {
            var request = new HttpRequestMessage(method, new Uri(new Uri(ApiBase), url));
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("TaskAPI", "1.0"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            request.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.Token);
            return request;
        }

        private async Task<HttpResponseMessage> Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            try
            {
                return await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                throw new TaskApiException(ErrorCodes.GitHubUnavailable, "GitHub could not be reached.", 502, exception);
            }
            catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TaskApiException(ErrorCodes.GitHubUnavailable, "GitHub did not respond in time.", 504, exception);
            }
        }

        private async Task<JsonDocument> GetJson(GitHubCredentials credentials, string url, CancellationToken cancellationToken, string notFound)
        {
            using var request = Request(credentials, HttpMethod.Get, url);
            using var response = await Send(request, cancellationToken);
            await EnsureSuccess(response, notFound);
            return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        }

        private static System.Threading.Tasks.Task EnsureSuccess(HttpResponseMessage response, string notFound)
        {
            if (response.IsSuccessStatusCode)
                return System.Threading.Tasks.Task.CompletedTask;

            var rateLimited = response.Headers.TryGetValues("x-ratelimit-remaining", out var remaining) && remaining.FirstOrDefault() == "0";

            throw response.StatusCode switch
            {
                HttpStatusCode.Unauthorized =>
                    new TaskApiException(ErrorCodes.GitHubTokenRejected, "GitHub rejected the access token (expired or revoked).", 400),
                HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests when rateLimited || response.StatusCode == HttpStatusCode.TooManyRequests =>
                    new TaskApiException(ErrorCodes.GitHubRateLimited, "GitHub request limit reached. Try again later.", 429),
                HttpStatusCode.Forbidden =>
                    new TaskApiException(ErrorCodes.GitHubTokenRejected, "The access token has no permission for this repository.", 400),
                HttpStatusCode.NotFound =>
                    new TaskApiException(notFound, "Not found on GitHub (or the token cannot see it).", 404),
                _ =>
                    new TaskApiException(ErrorCodes.GitHubUnavailable, $"GitHub returned {(int)response.StatusCode}.", 502),
            };
        }

        // Sınırı aşan cevap null döner; bütün içerik belleğe sınırsız okunmaz.
        private static async Task<byte[]?> ReadLimited(HttpResponseMessage response, long maxBytes, CancellationToken cancellationToken)
        {
            if (response.Content.Headers.ContentLength > maxBytes)
                return null;

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;

            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > maxBytes)
                    return null;
                buffer.Write(chunk, 0, read);
            }

            return buffer.ToArray();
        }
    }
}
