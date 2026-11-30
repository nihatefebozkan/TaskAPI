using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface ISourceService
    {
        Task<SourceStatusDto> GetStatus(int projectId);
        Task<SourceStatusDto> Upload(int projectId, List<SourceUploadFile> files);
        Task<SourceStatusDto> Sync(int projectId);
        Task<SourceArchiveDto> Download(int projectId);

        Task<SubmissionListDto> GetSubmissions(int taskId);
        Task<SubmissionPlanDto> Prepare(SubmissionPrepareDto dto);
        Task<SubmissionDto> Submit(int taskId, string? note, bool partial, List<string> scopes, List<SourceManifestEntry> files, List<SourceUploadFile> uploads);
        Task<SubmissionDiffDto> GetDiff(int submissionId);
        Task<SubmissionDto> Approve(int submissionId, string? note);
        Task<SubmissionDto> Reject(int submissionId, string? note);
    }
}
