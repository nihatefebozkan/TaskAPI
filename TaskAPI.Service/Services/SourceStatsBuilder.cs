using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Service.Services
{
    // Kod katkısı istatistiği: commit'ler yazarlarına (TaskAPI kullanıcısı ya da tanınmayan yazar) göre toplanır.
    // Veritabanı ve HTTP bilmez; bütün girdiler dışarıdan verilir (test edilebilir).
    public sealed class SourceStatsInput
    {
        public required List<SourceCommit> Commits { get; init; }
        public required List<SourcePush> Pushes { get; init; }
        public required Dictionary<string, int> AuthorLinks { get; init; }
        public required Dictionary<string, int> GitHubLogins { get; init; }
        // Proje yöneticisi + üyeler.
        public required HashSet<int> MemberIds { get; init; }
        public required Dictionary<int, string> Usernames { get; init; }
        public required Dictionary<int, string?> UserGitHubLogins { get; init; }
        public required int CurrentUserId { get; init; }
        public required bool CanManage { get; init; }
        public required int Days { get; init; }
        public required DateTime Now { get; init; }
        public required TimeZoneInfo TimeZone { get; init; }
        public required string RepositoryUrl { get; init; }
    }

    public static class SourceStatsBuilder
    {
        private const int TopFolderCount = 3;
        private const int HeatmapFolderCount = 8;
        private const int MaxWeeks = 26;

        public static string UserKey(int userId) => "u:" + userId;

        // Yöneticinin elle eşleştirmesi önce gelir; yoksa GitHub kullanıcı adı profildeki adla eşleşir.
        public static int? Resolve(string authorKey, string? login, SourceStatsInput input)
        {
            if (input.AuthorLinks.TryGetValue(authorKey, out var linked))
                return linked;

            return login is not null && input.GitHubLogins.TryGetValue(login.ToLowerInvariant(), out var userId) ? userId : null;
        }

        public static (SourceStatsDto Stats, HashSet<int> TaskNumbers) Build(SourceStatsInput input)
        {
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(input.Now, input.TimeZone);
            var since = input.Days > 0 ? ToUtc(localNow.Date.AddDays(-(input.Days - 1)), input.TimeZone) : (DateTime?)null;

            var authored = input.Commits
                .Where(commit => !commit.IsMerge)
                .Select(commit =>
                {
                    var key = SourceRules.AuthorKey(commit.AuthorLogin, commit.AuthorEmail, commit.AuthorName);
                    var userId = Resolve(key, commit.AuthorLogin, input);
                    return (Commit: commit, AuthorKey: key, UserId: userId, Key: userId is int id ? UserKey(id) : key);
                })
                .ToList();

            var inPeriod = authored.Where(item => since is null || item.Commit.CommittedAt >= since).ToList();
            var taskNumbers = new HashSet<int>();

            var stats = new SourceStatsDto
            {
                IsConnected = true,
                CanManage = input.CanManage,
                HasWebhookPushes = input.Pushes.Count > 0,
                Days = input.Days,
                TotalCommits = inPeriod.Count,
                TotalAdditions = inPeriod.Sum(item => Lines(item.Commit).Additions),
                TotalDeletions = inPeriod.Sum(item => Lines(item.Commit).Deletions),
                ActiveContributors = inPeriod.Select(item => item.Key).Distinct().Count(),
            };

            stats.Bucket = input.Days is > 0 and <= 31 ? "day" : "week";
            stats.Activity = BuildActivity(inPeriod.Select(item => (item.Commit.CommittedAt, item.Key)).ToList(), input, localNow, stats.Bucket);

            // Katkıcılar: yöneticide bütün üyeler (commit'i olmasa da) + commit'i olan eski üyeler; üyede yalnız kendisi.
            var keys = new HashSet<string>(input.MemberIds.Select(UserKey));
            foreach (var item in inPeriod.Where(item => item.UserId is not null))
                keys.Add(item.Key);

            var contributors = new List<SourceContributorDto>();
            foreach (var key in keys)
            {
                var userId = int.Parse(key[2..]);
                if (!input.CanManage && userId != input.CurrentUserId)
                    continue;

                var mine = inPeriod.Where(item => item.Key == key).Select(item => item.Commit).ToList();
                var contributor = new SourceContributorDto
                {
                    Key = key,
                    UserId = userId,
                    DisplayName = input.Usernames.GetValueOrDefault(userId) ?? "#" + userId,
                    GitHubLogin = input.UserGitHubLogins.GetValueOrDefault(userId),
                    IsMember = input.MemberIds.Contains(userId),
                    IsMe = userId == input.CurrentUserId,
                    Commits = mine.Count,
                    Additions = mine.Sum(commit => Lines(commit).Additions),
                    Deletions = mine.Sum(commit => Lines(commit).Deletions),
                    ActiveDays = mine.Select(commit => TimeZoneInfo.ConvertTimeFromUtc(commit.CommittedAt, input.TimeZone).Date).Distinct().Count(),
                    LinkedTasks = mine.SelectMany(commit => commit.TaskRefs.Select(reference => reference.TaskNumber)).Distinct().Count(),
                    UnlinkedCommits = mine.Count(commit => commit.TaskRefs.Count == 0),
                    TopFolders = TopFolders(mine),
                    Last = LastActivity(userId, authored.Where(item => item.UserId == userId).Select(item => item.Commit).ToList(), input),
                };

                if (contributor.Last is not null)
                    taskNumbers.UnionWith(contributor.Last.Tasks.Select(task => task.Number));

                contributors.Add(contributor);
            }

            // Sıralama: commit sayısı, eşitse satır değişikliği.
            var ordered = contributors
                .OrderByDescending(item => item.Commits)
                .ThenByDescending(item => item.Additions + item.Deletions)
                .ThenBy(item => item.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            for (var index = 0; index < ordered.Count; index++)
                ordered[index].Rank = input.CanManage && ordered[index].Commits > 0 ? index + 1 : 0;

            stats.Contributors = ordered;

            if (input.CanManage)
            {
                stats.Folders = Heatmap(inPeriod.Select(item => (item.Commit, item.Key)).ToList());
                stats.UnmatchedAuthors = authored
                    .Where(item => item.UserId is null)
                    .GroupBy(item => item.AuthorKey)
                    .Select(group =>
                    {
                        var latest = group.OrderByDescending(item => item.Commit.CommittedAt).First().Commit;
                        return new SourceUnmatchedAuthorDto
                        {
                            Key = group.Key,
                            Name = latest.AuthorName,
                            Login = latest.AuthorLogin,
                            Email = latest.AuthorEmail,
                            Commits = group.Count(),
                            LastAt = latest.CommittedAt,
                        };
                    })
                    .OrderByDescending(item => item.LastAt)
                    .ToList();
            }

            return (stats, taskNumbers);
        }

        // Satır sayısı: otomatik üretilen dosyalar hariç. Dosya listesi yoksa (çok büyük commit) GitHub'ın toplamı kullanılır.
        private static (int Additions, int Deletions) Lines(SourceCommit commit)
        {
            if (commit.Files.Count == 0)
                return (commit.Additions, commit.Deletions);

            var files = commit.Files.Where(file => !SourceRules.IsGenerated(file.Path)).ToList();
            return (files.Sum(file => file.Additions), files.Sum(file => file.Deletions));
        }

        private static List<SourceFolderShareDto> TopFolders(List<SourceCommit> commits)
        {
            var changes = FolderChanges(commits);
            var total = changes.Values.Sum();
            if (total == 0)
                return [];

            return changes
                .OrderByDescending(pair => pair.Value)
                .Take(TopFolderCount)
                .Select(pair => new SourceFolderShareDto { Path = pair.Key, Changes = pair.Value, Share = (int)Math.Round(pair.Value * 100.0 / total) })
                .ToList();
        }

        private static Dictionary<string, int> FolderChanges(IEnumerable<SourceCommit> commits)
        {
            var changes = new Dictionary<string, int>();

            foreach (var file in commits.SelectMany(commit => commit.Files).Where(file => !SourceRules.IsGenerated(file.Path)))
            {
                var folder = SourceRules.FolderOf(file.Path);
                // Yalnız yeniden adlandırılan dosya (0 satır) de bir iş sayılır.
                changes[folder] = changes.GetValueOrDefault(folder) + Math.Max(1, file.Additions + file.Deletions);
            }

            return changes;
        }

        private static List<SourceFolderStatsDto> Heatmap(List<(SourceCommit Commit, string Key)> items)
        {
            var byFolder = new Dictionary<string, SourceFolderStatsDto>();

            foreach (var (commit, key) in items)
            {
                foreach (var (folder, count) in FolderChanges([commit]))
                {
                    if (!byFolder.TryGetValue(folder, out var stats))
                        byFolder[folder] = stats = new SourceFolderStatsDto { Path = folder };

                    stats.Total += count;
                    stats.ByContributor[key] = stats.ByContributor.GetValueOrDefault(key) + count;
                }
            }

            return byFolder.Values.OrderByDescending(item => item.Total).Take(HeatmapFolderCount).ToList();
        }

        // Webhook'tan push kaydı varsa en son push (gerçek an); yoksa en son commit.
        private static SourceLastActivityDto? LastActivity(int userId, List<SourceCommit> commits, SourceStatsInput input)
        {
            var bySha = input.Commits.ToDictionary(commit => commit.Sha, StringComparer.Ordinal);
            var push = input.Pushes
                .Where(item => Resolve(SourceRules.AuthorKey(item.PusherLogin, item.PusherEmail, item.PusherName), item.PusherLogin, input) == userId)
                .OrderByDescending(item => item.PushedAt)
                .FirstOrDefault();

            if (push is not null)
            {
                var pushed = push.Commits.Select(item => bySha.GetValueOrDefault(item.Sha)).OfType<SourceCommit>().ToList();
                var head = bySha.GetValueOrDefault(push.HeadSha) ?? pushed.OrderByDescending(commit => commit.CommittedAt).FirstOrDefault();

                return new SourceLastActivityDto
                {
                    At = push.PushedAt,
                    IsPush = true,
                    Sha = push.HeadSha,
                    Message = head is null ? string.Empty : SourceRules.Title(head.Message),
                    Url = $"{input.RepositoryUrl}/commit/{push.HeadSha}",
                    CommitCount = Math.Max(push.Commits.Count, 1),
                    Tasks = Refs(pushed.Count > 0 ? pushed : head is null ? [] : [head]),
                };
            }

            var latest = commits.OrderByDescending(commit => commit.CommittedAt).FirstOrDefault();
            if (latest is null)
                return null;

            return new SourceLastActivityDto
            {
                At = latest.CommittedAt,
                IsPush = false,
                Sha = latest.Sha,
                Message = SourceRules.Title(latest.Message),
                Url = $"{input.RepositoryUrl}/commit/{latest.Sha}",
                CommitCount = 1,
                Tasks = Refs([latest]),
            };
        }

        private static List<SourceTaskRefDto> Refs(IEnumerable<SourceCommit> commits) =>
            commits.SelectMany(commit => commit.TaskRefs.Select(reference => reference.TaskNumber))
                .Distinct()
                .OrderBy(number => number)
                .Select(number => new SourceTaskRefDto { Number = number })
                .ToList();

        private static List<SourceActivityBucketDto> BuildActivity(List<(DateTime At, string Key)> items, SourceStatsInput input, DateTime localNow, string bucket)
        {
            var today = localNow.Date;
            List<DateTime> starts;

            if (bucket == "day")
            {
                starts = Enumerable.Range(0, input.Days).Select(offset => today.AddDays(offset - input.Days + 1)).ToList();
            }
            else
            {
                var thisWeek = WeekStart(today);
                var firstWeek = items.Count == 0 ? thisWeek : WeekStart(items.Min(item => TimeZoneInfo.ConvertTimeFromUtc(item.At, input.TimeZone)).Date);
                var weeks = Math.Clamp((int)((thisWeek - firstWeek).TotalDays / 7) + 1, 1, MaxWeeks);
                starts = Enumerable.Range(0, weeks).Select(offset => thisWeek.AddDays(7 * (offset - weeks + 1))).ToList();
            }

            var buckets = starts.Select(start => (Start: start, Dto: new SourceActivityBucketDto { Start = start.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) })).ToList();

            foreach (var (at, key) in items)
            {
                var local = TimeZoneInfo.ConvertTimeFromUtc(at, input.TimeZone).Date;
                var start = bucket == "day" ? local : WeekStart(local);
                var target = buckets.FirstOrDefault(item => item.Start == start).Dto;
                if (target is null)
                    continue;

                target.Total++;
                if (input.CanManage)
                    target.Counts[key] = target.Counts.GetValueOrDefault(key) + 1;
            }

            return buckets.Select(item => item.Dto).ToList();
        }

        private static DateTime WeekStart(DateTime date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        private static DateTime ToUtc(DateTime local, TimeZoneInfo zone) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), zone);
    }
}
