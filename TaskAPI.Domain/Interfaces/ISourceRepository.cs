using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface ISourceRepository
    {
        Task<SourceConnection?> GetConnection(int projectId);
        Task<List<int>> GetConnectedProjectIds();
        System.Threading.Tasks.Task SaveConnection(SourceConnection connection);
        // Bağlantı, commit geçmişi ve kullanıcıların "aldım" kayıtları birlikte silinir.
        System.Threading.Tasks.Task DeleteConnection(int projectId);

        Task<HashSet<string>> GetKnownShas(int projectId, IEnumerable<string> shas);
        System.Threading.Tasks.Task AddCommits(IEnumerable<SourceCommit> commits);
        Task<List<SourceCommit>> GetRecentCommits(int projectId, int count);
        // Kullanıcının aldığı commit'ten sonra gelenler (aldığı commit bilinmiyorsa en yeniler).
        Task<(List<SourceCommit> Items, int Total)> GetCommitsAfter(int projectId, string? sha, int max);

        // İstatistik ve görev bağı için: en yeni commit'ler (dosyaları ve görev numaralarıyla).
        Task<List<SourceCommit>> GetCommitsWithDetails(int projectId, int max);
        Task<List<SourceCommit>> GetCommitsForTask(int projectId, int taskNumber);
        Task<List<SourcePush>> GetPushes(int projectId, int max);
        System.Threading.Tasks.Task AddPush(SourcePush push);

        Task<Dictionary<string, int>> GetAuthorLinks(int projectId);
        System.Threading.Tasks.Task SaveAuthorLink(int projectId, string authorKey, int? userId);

        Task<SourceSync?> GetSync(int projectId, int userId);
        System.Threading.Tasks.Task SaveSync(SourceSync sync);
    }
}
