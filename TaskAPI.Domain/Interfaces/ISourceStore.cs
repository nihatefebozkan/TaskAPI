using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    // Kaynak kod deposu kapısı. Uygulaması TaskAPI.SourceControl projesinde (LibGit2Sharp);
    // servisler git'i bilmez. İleride ayrı bir servise taşınırsa yalnız bu uygulama değişir.
    public interface ISourceStore
    {
        // Gelen dosyalar projenin tam hali kabul edilir: listede olmayan dosya yeni commit'te yoktur.
        Task<string> CommitSnapshot(int projectId, IReadOnlyList<SourceUploadFile> files, string message, string authorName);
        Task<List<SourceEntryDto>> ListFiles(int projectId, string commitSha);
        System.Threading.Tasks.Task WriteZip(int projectId, string commitSha, string rootFolder, Stream output);
        Task<string?> ReadText(int projectId, string commitSha, string path);
        // Verilen dala yeni commit: ağaç öğeleri mevcut blob ya da yeni içerikten kurulur.
        Task<string> CommitTree(int projectId, string branch, IReadOnlyList<string> parentShas, IReadOnlyList<SourceTreeItem> items, string message, string authorName);
        // Teslim commit'inin ağacı ana dala yeni commit olarak yazılır (birleştirme commit'i).
        Task<string> PromoteToMain(int projectId, string commitSha, string message, string authorName);
        Task<string?> MainHead(int projectId);
        Task<SubmissionDiffDto> Diff(int projectId, string fromSha, string toSha, int maxPatchChars);
    }
}
