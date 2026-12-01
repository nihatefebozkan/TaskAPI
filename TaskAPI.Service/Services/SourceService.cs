using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    // Proje kaynakları GitHub'dadır: yönetici depoyu bağlar, herkes dosyaları gezer ve yeni commit'leri görür.
    // Kullanıcı "güncellemeyi aldım" dediği commit'ten sonra gelenler için proje açılınca uyarılır.
    public class SourceService(
        ISourceRepository sourceRepository,
        ISourceSyncRunner syncRunner,
        IGitHubClient gitHub,
        ISecretProtector secretProtector,
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        ITaskRepository taskRepository,
        INotificationService notificationService,
        IMemoryCache cache,
        ILogger<SourceService> logger,
        IHttpContextAccessor httpContextAccessor) : ISourceService
    {
        private const int RecentCommitCount = 15;
        private const int UpdateCommitCount = 20;

        public async Task<SourceStatusDto> GetStatus(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<SourceStatusDto>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(projectId);
                    return await BuildStatus(project.Id, userId, canManage);

                }, logger, httpContextAccessor, nameof(GetStatus));
        }

        public async Task<SourceUpdatesDto> GetUpdates(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<SourceUpdatesDto>(
                async () =>
                {
                    var (project, userId, _) = await GetVisibleProject(projectId);
                    return await BuildUpdates(project.Id, userId);

                }, logger, httpContextAccessor, nameof(GetUpdates));
        }

        public async Task<SourceStatusDto> Connect(SourceConnectDto dto)
        {
            return await MethodExecutor.ExecuteAsync<SourceStatusDto>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(dto.ProjectId);
                    ProjectAccessRules.EnsureCanManage(project, userId, canManage);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);

                    var (owner, repository) = SourceRules.ParseRepository(dto.Repository);
                    var token = SourceRules.NormalizeToken(dto.Token);
                    var credentials = new GitHubCredentials { Owner = owner, Repository = repository, Token = token };

                    // Anahtar ve depo kaydedilmeden önce GitHub'da denenir.
                    var info = await gitHub.GetRepository(credentials);
                    var branch = SourceRules.NormalizeBranch(dto.Branch) ?? info.DefaultBranch;
                    if (!await gitHub.BranchExists(credentials, branch))
                        throw new TaskApiException(ErrorCodes.GitHubBranchNotFound, $"Branch '{branch}' was not found.", 400);

                    var existing = await sourceRepository.GetConnection(project.Id);
                    var sameTarget = existing is not null &&
                        string.Equals(existing.Owner, info.Owner, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(existing.Repository, info.Name, StringComparison.OrdinalIgnoreCase) &&
                        existing.Branch == branch;

                    // Başka depo ya da dal: eski geçmiş ve "aldım" kayıtları bu depoya ait olmadığı için silinir.
                    if (existing is not null && !sameTarget)
                        await sourceRepository.DeleteConnection(project.Id);

                    var connection = sameTarget ? existing! : new SourceConnection
                    {
                        ProjectId = project.Id,
                        Provider = SourceRules.GitHub,
                        EncryptedWebhookSecret = secretProtector.Protect(Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24))),
                    };

                    connection.Owner = info.Owner;
                    connection.Repository = info.Name;
                    connection.Branch = branch;
                    connection.EncryptedToken = secretProtector.Protect(token);
                    connection.TokenHint = SourceRules.TokenHint(token);
                    connection.ConnectedById = userId;
                    connection.ConnectedAt = DateTime.UtcNow;
                    connection.LastError = null;
                    await sourceRepository.SaveConnection(connection);

                    await syncRunner.Sync(project.Id, throwOnError: true);

                    // Bağlayan kişi deponun güncel halini zaten biliyor; ona uyarı çıkmaz.
                    var saved = SourceRules.RequireConnection(await sourceRepository.GetConnection(project.Id));
                    if (saved.HeadCommit is not null)
                        await MarkSeen(project.Id, userId, saved.HeadCommit);

                    await notificationService.ProjectChanged(project.Id);
                    return await BuildStatus(project.Id, userId, canManage);

                }, logger, httpContextAccessor, nameof(Connect));
        }

        public async Task<bool> Disconnect(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(projectId);
                    ProjectAccessRules.EnsureCanManage(project, userId, canManage);
                    SourceRules.RequireConnection(await sourceRepository.GetConnection(project.Id));

                    await sourceRepository.DeleteConnection(project.Id);
                    await notificationService.ProjectChanged(project.Id);
                    return true;

                }, logger, httpContextAccessor, nameof(Disconnect));
        }

        // Webhook gelmediyse ya da beklemek istemeyen kullanıcı için: GitHub'a hemen sorulur.
        public async Task<SourceStatusDto> Refresh(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<SourceStatusDto>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(projectId);
                    SourceRules.RequireConnection(await sourceRepository.GetConnection(project.Id));

                    await syncRunner.Sync(project.Id, throwOnError: true);
                    return await BuildStatus(project.Id, userId, canManage);

                }, logger, httpContextAccessor, nameof(Refresh));
        }

        public async Task<SourceUpdatesDto> Acknowledge(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<SourceUpdatesDto>(
                async () =>
                {
                    var (project, userId, _) = await GetVisibleProject(projectId);
                    var connection = SourceRules.RequireConnection(await sourceRepository.GetConnection(project.Id));

                    await MarkSeen(project.Id, userId, SourceRules.RequireHead(connection));
                    return await BuildUpdates(project.Id, userId);

                }, logger, httpContextAccessor, nameof(Acknowledge));
        }

        public async Task<SourceFileDto> GetFile(int projectId, string path)
        {
            return await MethodExecutor.ExecuteAsync<SourceFileDto>(
                async () =>
                {
                    var (project, _, _) = await GetVisibleProject(projectId);
                    var connection = SourceRules.RequireConnection(await sourceRepository.GetConnection(project.Id));
                    var head = SourceRules.RequireHead(connection);
                    var normalized = SourceRules.NormalizePath(path);
                    var credentials = Credentials(connection);

                    var entry = (await GetTree(connection, credentials, head)).Files.FirstOrDefault(file => file.Path == normalized)
                        ?? throw new TaskApiException(ErrorCodes.SourceFileNotFound, "File not found.", 404);

                    var result = new SourceFileDto
                    {
                        Path = entry.Path,
                        Size = entry.Size,
                        Url = $"{SourceRules.RepositoryUrl(connection)}/blob/{head}/{string.Join('/', entry.Path.Split('/').Select(Uri.EscapeDataString))}",
                    };

                    SourceRules.EnsureViewable(entry.Size);
                    var content = await gitHub.GetFile(credentials, head, entry.Path, SourceRules.MaxViewBytes)
                        ?? throw new TaskApiException(ErrorCodes.SourceFileNotFound, "File not found.", 404);

                    // İlk 8000 baytta boş karakter varsa ikili dosya sayılır; içerik gösterilmez.
                    result.IsBinary = content.AsSpan(0, Math.Min(content.Length, 8000)).Contains((byte)0);
                    result.Content = result.IsBinary ? null : Encoding.UTF8.GetString(content);
                    return result;

                }, logger, httpContextAccessor, nameof(GetFile));
        }

        public async Task<SourceArchiveDto> Download(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<SourceArchiveDto>(
                async () =>
                {
                    var (project, _, _) = await GetVisibleProject(projectId);
                    var connection = SourceRules.RequireConnection(await sourceRepository.GetConnection(project.Id));
                    var head = SourceRules.RequireHead(connection);

                    return new SourceArchiveDto
                    {
                        FileName = $"{connection.Repository}-{head[..7]}.zip",
                        Content = await gitHub.GetZip(Credentials(connection), head),
                    };

                }, logger, httpContextAccessor, nameof(Download));
        }

        // Görev detayı → Commit'ler: mesajında bu görevin numarası (T-3) geçen commit'ler.
        public async Task<TaskCommitListDto> GetTaskCommits(int taskId)
        {
            return await MethodExecutor.ExecuteAsync<TaskCommitListDto>(
                async () =>
                {
                    var task = TaskAccessRules.RequireTask(await taskRepository.Get(taskId));
                    var (project, _, _) = await GetVisibleProject(task.ProjectId);
                    var connection = await sourceRepository.GetConnection(project.Id);
                    if (connection is null)
                        return new TaskCommitListDto { IsConnected = false };

                    var commits = await sourceRepository.GetCommitsForTask(project.Id, task.Number);
                    var links = await sourceRepository.GetAuthorLinks(project.Id);
                    var logins = await userRepository.GetGitHubLogins();
                    var repositoryUrl = SourceRules.RepositoryUrl(connection);

                    var userIds = commits
                        .Select(commit => ResolveAuthor(commit, links, logins))
                        .OfType<int>()
                        .Distinct()
                        .ToList();
                    var usernames = await userRepository.GetUsernames(userIds);

                    return new TaskCommitListDto
                    {
                        IsConnected = true,
                        Items = commits.Select(commit =>
                        {
                            var dto = new TaskCommitDto();
                            Fill(dto, commit, repositoryUrl);
                            var userId = ResolveAuthor(commit, links, logins);
                            dto.Username = userId is int id ? usernames.GetValueOrDefault(id) : null;
                            return dto;
                        }).ToList(),
                    };

                }, logger, httpContextAccessor, nameof(GetTaskCommits));
        }

        // Üyeler ekranı → Kod katkıları. days: 7, 30, 90 ya da 0 (tümü).
        public async Task<SourceStatsDto> GetStats(int projectId, int days)
        {
            return await MethodExecutor.ExecuteAsync<SourceStatsDto>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(projectId);
                    var connection = await sourceRepository.GetConnection(project.Id);
                    if (connection is null)
                        return new SourceStatsDto { IsConnected = false, CanManage = canManage };

                    var period = days is 7 or 30 or 90 ? days : 0;
                    var memberIds = (await projectRepository.GetMembers(project.Id)).Select(member => member.UserId).ToHashSet();
                    memberIds.Add(project.ManagerId);

                    var commits = await sourceRepository.GetCommitsWithDetails(project.Id, SourceRules.MaxStatsCommits);
                    var logins = await userRepository.GetGitHubLogins();
                    var links = await sourceRepository.GetAuthorLinks(project.Id);
                    var userIds = memberIds.Concat(links.Values).Concat(logins.Values).Distinct().ToList();
                    var usernames = await userRepository.GetUsernames(userIds);

                    var input = new SourceStatsInput
                    {
                        Commits = commits,
                        Pushes = await sourceRepository.GetPushes(project.Id, SourceRules.MaxStatsPushes),
                        AuthorLinks = links,
                        GitHubLogins = logins,
                        MemberIds = memberIds,
                        Usernames = usernames,
                        UserGitHubLogins = logins.GroupBy(pair => pair.Value).ToDictionary(group => group.Key, group => (string?)group.First().Key),
                        CurrentUserId = userId,
                        CanManage = canManage,
                        Days = period,
                        Now = DateTime.UtcNow,
                        TimeZone = TimeZoneInfo.Local,
                        RepositoryUrl = SourceRules.RepositoryUrl(connection),
                    };

                    var (stats, numbers) = SourceStatsBuilder.Build(input);

                    // Son push'taki görevlerin adları (görev açıksa bağlantı verilir).
                    var tasks = await taskRepository.GetByNumbers(project.Id, numbers);
                    foreach (var reference in stats.Contributors.Where(item => item.Last is not null).SelectMany(item => item.Last!.Tasks))
                    {
                        if (tasks.TryGetValue(reference.Number, out var task))
                        {
                            reference.TaskId = task.Id;
                            reference.Title = task.Title;
                        }
                    }

                    if (canManage)
                    {
                        stats.Members = memberIds
                            .Select(id => new SourceMemberOptionDto { UserId = id, Username = usernames.GetValueOrDefault(id) ?? "#" + id })
                            .OrderBy(item => item.Username, StringComparer.CurrentCultureIgnoreCase)
                            .ToList();
                    }

                    return stats;

                }, logger, httpContextAccessor, nameof(GetStats));
        }

        // Tanınmayan yazarı proje üyesine bağlar (ya da bağı kaldırır); geçmiş commit'ler de o kişiye sayılır.
        public async Task<bool> MapAuthor(SourceAuthorMapDto dto)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(dto.ProjectId);
                    ProjectAccessRules.EnsureCanManage(project, userId, canManage);
                    SourceRules.RequireConnection(await sourceRepository.GetConnection(project.Id));
                    var key = SourceRules.NormalizeAuthorKey(dto.AuthorKey);

                    if (dto.UserId is int target && target != project.ManagerId && !await projectRepository.IsMember(project.Id, target))
                        throw new TaskApiException(ErrorCodes.InvalidAuthor, "Authors can only be linked to project members.", 400);

                    await sourceRepository.SaveAuthorLink(project.Id, key, dto.UserId);
                    return true;

                }, logger, httpContextAccessor, nameof(MapAuthor));
        }

        // ---------------- yardımcılar ----------------

        private static int? ResolveAuthor(SourceCommit commit, Dictionary<string, int> links, Dictionary<string, int> logins)
        {
            var key = SourceRules.AuthorKey(commit.AuthorLogin, commit.AuthorEmail, commit.AuthorName);
            if (links.TryGetValue(key, out var linked))
                return linked;

            return commit.AuthorLogin is not null && logins.TryGetValue(commit.AuthorLogin.ToLowerInvariant(), out var userId) ? userId : null;
        }

        private static void Fill(SourceCommitDto dto, SourceCommit commit, string repositoryUrl)
        {
            dto.Sha = commit.Sha;
            dto.Message = SourceRules.Title(commit.Message);
            dto.AuthorName = commit.AuthorName;
            dto.AuthorLogin = commit.AuthorLogin;
            dto.CommittedAt = commit.CommittedAt;
            dto.Additions = commit.Additions;
            dto.Deletions = commit.Deletions;
            dto.ChangedFiles = commit.ChangedFiles;
            dto.Url = $"{repositoryUrl}/commit/{commit.Sha}";
        }

        private async Task<SourceStatusDto> BuildStatus(int projectId, int userId, bool canManage)
        {
            var connection = await sourceRepository.GetConnection(projectId);
            if (connection is null)
                return new SourceStatusDto { IsConnected = false, CanManage = canManage };

            var sync = await sourceRepository.GetSync(projectId, userId);
            var recent = await sourceRepository.GetRecentCommits(projectId, RecentCommitCount);
            var connectedBy = (await userRepository.GetUsernames([connection.ConnectedById])).GetValueOrDefault(connection.ConnectedById);
            var repositoryUrl = SourceRules.RepositoryUrl(connection);

            var status = new SourceStatusDto
            {
                IsConnected = true,
                CanManage = canManage,
                Repository = new SourceRepositoryDto
                {
                    Owner = connection.Owner,
                    Name = connection.Repository,
                    Branch = connection.Branch,
                    Url = repositoryUrl,
                    CloneUrl = repositoryUrl + ".git",
                    ConnectedAt = connection.ConnectedAt,
                    ConnectedByUsername = connectedBy,
                    TokenHint = canManage ? connection.TokenHint : null,
                    WebhookSecret = canManage ? TryUnprotect(connection.EncryptedWebhookSecret) : null,
                },
                Head = connection.HeadCommit is null ? null : HeadDto(connection, recent, repositoryUrl),
                LastCheckedAt = connection.LastCheckedAt,
                LastError = connection.LastError,
                SeenCommit = sync?.CommitSha,
                SeenAt = sync?.SyncedAt,
                IsUpToDate = connection.HeadCommit is null || sync?.CommitSha == connection.HeadCommit,
                RecentCommits = recent.Select(commit => ToDto(commit, repositoryUrl)).ToList(),
            };

            if (connection.HeadCommit is not null)
            {
                try
                {
                    var tree = await GetTree(connection, Credentials(connection), connection.HeadCommit);
                    status.Files = tree.Files;
                    status.FilesTruncated = tree.Truncated;
                }
                catch (Exception exception) when (exception is TaskApiException or CryptographicException)
                {
                    // Anahtar geçersizse dosya listesi gelmez ama sayfa açılır; hata bilgisi yöneticiye gösterilir.
                    status.LastError ??= exception is TaskApiException apiException ? apiException.errorModel.ErrorCode : ErrorCodes.GitHubTokenRejected;
                }
            }

            return status;
        }

        private async Task<SourceUpdatesDto> BuildUpdates(int projectId, int userId)
        {
            var connection = await sourceRepository.GetConnection(projectId);
            if (connection?.HeadCommit is null)
                return new SourceUpdatesDto { IsConnected = connection is not null };

            var sync = await sourceRepository.GetSync(projectId, userId);
            var repositoryUrl = SourceRules.RepositoryUrl(connection);
            var result = new SourceUpdatesDto
            {
                IsConnected = true,
                HeadCommit = connection.HeadCommit,
                Branch = connection.Branch,
                CloneUrl = repositoryUrl + ".git",
                NeverSynced = sync is null,
                IsUpToDate = sync?.CommitSha == connection.HeadCommit,
            };

            if (!result.IsUpToDate)
            {
                var (items, total) = await sourceRepository.GetCommitsAfter(projectId, sync?.CommitSha, UpdateCommitCount);
                result.Commits = items.Select(commit => ToDto(commit, repositoryUrl)).ToList();
                result.MissingCount = Math.Max(total, 1);
            }

            return result;
        }

        private async System.Threading.Tasks.Task MarkSeen(int projectId, int userId, string sha)
        {
            await sourceRepository.SaveSync(new SourceSync
            {
                ProjectId = projectId,
                UserId = userId,
                CommitSha = sha,
                SyncedAt = DateTime.UtcNow,
            });
        }

        // Bir commit'in ağacı hiç değişmez; aynı sha için GitHub'a tekrar sorulmaz.
        private async Task<GitHubTree> GetTree(SourceConnection connection, GitHubCredentials credentials, string sha)
        {
            var key = $"source-tree:{connection.ProjectId}:{connection.Owner}/{connection.Repository}:{sha}";
            if (cache.TryGetValue(key, out GitHubTree? cached) && cached is not null)
                return cached;

            var tree = await gitHub.GetTree(credentials, sha);
            cache.Set(key, tree, new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(15) });
            return tree;
        }

        private GitHubCredentials Credentials(SourceConnection connection) => new()
        {
            Owner = connection.Owner,
            Repository = connection.Repository,
            Token = secretProtector.Unprotect(connection.EncryptedToken),
        };

        private string? TryUnprotect(string value)
        {
            try
            {
                return secretProtector.Unprotect(value);
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        private static SourceCommitDto HeadDto(SourceConnection connection, List<SourceCommit> recent, string repositoryUrl)
        {
            var commit = recent.FirstOrDefault(item => item.Sha == connection.HeadCommit);
            if (commit is not null)
                return ToDto(commit, repositoryUrl);

            return new SourceCommitDto
            {
                Sha = connection.HeadCommit!,
                Message = connection.HeadMessage ?? string.Empty,
                AuthorName = connection.HeadAuthor ?? string.Empty,
                CommittedAt = connection.HeadAt ?? connection.LastChangedAt ?? connection.ConnectedAt,
                Url = $"{repositoryUrl}/commit/{connection.HeadCommit}",
            };
        }

        private static SourceCommitDto ToDto(SourceCommit commit, string repositoryUrl) => new()
        {
            Sha = commit.Sha,
            Message = SourceRules.Title(commit.Message),
            AuthorName = commit.AuthorName,
            AuthorLogin = commit.AuthorLogin,
            CommittedAt = commit.CommittedAt,
            Additions = commit.Additions,
            Deletions = commit.Deletions,
            ChangedFiles = commit.ChangedFiles,
            Url = $"{repositoryUrl}/commit/{commit.Sha}",
        };

        private async Task<(Project Project, int UserId, bool CanManage)> GetVisibleProject(int projectId)
        {
            var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
            var isAdmin = RoleRules.IsAdmin(await RolePermissionCache.GetOrLoad(httpContextAccessor.HttpContext, () => userRepository.GetRolePermissions(userId)));
            var isMember = await projectRepository.IsMember(projectId, userId);
            var project = ProjectAccessRules.RequireVisible(await projectRepository.Get(projectId), userId, isAdmin, isMember);

            return (project, userId, ProjectAccessRules.CanManage(project, userId, isAdmin));
        }
    }
}
