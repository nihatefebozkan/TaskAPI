using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    // GitHub'daki dalın son commit'ini alır, yeni commit'leri (yazar, satır, dosya) kaydeder ve projeyi açık tutanlara haber verir.
    // HTTP isteğine bağlı değildir: arka plan servisi, webhook ve "Şimdi denetle" aynı yolu kullanır.
    public class SourceSyncRunner(
        ISourceRepository sourceRepository,
        IGitHubClient gitHub,
        ISecretProtector secretProtector,
        INotificationService notificationService,
        ILogger<SourceSyncRunner> logger) : ISourceSyncRunner
    {
        // Aynı proje için webhook ile zamanlayıcı aynı anda çalışırsa commit'ler iki kez yazılmasın.
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> Locks = new();

        public async Task<bool> Sync(int projectId, bool throwOnError = false, CancellationToken cancellationToken = default)
        {
            var gate = Locks.GetOrAdd(projectId, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(cancellationToken);

            try
            {
                var connection = await sourceRepository.GetConnection(projectId);
                if (connection is null)
                    return false;

                try
                {
                    var credentials = Credentials(connection);
                    // Baş hiç okunmadıysa ETag gönderilmez; yoksa 304 ile ilk içe aktarma atlanırdı.
                    var head = await gitHub.GetHead(credentials, connection.Branch, connection.HeadCommit is null ? null : connection.ETag, cancellationToken);

                    connection.LastCheckedAt = DateTime.UtcNow;
                    connection.LastError = null;

                    if (head.NotModified || head.Sha is null || head.Sha == connection.HeadCommit)
                    {
                        connection.ETag = head.ETag ?? connection.ETag;
                        await sourceRepository.SaveConnection(connection);
                        return false;
                    }

                    await Import(connection, credentials, head.Sha, cancellationToken);
                    connection.ETag = head.ETag;
                    connection.LastChangedAt = DateTime.UtcNow;
                    await sourceRepository.SaveConnection(connection);
                    await notificationService.ProjectChanged(projectId);

                    logger.LogInformation("Project {ProjectId} source moved to {Sha}.", projectId, head.Sha);
                    return true;
                }
                catch (TaskApiException exception)
                {
                    connection.LastCheckedAt = DateTime.UtcNow;
                    connection.LastError = exception.errorModel.ErrorCode;
                    await sourceRepository.SaveConnection(connection);

                    if (throwOnError)
                        throw;

                    logger.LogWarning("Project {ProjectId} source check failed: {Code}", projectId, exception.errorModel.ErrorCode);
                    return false;
                }
                catch (CryptographicException exception)
                {
                    // Pepper anahtarı değiştiyse kayıtlı anahtar çözülemez; yönetici yeniden bağlamalı.
                    connection.LastCheckedAt = DateTime.UtcNow;
                    connection.LastError = ErrorCodes.GitHubTokenRejected;
                    await sourceRepository.SaveConnection(connection);

                    if (throwOnError)
                        throw new TaskApiException(ErrorCodes.GitHubTokenRejected, "The stored access token cannot be read. Connect the repository again.", 400, exception);

                    return false;
                }
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<bool> VerifyWebhook(int projectId, string signature, byte[] body)
        {
            var connection = await sourceRepository.GetConnection(projectId);
            if (connection is null || !signature.StartsWith("sha256=", StringComparison.Ordinal))
                return false;

            try
            {
                var secret = secretProtector.Unprotect(connection.EncryptedWebhookSecret);
                var expected = "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));
                return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(signature));
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        public async System.Threading.Tasks.Task RecordPush(int projectId, GitHubPushInfo push)
        {
            await sourceRepository.AddPush(new SourcePush
            {
                ProjectId = projectId,
                PusherLogin = push.PusherLogin is null ? null : SourceRules.Clip(push.PusherLogin, 100),
                PusherName = SourceRules.Clip(push.PusherName, 100),
                PusherEmail = push.PusherEmail is null ? null : SourceRules.Clip(push.PusherEmail, 200),
                PushedAt = DateTime.UtcNow,
                HeadSha = SourceRules.Clip(push.HeadSha, 40),
                Commits = push.Shas.Where(sha => sha.Length == 40).Distinct().Take(500)
                    .Select(sha => new SourcePushCommit { Sha = sha }).ToList(),
            });
        }

        public async Task<bool> IsTrackedBranch(int projectId, string gitRef)
        {
            var connection = await sourceRepository.GetConnection(projectId);
            return connection is not null && gitRef == "refs/heads/" + connection.Branch;
        }

        private GitHubCredentials Credentials(SourceConnection connection) => new()
        {
            Owner = connection.Owner,
            Repository = connection.Repository,
            Token = secretProtector.Unprotect(connection.EncryptedToken),
        };

        // Önceki baştan yenisine gelen commit'ler; geçmiş yeniden yazıldıysa (force push) dalın son commit'leri.
        private async System.Threading.Tasks.Task Import(SourceConnection connection, GitHubCredentials credentials, string headSha, CancellationToken cancellationToken)
        {
            List<string>? shas = null;

            if (connection.HeadCommit is not null)
                shas = await gitHub.CompareShas(credentials, connection.HeadCommit, headSha, cancellationToken);

            if (shas is null)
            {
                var recent = await gitHub.ListCommitShas(credentials, connection.Branch, SourceRules.FirstImportCommits, cancellationToken);
                recent.Reverse();
                shas = recent;
            }

            var wanted = shas.TakeLast(SourceRules.MaxImportedCommits).ToList();
            var known = await sourceRepository.GetKnownShas(connection.ProjectId, wanted.Append(headSha));
            var imported = new List<SourceCommit>();

            foreach (var sha in wanted.Where(sha => !known.Contains(sha)))
            {
                var info = await gitHub.GetCommit(credentials, sha, cancellationToken);
                imported.Add(ToEntity(connection.ProjectId, info));
                known.Add(sha);
            }

            if (imported.Count > 0)
                await sourceRepository.AddCommits(imported);

            var head = imported.FirstOrDefault(commit => commit.Sha == headSha);
            if (head is null)
            {
                var info = await gitHub.GetCommit(credentials, headSha, cancellationToken);
                head = ToEntity(connection.ProjectId, info);

                if (!known.Contains(headSha))
                    await sourceRepository.AddCommits([head]);
            }

            connection.HeadCommit = headSha;
            connection.HeadMessage = SourceRules.Title(head.Message);
            connection.HeadAuthor = SourceRules.Clip(head.AuthorLogin ?? head.AuthorName, 100);
            connection.HeadAt = head.CommittedAt;
        }

        private static SourceCommit ToEntity(int projectId, GitHubCommitInfo info) => new()
        {
            ProjectId = projectId,
            Sha = info.Sha,
            Message = SourceRules.Clip(info.Message.Trim(), 1000),
            AuthorName = SourceRules.Clip(info.AuthorName, 100),
            AuthorLogin = info.AuthorLogin is null ? null : SourceRules.Clip(info.AuthorLogin, 100),
            AuthorEmail = info.AuthorEmail is null ? null : SourceRules.Clip(info.AuthorEmail, 200),
            CommittedAt = info.CommittedAt,
            ImportedAt = DateTime.UtcNow,
            Additions = info.Additions,
            Deletions = info.Deletions,
            ChangedFiles = info.Files.Count,
            IsMerge = info.ParentCount > 1,
            RefsParsed = true,
            TaskRefs = TaskRules.FindTaskNumbers(info.Message)
                .Select(number => new SourceCommitTask { ProjectId = projectId, TaskNumber = number })
                .ToList(),
            Files = info.Files.Select(file => new SourceCommitFile
            {
                Path = SourceRules.Clip(file.Path, 500),
                Status = SourceRules.Clip(file.Status, 20),
                Additions = file.Additions,
                Deletions = file.Deletions,
            }).ToList(),
        };
    }
}
