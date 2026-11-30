using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    // Proje kaynakları ve görev teslimleri:
    // yönetici yükler (tam hali) → üye senkronize edip indirir → değişikliklerini teslim eder → yönetici inceler, onaylar ya da reddeder.
    public class SourceService(
        ISourceRepository sourceRepository,
        ISourceStore sourceStore,
        IProjectRepository projectRepository,
        IProjectColumnRepository columnRepository,
        ITaskRepository taskRepository,
        IUserRepository userRepository,
        INotificationService notificationService,
        ILogger<SourceService> logger,
        IHttpContextAccessor httpContextAccessor) : ISourceService
    {
        private const int MaxPatchChars = 2_000_000;

        public async Task<SourceStatusDto> GetStatus(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<SourceStatusDto>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(projectId);

                    return await BuildStatus(project, userId, canManage);

                }, logger, httpContextAccessor, nameof(GetStatus));
        }

        public async Task<SourceStatusDto> Upload(int projectId, List<SourceUploadFile> files)
        {
            return await MethodExecutor.ExecuteAsync<SourceStatusDto>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(projectId);
                    ProjectAccessRules.EnsureCanManage(project, userId, canManage);
                    ProjectRules.EnsureOpen(project, DateTime.UtcNow);

                    // Atlanan klasörler (.git dahil) yol doğrulamasından önce çıkarılır; yoksa ".git" yolu bütün yüklemeyi reddettirir.
                    files = files.Where(file => !SourceRules.IsAlwaysSkipped(file.Path)).ToList();

                    foreach (var file in files)
                    {
                        file.Path = SourceRules.NormalizePath(file.Path);
                        SourceRules.EnsureFileSize(file.Content.LongLength);
                    }

                    files = SourceRules.StripCommonRoot(files);

                    // Projenin .gitignore'u varsa ona, yoksa varsayılana göre süzülür; varsayılan depoya eklenir.
                    var gitignore = files.FirstOrDefault(file => file.Path == SourceRules.GitignoreName);
                    if (gitignore is null)
                    {
                        gitignore = new SourceUploadFile { Path = SourceRules.GitignoreName, Content = Encoding.UTF8.GetBytes(SourceRules.DefaultGitignore) };
                        files.Add(gitignore);
                    }

                    var patterns = SourceRules.ParseGitignore(Encoding.UTF8.GetString(gitignore.Content));
                    var kept = files
                        .Where(file => !SourceRules.IsAlwaysSkipped(file.Path))
                        .Where(file => file.Path == SourceRules.GitignoreName || !SourceRules.IsIgnored(file.Path, patterns))
                        .GroupBy(file => file.Path, StringComparer.Ordinal)
                        .Select(group => group.Last())
                        .ToList();

                    SourceRules.EnsureHasFiles(kept.Count(file => file.Path != SourceRules.GitignoreName));
                    var totalBytes = kept.Sum(file => file.Content.LongLength);
                    SourceRules.EnsureTotalSize(totalBytes);

                    var username = await Username(userId);
                    var commit = await sourceStore.CommitSnapshot(project.Id, kept, $"Sources uploaded by {username}", username);

                    await SaveHead(project.Id, commit, userId);
                    await EnsureReviewColumn(project.Id);
                    await notificationService.ProjectChanged(project.Id);

                    return await BuildStatus(project, userId, canManage);

                }, logger, httpContextAccessor, nameof(Upload));
        }

        // Kullanıcı için güncel sürüm işaretlenir; "İndir" bu sürümü verir, teslim bu sürüme göre hesaplanır.
        public async Task<SourceStatusDto> Sync(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<SourceStatusDto>(
                async () =>
                {
                    var (project, userId, canManage) = await GetVisibleProject(projectId);
                    var source = await sourceRepository.GetSource(project.Id);
                    SourceRules.EnsureSourceExists(source is null ? ProjectSourceState.Missing : ProjectSourceState.Ready);

                    await sourceRepository.SaveSync(new SourceSync
                    {
                        ProjectId = project.Id,
                        UserId = userId,
                        CommitSha = source!.HeadCommit,
                        SyncedAt = DateTime.UtcNow,
                    });

                    return await BuildStatus(project, userId, canManage);

                }, logger, httpContextAccessor, nameof(Sync));
        }

        public async Task<SourceArchiveDto> Download(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<SourceArchiveDto>(
                async () =>
                {
                    var (project, userId, _) = await GetVisibleProject(projectId);
                    var sync = await sourceRepository.GetSync(project.Id, userId);
                    SourceRules.EnsureSynced(sync?.CommitSha);

                    var folder = SafeName(project.Name);
                    using var stream = new MemoryStream();
                    await sourceStore.WriteZip(project.Id, sync!.CommitSha, folder, stream);

                    return new SourceArchiveDto
                    {
                        FileName = $"{folder}-{sync.CommitSha[..7]}.zip",
                        Content = stream.ToArray(),
                    };

                }, logger, httpContextAccessor, nameof(Download));
        }

        // ---------------- Teslimler ----------------

        public async Task<SubmissionListDto> GetSubmissions(int taskId)
        {
            return await MethodExecutor.ExecuteAsync<SubmissionListDto>(
                async () =>
                {
                    var (task, project, userId, canManage) = await GetVisibleTask(taskId);
                    var source = await sourceRepository.GetSource(project.Id);
                    var submissions = await sourceRepository.GetSubmissions(task.Id);
                    var sync = await sourceRepository.GetSync(project.Id, userId);
                    var usernames = await userRepository.GetUsernames(submissions
                        .SelectMany(item => new[] { (int?)item.UserId, item.ReviewedById })
                        .OfType<int>()
                        .Distinct()
                        .ToList());

                    return new SubmissionListDto
                    {
                        HasSource = source is not null,
                        CanSubmit = source is not null && task.AssigneeId == userId && task.State != TaskState.Completed &&
                                    !submissions.Any(item => item.Status == SubmissionStatus.Pending) && !ProjectRules.IsClosed(project, DateTime.UtcNow),
                        CanReview = canManage,
                        IsSynced = sync is not null,
                        Items = submissions.Select(item => ToDto(item, usernames)).ToList(),
                    };

                }, logger, httpContextAccessor, nameof(GetSubmissions));
        }

        // Tarayıcı klasörün dosya özetlerini gönderir; sunucu üyenin senkronize sürümüyle karşılaştırıp yalnız değişenleri ister.
        public async Task<SubmissionPlanDto> Prepare(SubmissionPrepareDto dto)
        {
            return await MethodExecutor.ExecuteAsync<SubmissionPlanDto>(
                async () =>
                {
                    var context = await LoadSubmitContext(dto.TaskId);
                    var manifest = await FilterManifest(context, dto.Files);

                    return BuildPlan(context.BaseCommit, context.BaseShas, manifest, dto.Partial, NormalizeScopes(dto.Scopes));

                }, logger, httpContextAccessor, nameof(Prepare));
        }

        public async Task<SubmissionDto> Submit(int taskId, string? note, bool partial, List<string> scopes, List<SourceManifestEntry> files, List<SourceUploadFile> uploads)
        {
            return await MethodExecutor.ExecuteAsync<SubmissionDto>(
                async () =>
                {
                    var normalizedNote = SubmissionRules.NormalizeNote(note);
                    var context = await LoadSubmitContext(taskId);
                    var manifest = await FilterManifest(context, files);
                    var normalizedScopes = NormalizeScopes(scopes);
                    var plan = BuildPlan(context.BaseCommit, context.BaseShas, manifest, partial, normalizedScopes);
                    SubmissionRules.EnsureHasChanges(plan.Needed.Count + plan.Deleted.Count);

                    var contents = new Dictionary<string, byte[]>(StringComparer.Ordinal);
                    foreach (var upload in uploads.Where(upload => !SourceRules.IsAlwaysSkipped(upload.Path)))
                    {
                        SourceRules.EnsureFileSize(upload.Content.LongLength);
                        contents[SourceRules.NormalizePath(upload.Path)] = upload.Content;
                    }
                    SourceRules.EnsureTotalSize(contents.Values.Sum(content => content.LongLength));

                    var items = manifest.Select(entry =>
                    {
                        if (contents.TryGetValue(entry.Path, out var content))
                            return new SourceTreeItem { Path = entry.Path, Content = content };

                        SubmissionRules.EnsureKnownBlob(context.BaseShas.TryGetValue(entry.Path, out var baseSha) && baseSha == entry.Sha);
                        return new SourceTreeItem { Path = entry.Path, ExistingSha = entry.Sha };
                    }).ToList();

                    // Kısmi teslimde seçilmeyen dosyalar (gönderilen klasörlerden silinenler hariç) temel sürümdeki haliyle kalır.
                    if (partial)
                    {
                        var listed = manifest.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);
                        var deleted = plan.Deleted.ToHashSet(StringComparer.Ordinal);
                        items.AddRange(context.BaseShas
                            .Where(pair => !listed.Contains(pair.Key) && !deleted.Contains(pair.Key))
                            .Select(pair => new SourceTreeItem { Path = pair.Key, ExistingSha = pair.Value }));
                    }

                    var username = await Username(context.UserId);
                    var firstLine = normalizedNote.Split('\n')[0];
                    var commit = await sourceStore.CommitTree(context.Project.Id, $"refs/heads/task/{context.Task.Id}", [context.BaseCommit], items,
                        $"#{context.Task.Id} {firstLine}", username);

                    var submission = new TaskSubmission
                    {
                        TaskId = context.Task.Id,
                        ProjectId = context.Project.Id,
                        UserId = context.UserId,
                        BaseCommit = context.BaseCommit,
                        CommitSha = commit,
                        Note = normalizedNote,
                        Status = SubmissionStatus.Pending,
                        ChangedFiles = plan.Needed.Count + plan.Deleted.Count,
                        CreatedAt = DateTime.UtcNow,
                    };
                    await sourceRepository.AddSubmission(submission);

                    // Görev "Onay bekliyor" sütununa geçer.
                    var columns = await EnsureReviewColumn(context.Project.Id);
                    var reviewIndex = columns.FindIndex(column => column.IsReview);
                    await MoveTask(context.Task, columns[reviewIndex], ColumnRules.KindAt(reviewIndex, columns.Count), context.UserId);

                    await notificationService.Notify([context.Project.ManagerId], NotificationType.SubmissionCreated, context.Project, context.Task, context.UserId);
                    await notificationService.ProjectChanged(context.Project.Id);

                    return ToDto(submission, new Dictionary<int, string> { [context.UserId] = username });

                }, logger, httpContextAccessor, nameof(Submit));
        }

        // Bekleyen teslim güncel ana dala göre gösterilir (onaylanırsa ana dal tam bu hale gelir); kapananlar kendi temeline göre.
        public async Task<SubmissionDiffDto> GetDiff(int submissionId)
        {
            return await MethodExecutor.ExecuteAsync<SubmissionDiffDto>(
                async () =>
                {
                    var submission = SubmissionRules.RequireSubmission(await sourceRepository.GetSubmission(submissionId));
                    var (_, project, _, _) = await GetVisibleTask(submission.TaskId);

                    var from = submission.Status == SubmissionStatus.Pending
                        ? await sourceStore.MainHead(project.Id) ?? submission.BaseCommit
                        : submission.BaseCommit;

                    return await sourceStore.Diff(project.Id, from, submission.CommitSha, MaxPatchChars);

                }, logger, httpContextAccessor, nameof(GetDiff));
        }

        public async Task<SubmissionDto> Approve(int submissionId, string? note)
        {
            return await MethodExecutor.ExecuteAsync<SubmissionDto>(
                async () =>
                {
                    var (submission, task, project, userId) = await LoadReview(submissionId);
                    var reviewNote = SubmissionRules.NormalizeReviewNote(note, required: false);
                    var username = await Username(userId);

                    var head = await sourceStore.PromoteToMain(project.Id, submission.CommitSha, $"Approve #{task.Id}: {task.Title}", username);
                    await SaveHead(project.Id, head, userId);

                    submission.Status = SubmissionStatus.Approved;
                    submission.ReviewedById = userId;
                    submission.ReviewedAt = DateTime.UtcNow;
                    submission.ReviewNote = reviewNote;
                    await sourceRepository.UpdateSubmission(submission);

                    var columns = await columnRepository.GetByProject(project.Id);
                    await MoveTask(task, columns[^1], TaskState.Completed, userId);

                    await notificationService.Notify([submission.UserId], NotificationType.SubmissionApproved, project, task, userId);
                    await notificationService.ProjectChanged(project.Id);

                    return ToDto(submission, await userRepository.GetUsernames([submission.UserId, userId]));

                }, logger, httpContextAccessor, nameof(Approve));
        }

        public async Task<SubmissionDto> Reject(int submissionId, string? note)
        {
            return await MethodExecutor.ExecuteAsync<SubmissionDto>(
                async () =>
                {
                    var (submission, task, project, userId) = await LoadReview(submissionId);
                    var reviewNote = SubmissionRules.NormalizeReviewNote(note, required: true);

                    submission.Status = SubmissionStatus.Rejected;
                    submission.ReviewedById = userId;
                    submission.ReviewedAt = DateTime.UtcNow;
                    submission.ReviewNote = reviewNote;
                    await sourceRepository.UpdateSubmission(submission);

                    // Görev üyeye geri döner: ilk "devam ediyor" sütunu.
                    var columns = await columnRepository.GetByProject(project.Id);
                    var (column, state) = ColumnRules.Pick(columns, TaskState.InProgress);
                    await MoveTask(task, column, state, userId);

                    await notificationService.Notify([submission.UserId], NotificationType.SubmissionRejected, project, task, userId);
                    await notificationService.ProjectChanged(project.Id);

                    return ToDto(submission, await userRepository.GetUsernames([submission.UserId, userId]));

                }, logger, httpContextAccessor, nameof(Reject));
        }

        // ---------------- Yardımcılar ----------------

        private sealed record SubmitContext(
            Domain.Entities.Task Task, Project Project, int UserId, string BaseCommit, Dictionary<string, string> BaseShas);

        private async Task<SubmitContext> LoadSubmitContext(int taskId)
        {
            var (task, project, userId, _) = await GetVisibleTask(taskId);
            ProjectRules.EnsureOpen(project, DateTime.UtcNow);
            SubmissionRules.EnsureCanSubmit(task, userId);
            SubmissionRules.EnsureNoPending(await sourceRepository.HasPendingSubmission(task.Id));

            var source = await sourceRepository.GetSource(project.Id);
            SourceRules.EnsureSourceExists(source is null ? ProjectSourceState.Missing : ProjectSourceState.Ready);

            var sync = await sourceRepository.GetSync(project.Id, userId);
            SourceRules.EnsureSynced(sync?.CommitSha);

            var baseFiles = await sourceStore.ListFiles(project.Id, sync!.CommitSha);
            return new SubmitContext(task, project, userId, sync.CommitSha,
                baseFiles.ToDictionary(file => file.Path, file => file.Sha, StringComparer.Ordinal));
        }

        // Yollar temizlenir; temel sürümün .gitignore'una göre yok sayılanlar çıkarılır.
        private async Task<List<SourceManifestEntry>> FilterManifest(SubmitContext context, List<SourceManifestEntry> files)
        {
            var gitignore = await sourceStore.ReadText(context.Project.Id, context.BaseCommit, SourceRules.GitignoreName) ?? SourceRules.DefaultGitignore;
            List<Regex> patterns = SourceRules.ParseGitignore(gitignore);

            return files
                .Where(file => !SourceRules.IsAlwaysSkipped(file.Path))
                .Select(file => new SourceManifestEntry { Path = SourceRules.NormalizePath(file.Path), Sha = (file.Sha ?? string.Empty).Trim().ToLowerInvariant() })
                .Where(file => !SourceRules.IsAlwaysSkipped(file.Path))
                .Where(file => file.Path == SourceRules.GitignoreName || !SourceRules.IsIgnored(file.Path, patterns))
                .GroupBy(file => file.Path, StringComparer.Ordinal)
                .Select(group => group.Last())
                .ToList();
        }

        private static SubmissionPlanDto BuildPlan(string baseCommit, Dictionary<string, string> baseShas, List<SourceManifestEntry> manifest, bool partial, List<string> scopes)
        {
            var plan = new SubmissionPlanDto { BaseCommit = baseCommit };
            var present = new HashSet<string>(StringComparer.Ordinal);

            foreach (var entry in manifest)
            {
                present.Add(entry.Path);

                if (!baseShas.TryGetValue(entry.Path, out var baseSha))
                {
                    plan.Needed.Add(entry.Path);
                    plan.Added.Add(entry.Path);
                }
                else if (baseSha != entry.Sha)
                {
                    plan.Needed.Add(entry.Path);
                }
                else
                {
                    plan.Unchanged++;
                }
            }

            // Tam teslim: listede olmayan her dosya silinir. Kısmi: yalnız gönderilen klasörlerin içindekiler.
            plan.Deleted = baseShas.Keys
                .Where(path => !present.Contains(path) && (!partial || scopes.Any(scope => path.StartsWith(scope + "/", StringComparison.Ordinal))))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
            return plan;
        }

        private static List<string> NormalizeScopes(IEnumerable<string>? scopes)
        {
            return (scopes ?? [])
                .Where(scope => !string.IsNullOrWhiteSpace(scope))
                .Select(scope => SourceRules.NormalizePath(scope).TrimEnd('/'))
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

        private async Task<(TaskSubmission Submission, Domain.Entities.Task Task, Project Project, int UserId)> LoadReview(int submissionId)
        {
            var submission = SubmissionRules.RequireSubmission(await sourceRepository.GetSubmission(submissionId));
            var (task, project, userId, canManage) = await GetVisibleTask(submission.TaskId);
            ProjectAccessRules.EnsureCanManage(project, userId, canManage);
            ProjectRules.EnsureOpen(project, DateTime.UtcNow);
            SubmissionRules.EnsurePending(submission);

            return (submission, task, project, userId);
        }

        private async System.Threading.Tasks.Task MoveTask(Domain.Entities.Task task, ProjectColumn column, TaskState state, int userId)
        {
            var now = DateTime.UtcNow;
            task.CompletedAt = TaskRules.ResolveCompletedAt(task.State, state, task.CompletedAt, now);
            task.ColumnId = column.Id;
            task.State = state;
            task.UpdatedById = userId;
            task.UpdatedAt = now;

            await taskRepository.Update(task, null);
        }

        // Kaynağı olan projede "Onay bekliyor" sütunu tamamlandıdan hemen önce bulunur.
        private async Task<List<ProjectColumn>> EnsureReviewColumn(int projectId)
        {
            var columns = await columnRepository.GetByProject(projectId);
            if (columns.Any(column => column.IsReview))
                return columns;

            await columnRepository.Insert(new ProjectColumn
            {
                ProjectId = projectId,
                Name = ColumnRules.ReviewName(CultureInfo.CurrentUICulture),
                Order = Math.Max(columns.Count - 1, 0),
                IsReview = true,
            }, DateTime.UtcNow);

            return await columnRepository.GetByProject(projectId);
        }

        private async System.Threading.Tasks.Task SaveHead(int projectId, string commit, int userId)
        {
            var files = await sourceStore.ListFiles(projectId, commit);
            await sourceRepository.SaveSource(new ProjectSource
            {
                ProjectId = projectId,
                HeadCommit = commit,
                FileCount = files.Count,
                TotalBytes = files.Sum(file => file.Size),
                UpdatedAt = DateTime.UtcNow,
                UpdatedById = userId,
            });
        }

        private async Task<string> Username(int userId)
        {
            return (await userRepository.GetUsernames([userId])).GetValueOrDefault(userId, "user");
        }

        private static SubmissionDto ToDto(TaskSubmission submission, IReadOnlyDictionary<int, string> usernames) => new()
        {
            Id = submission.Id,
            TaskId = submission.TaskId,
            Username = usernames.GetValueOrDefault(submission.UserId, string.Empty),
            Note = submission.Note,
            Status = submission.Status,
            ChangedFiles = submission.ChangedFiles,
            CommitSha = submission.CommitSha,
            CreatedAt = submission.CreatedAt,
            ReviewedByUsername = submission.ReviewedById.HasValue ? usernames.GetValueOrDefault(submission.ReviewedById.Value) : null,
            ReviewedAt = submission.ReviewedAt,
            ReviewNote = submission.ReviewNote,
        };

        private async Task<SourceStatusDto> BuildStatus(Project project, int userId, bool canManage)
        {
            var source = await sourceRepository.GetSource(project.Id);
            var sync = await sourceRepository.GetSync(project.Id, userId);

            if (source is null)
                return new SourceStatusDto { HasSource = false, CanManage = canManage };

            var updatedBy = (await userRepository.GetUsernames([source.UpdatedById])).GetValueOrDefault(source.UpdatedById);

            return new SourceStatusDto
            {
                HasSource = true,
                CanManage = canManage,
                HeadCommit = source.HeadCommit,
                FileCount = source.FileCount,
                TotalBytes = source.TotalBytes,
                UpdatedAt = source.UpdatedAt,
                UpdatedByUsername = updatedBy,
                SyncedCommit = sync?.CommitSha,
                SyncedAt = sync?.SyncedAt,
                IsUpToDate = sync?.CommitSha == source.HeadCommit,
                Files = await sourceStore.ListFiles(project.Id, source.HeadCommit),
            };
        }

        // Zip ve klasör adı: dosya sisteminde sorun çıkarmayan karakterler.
        private static string SafeName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(name.Select(character => invalid.Contains(character) || character == ' ' ? '-' : character).ToArray()).Trim('-');
            return cleaned.Length == 0 ? "project" : cleaned;
        }

        private async Task<(Domain.Entities.Task Task, Project Project, int UserId, bool CanManage)> GetVisibleTask(int taskId)
        {
            var task = TaskAccessRules.RequireTask(await taskRepository.Get(taskId));
            var (project, userId, canManage) = await GetVisibleProject(task.ProjectId);

            return (task, project, userId, canManage);
        }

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
