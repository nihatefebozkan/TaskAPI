using Microsoft.EntityFrameworkCore;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Repositories
{
    public class SourceRepository(AppDbContext context) : ISourceRepository
    {
        public async Task<SourceConnection?> GetConnection(int projectId)
        {
            return await context.SourceConnections.AsNoTracking().FirstOrDefaultAsync(item => item.ProjectId == projectId);
        }

        // Silinmiş projelerin bağlantısı arka planda sorulmaz.
        public async Task<List<int>> GetConnectedProjectIds()
        {
            return await context.SourceConnections
                .AsNoTracking()
                .Where(item => context.Projects.Any(project => project.Id == item.ProjectId && project.DeletedAt == null))
                .Select(item => item.ProjectId)
                .ToListAsync();
        }

        public async System.Threading.Tasks.Task SaveConnection(SourceConnection connection)
        {
            var existing = await context.SourceConnections.FirstOrDefaultAsync(item => item.ProjectId == connection.ProjectId);

            if (existing is null)
                context.SourceConnections.Add(connection);
            else
                context.Entry(existing).CurrentValues.SetValues(connection);

            await context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task DeleteConnection(int projectId)
        {
            await context.SourceCommits.Where(item => item.ProjectId == projectId).ExecuteDeleteAsync();
            await context.SourcePushes.Where(item => item.ProjectId == projectId).ExecuteDeleteAsync();
            await context.SourceAuthorLinks.Where(item => item.ProjectId == projectId).ExecuteDeleteAsync();
            await context.SourceSyncs.Where(item => item.ProjectId == projectId).ExecuteDeleteAsync();
            await context.SourceConnections.Where(item => item.ProjectId == projectId).ExecuteDeleteAsync();
        }

        public async Task<HashSet<string>> GetKnownShas(int projectId, IEnumerable<string> shas)
        {
            var list = shas.Distinct().ToList();
            var known = await context.SourceCommits
                .AsNoTracking()
                .Where(item => item.ProjectId == projectId && list.Contains(item.Sha))
                .Select(item => item.Sha)
                .ToListAsync();

            return known.ToHashSet(StringComparer.Ordinal);
        }

        public async System.Threading.Tasks.Task AddCommits(IEnumerable<SourceCommit> commits)
        {
            context.SourceCommits.AddRange(commits);
            await context.SaveChangesAsync();
        }

        public async Task<List<SourceCommit>> GetRecentCommits(int projectId, int count)
        {
            return await context.SourceCommits
                .AsNoTracking()
                .Where(item => item.ProjectId == projectId)
                .OrderByDescending(item => item.CommittedAt)
                .ThenByDescending(item => item.Id)
                .Take(count)
                .ToListAsync();
        }

        public async Task<(List<SourceCommit> Items, int Total)> GetCommitsAfter(int projectId, string? sha, int max)
        {
            var commits = context.SourceCommits.AsNoTracking().Where(item => item.ProjectId == projectId);

            if (sha is not null)
            {
                var seen = await commits.Where(item => item.Sha == sha).Select(item => new { item.CommittedAt, item.Id }).FirstOrDefaultAsync();
                if (seen is not null)
                    commits = commits.Where(item => item.CommittedAt > seen.CommittedAt || (item.CommittedAt == seen.CommittedAt && item.Id > seen.Id));
            }

            var total = await commits.CountAsync();
            var items = await commits
                .OrderByDescending(item => item.CommittedAt)
                .ThenByDescending(item => item.Id)
                .Take(max)
                .ToListAsync();

            return (items, total);
        }

        public async Task<List<SourceCommit>> GetCommitsWithDetails(int projectId, int max)
        {
            return await context.SourceCommits
                .AsNoTracking()
                .AsSplitQuery()
                .Include(item => item.Files)
                .Include(item => item.TaskRefs)
                .Where(item => item.ProjectId == projectId)
                .OrderByDescending(item => item.CommittedAt)
                .ThenByDescending(item => item.Id)
                .Take(max)
                .ToListAsync();
        }

        public async Task<List<SourceCommit>> GetCommitsForTask(int projectId, int taskNumber)
        {
            return await context.SourceCommits
                .AsNoTracking()
                .Where(item => item.ProjectId == projectId && item.TaskRefs.Any(reference => reference.TaskNumber == taskNumber))
                .OrderByDescending(item => item.CommittedAt)
                .ThenByDescending(item => item.Id)
                .Take(100)
                .ToListAsync();
        }

        public async Task<List<SourcePush>> GetPushes(int projectId, int max)
        {
            return await context.SourcePushes
                .AsNoTracking()
                .Include(item => item.Commits)
                .Where(item => item.ProjectId == projectId)
                .OrderByDescending(item => item.PushedAt)
                .Take(max)
                .ToListAsync();
        }

        public async System.Threading.Tasks.Task AddPush(SourcePush push)
        {
            context.SourcePushes.Add(push);
            await context.SaveChangesAsync();
        }

        public async Task<Dictionary<string, int>> GetAuthorLinks(int projectId)
        {
            return await context.SourceAuthorLinks
                .AsNoTracking()
                .Where(item => item.ProjectId == projectId)
                .ToDictionaryAsync(item => item.AuthorKey, item => item.UserId);
        }

        public async System.Threading.Tasks.Task SaveAuthorLink(int projectId, string authorKey, int? userId)
        {
            var existing = await context.SourceAuthorLinks.FirstOrDefaultAsync(item => item.ProjectId == projectId && item.AuthorKey == authorKey);

            if (userId is null)
            {
                if (existing is not null)
                    context.SourceAuthorLinks.Remove(existing);
            }
            else if (existing is null)
            {
                context.SourceAuthorLinks.Add(new SourceAuthorLink { ProjectId = projectId, AuthorKey = authorKey, UserId = userId.Value });
            }
            else
            {
                existing.UserId = userId.Value;
            }

            await context.SaveChangesAsync();
        }

        public async Task<SourceSync?> GetSync(int projectId, int userId)
        {
            return await context.SourceSyncs.AsNoTracking()
                .FirstOrDefaultAsync(sync => sync.ProjectId == projectId && sync.UserId == userId);
        }

        public async System.Threading.Tasks.Task SaveSync(SourceSync sync)
        {
            var existing = await context.SourceSyncs
                .FirstOrDefaultAsync(item => item.ProjectId == sync.ProjectId && item.UserId == sync.UserId);

            if (existing is null)
                context.SourceSyncs.Add(sync);
            else
                context.Entry(existing).CurrentValues.SetValues(sync);

            await context.SaveChangesAsync();
        }
    }
}
