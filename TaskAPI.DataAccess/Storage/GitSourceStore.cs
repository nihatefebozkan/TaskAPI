using System.Collections.Concurrent;
using System.IO.Compression;
using LibGit2Sharp;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Storage
{
    // ISourceStore'un git uygulaması (veri erişim katmanında, repository'ler gibi). Her proje için sunucuda çıplak (bare) bir depo: {root}/{projectId}.git
    // Çalışma klasörü yoktur; commit'ler doğrudan nesne veritabanına yazılır (eşzamanlı isteklerde güvenli).
    public class GitSourceStore(string rootPath) : ISourceStore
    {
        public const string MainBranch = "refs/heads/main";
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> Locks = new();

        private string RepoPath(int projectId) => Path.Combine(rootPath, $"{projectId}.git");

        private static SemaphoreSlim LockFor(int projectId) => Locks.GetOrAdd(projectId, _ => new SemaphoreSlim(1, 1));

        // Okumalar da aynı proje kilidini alır: Windows'ta bir okuma ref dosyasını açık tutarken
        // yazma "main.lock -> main" yeniden adlandırmasını yapamıyor ("Erişim engellendi").
        private static async Task<T> Locked<T>(int projectId, Func<T> action)
        {
            var gate = LockFor(projectId);
            await gate.WaitAsync();

            try
            {
                return action();
            }
            finally
            {
                gate.Release();
            }
        }

        // Dal güncellemesi: virüs tarayıcı ya da dizin indeksleyici dosyayı kısa süre tutarsa birkaç kez yeniden dener.
        private static void SetBranch(Repository repo, string branch, ObjectId target)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    repo.Refs.Add(branch, target, allowOverwrite: true);
                    return;
                }
                catch (LibGit2SharpException) when (attempt < 5)
                {
                    Thread.Sleep(100 * attempt);
                }
            }
        }

        public async Task<string> CommitSnapshot(int projectId, IReadOnlyList<SourceUploadFile> files, string message, string authorName)
        {
            var gate = LockFor(projectId);
            await gate.WaitAsync();

            try
            {
                var path = RepoPath(projectId);
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(rootPath);
                    Repository.Init(path, isBare: true);
                }

                using var repo = new Repository(path);
                var definition = new TreeDefinition();

                foreach (var file in files)
                {
                    using var stream = new MemoryStream(file.Content);
                    var blob = repo.ObjectDatabase.CreateBlob(stream);
                    definition.Add(file.Path, blob, Mode.NonExecutableFile);
                }

                var tree = repo.ObjectDatabase.CreateTree(definition);
                var signature = new Signature(authorName, $"{authorName}@taskapi.local", DateTimeOffset.UtcNow);
                var parent = repo.Refs[MainBranch]?.ResolveToDirectReference()?.Target as Commit;
                var parents = parent is null ? Array.Empty<Commit>() : new[] { parent };

                var commit = repo.ObjectDatabase.CreateCommit(signature, signature, message, tree, parents, prettifyMessage: false);

                SetBranch(repo, MainBranch, commit.Id);
                if (repo.Refs.Head?.TargetIdentifier != MainBranch)
                    repo.Refs.UpdateTarget("HEAD", MainBranch);

                return commit.Sha;
            }
            finally
            {
                gate.Release();
            }
        }

        public Task<List<SourceEntryDto>> ListFiles(int projectId, string commitSha) => Locked(projectId, () =>
        {
            using var repo = new Repository(RepoPath(projectId));
            var commit = repo.Lookup<Commit>(commitSha) ?? throw new InvalidOperationException("Commit not found.");
            var entries = new List<SourceEntryDto>();

            Walk(commit.Tree, string.Empty, (entryPath, blob) =>
                entries.Add(new SourceEntryDto { Path = entryPath, Size = blob.Size, Sha = blob.Sha }));

            return entries.OrderBy(entry => entry.Path, StringComparer.Ordinal).ToList();
        });

        public Task WriteZip(int projectId, string commitSha, string rootFolder, Stream output) => Locked(projectId, () =>
        {
            using var repo = new Repository(RepoPath(projectId));
            var commit = repo.Lookup<Commit>(commitSha) ?? throw new InvalidOperationException("Commit not found.");

            using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
            Walk(commit.Tree, string.Empty, (entryPath, blob) =>
            {
                var entry = archive.CreateEntry($"{rootFolder}/{entryPath}", CompressionLevel.Optimal);
                using var target = entry.Open();
                using var source = blob.GetContentStream();
                source.CopyTo(target);
            });

            return true;
        });

        public Task<string?> ReadText(int projectId, string commitSha, string path) => Locked(projectId, () =>
        {
            using var repo = new Repository(RepoPath(projectId));
            var commit = repo.Lookup<Commit>(commitSha);
            var blob = commit?[path]?.Target as Blob;

            return blob?.GetContentText();
        });

        public async Task<string> CommitTree(int projectId, string branch, IReadOnlyList<string> parentShas, IReadOnlyList<SourceTreeItem> items, string message, string authorName)
        {
            var gate = LockFor(projectId);
            await gate.WaitAsync();

            try
            {
                using var repo = new Repository(RepoPath(projectId));
                var definition = new TreeDefinition();

                foreach (var item in items)
                {
                    Blob blob;
                    if (item.Content is not null)
                    {
                        using var stream = new MemoryStream(item.Content);
                        blob = repo.ObjectDatabase.CreateBlob(stream);
                    }
                    else
                    {
                        blob = repo.Lookup<Blob>(item.ExistingSha) ?? throw new InvalidOperationException($"Blob not found: {item.Path}");
                    }

                    definition.Add(item.Path, blob, Mode.NonExecutableFile);
                }

                var tree = repo.ObjectDatabase.CreateTree(definition);
                var parents = parentShas.Select(sha => repo.Lookup<Commit>(sha) ?? throw new InvalidOperationException("Parent commit not found.")).ToList();
                var signature = new Signature(authorName, $"{authorName}@taskapi.local", DateTimeOffset.UtcNow);
                var commit = repo.ObjectDatabase.CreateCommit(signature, signature, message, tree, parents, prettifyMessage: false);

                SetBranch(repo, branch, commit.Id);
                return commit.Sha;
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<string> PromoteToMain(int projectId, string commitSha, string message, string authorName)
        {
            var gate = LockFor(projectId);
            await gate.WaitAsync();

            try
            {
                using var repo = new Repository(RepoPath(projectId));
                var source = repo.Lookup<Commit>(commitSha) ?? throw new InvalidOperationException("Commit not found.");
                var main = repo.Refs[MainBranch]?.ResolveToDirectReference()?.Target as Commit;
                var parents = main is null ? new[] { source } : new[] { main, source };
                var signature = new Signature(authorName, $"{authorName}@taskapi.local", DateTimeOffset.UtcNow);
                var commit = repo.ObjectDatabase.CreateCommit(signature, signature, message, source.Tree, parents, prettifyMessage: false);

                SetBranch(repo, MainBranch, commit.Id);
                return commit.Sha;
            }
            finally
            {
                gate.Release();
            }
        }

        public Task<string?> MainHead(int projectId) => Locked(projectId, () =>
        {
            if (!Directory.Exists(RepoPath(projectId)))
                return null;

            using var repo = new Repository(RepoPath(projectId));
            return (repo.Refs[MainBranch]?.ResolveToDirectReference()?.Target as Commit)?.Sha;
        });

        public Task<SubmissionDiffDto> Diff(int projectId, string fromSha, string toSha, int maxPatchChars) => Locked(projectId, () =>
        {
            using var repo = new Repository(RepoPath(projectId));
            var from = repo.Lookup<Commit>(fromSha) ?? throw new InvalidOperationException("Commit not found.");
            var to = repo.Lookup<Commit>(toSha) ?? throw new InvalidOperationException("Commit not found.");
            var patch = repo.Diff.Compare<Patch>(from.Tree, to.Tree, new CompareOptions { ContextLines = 3 });

            var result = new SubmissionDiffDto
            {
                Files = patch.Select(change => new DiffFileDto
                {
                    Path = change.Path,
                    OldPath = change.OldPath != change.Path ? change.OldPath : null,
                    Status = change.Status.ToString(),
                    Additions = change.LinesAdded,
                    Deletions = change.LinesDeleted,
                    IsBinary = change.IsBinaryComparison,
                }).ToList(),
            };

            var content = patch.Content;
            result.Truncated = content.Length > maxPatchChars;
            result.Patch = result.Truncated ? content[..maxPatchChars] : content;

            return result;
        });

        private static void Walk(Tree tree, string prefix, Action<string, Blob> onBlob)
        {
            foreach (var entry in tree)
            {
                var entryPath = prefix.Length == 0 ? entry.Name : $"{prefix}/{entry.Name}";

                if (entry.TargetType == TreeEntryTargetType.Tree)
                    Walk((Tree)entry.Target, entryPath, onBlob);
                else if (entry.TargetType == TreeEntryTargetType.Blob)
                    onBlob(entryPath, (Blob)entry.Target);
            }
        }
    }
}
