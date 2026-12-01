using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface ISourceService
    {
        Task<SourceStatusDto> GetStatus(int projectId);
        Task<SourceUpdatesDto> GetUpdates(int projectId);
        Task<SourceStatusDto> Connect(SourceConnectDto dto);
        Task<bool> Disconnect(int projectId);
        Task<SourceStatusDto> Refresh(int projectId);
        Task<SourceUpdatesDto> Acknowledge(int projectId);
        Task<SourceFileDto> GetFile(int projectId, string path);
        Task<SourceArchiveDto> Download(int projectId);
        Task<TaskCommitListDto> GetTaskCommits(int taskId);
        Task<SourceStatsDto> GetStats(int projectId, int days);
        Task<bool> MapAuthor(SourceAuthorMapDto dto);
    }

    // GitHub'dan son durumu çeker. HTTP isteği dışında (arka plan, webhook) da çalışır.
    public interface ISourceSyncRunner
    {
        // true: yeni commit geldi.
        Task<bool> Sync(int projectId, bool throwOnError = false, CancellationToken cancellationToken = default);
        Task<bool> VerifyWebhook(int projectId, string signature, byte[] body);
        Task<bool> IsTrackedBranch(int projectId, string gitRef);
        System.Threading.Tasks.Task RecordPush(int projectId, GitHubPushInfo push);
    }

    // Webhook'tan gelen projeyi sıraya koyar; arka plan servisi sırayla senkronize eder.
    public interface ISourceSyncQueue
    {
        void Enqueue(int projectId);
    }

    public interface IGitHubClient
    {
        Task<GitHubRepositoryInfo> GetRepository(GitHubCredentials credentials, CancellationToken cancellationToken = default);
        Task<bool> BranchExists(GitHubCredentials credentials, string branch, CancellationToken cancellationToken = default);
        Task<GitHubHead> GetHead(GitHubCredentials credentials, string branch, string? etag, CancellationToken cancellationToken = default);
        // Dalın en yeni commit'leri (yeniden eskiye), sha bilgisiyle.
        Task<List<string>> ListCommitShas(GitHubCredentials credentials, string branch, int max, CancellationToken cancellationToken = default);
        // base'den head'e gelen commit'ler (eskiden yeniye); base dalda yoksa (force push) null.
        Task<List<string>?> CompareShas(GitHubCredentials credentials, string baseSha, string headSha, CancellationToken cancellationToken = default);
        Task<GitHubCommitInfo> GetCommit(GitHubCredentials credentials, string sha, CancellationToken cancellationToken = default);
        Task<GitHubTree> GetTree(GitHubCredentials credentials, string sha, CancellationToken cancellationToken = default);
        Task<byte[]?> GetFile(GitHubCredentials credentials, string sha, string path, long maxBytes, CancellationToken cancellationToken = default);
        Task<byte[]> GetZip(GitHubCredentials credentials, string sha, CancellationToken cancellationToken = default);
    }

    // Erişim anahtarı gibi sırları veritabanına şifreli yazar.
    public interface ISecretProtector
    {
        string Protect(string value);
        string Unprotect(string value);
    }
}
