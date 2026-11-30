using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SourceController(ISourceService sourceService, ILogger<SourceController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        private const long RequestLimit = SourceRules.MaxTotalBytes + 10L * 1024 * 1024;

        [HttpGet("Status")]
        public async Task<IActionResult> Status(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.GetStatus(projectId)),
                logger, httpContextAccessor, nameof(Status));
        }

        // Klasörün dosyaları form-data "files" olarak; her dosyanın adı göreli yoludur (ör. "TaskAPI/src/a.ts").
        [HttpPost("Upload")]
        [RequestSizeLimit(RequestLimit)]
        [RequestFormLimits(MultipartBodyLengthLimit = RequestLimit, ValueCountLimit = 50000)]
        public async Task<IActionResult> Upload(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var form = await Request.ReadFormAsync();
                    var files = new List<SourceUploadFile>();

                    foreach (var file in form.Files)
                    {
                        // node_modules, .git, bin, obj... belleğe hiç okunmaz.
                        if (SourceRules.IsAlwaysSkipped(file.FileName))
                            continue;

                        SourceRules.EnsureFileSize(file.Length);

                        using var stream = new MemoryStream();
                        await file.CopyToAsync(stream);
                        files.Add(new SourceUploadFile { Path = file.FileName, Content = stream.ToArray() });
                    }

                    return Ok(await sourceService.Upload(projectId, files));

                }, logger, httpContextAccessor, nameof(Upload));
        }

        [HttpPost("Sync")]
        public async Task<IActionResult> Sync(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.Sync(projectId)),
                logger, httpContextAccessor, nameof(Sync));
        }

        [HttpGet("Download")]
        public async Task<IActionResult> Download(int projectId)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var archive = await sourceService.Download(projectId);
                    return File(archive.Content, "application/zip", archive.FileName);

                }, logger, httpContextAccessor, nameof(Download));
        }

        [HttpGet("Submissions")]
        public async Task<IActionResult> Submissions(int taskId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.GetSubmissions(taskId)),
                logger, httpContextAccessor, nameof(Submissions));
        }

        [HttpPost("PrepareSubmission")]
        [RequestSizeLimit(20L * 1024 * 1024)]
        public async Task<IActionResult> PrepareSubmission(SubmissionPrepareDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.Prepare(dto)),
                logger, httpContextAccessor, nameof(PrepareSubmission));
        }

        // Form-data: "note", "partial" (true/false), "scopes" (JSON: ["klasör"]), "manifest" (JSON: [{path, sha}]), "files" (yalnız değişenler; adı göreli yol).
        [HttpPost("Submit")]
        [RequestSizeLimit(RequestLimit)]
        [RequestFormLimits(MultipartBodyLengthLimit = RequestLimit, ValueCountLimit = 50000, ValueLengthLimit = 20 * 1024 * 1024)]
        public async Task<IActionResult> Submit(int taskId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () =>
                {
                    var form = await Request.ReadFormAsync();
                    var manifest = System.Text.Json.JsonSerializer.Deserialize<List<SourceManifestEntry>>(
                        form["manifest"].ToString(),
                        new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
                    var uploads = new List<SourceUploadFile>();

                    foreach (var file in form.Files)
                    {
                        // node_modules, .git, bin, obj... belleğe hiç okunmaz.
                        if (SourceRules.IsAlwaysSkipped(file.FileName))
                            continue;

                        SourceRules.EnsureFileSize(file.Length);

                        using var stream = new MemoryStream();
                        await file.CopyToAsync(stream);
                        uploads.Add(new SourceUploadFile { Path = file.FileName, Content = stream.ToArray() });
                    }

                    var partial = string.Equals(form["partial"].ToString(), "true", StringComparison.OrdinalIgnoreCase);
                    var scopes = System.Text.Json.JsonSerializer.Deserialize<List<string>>(
                        string.IsNullOrWhiteSpace(form["scopes"].ToString()) ? "[]" : form["scopes"].ToString()) ?? [];
                    return Ok(await sourceService.Submit(taskId, form["note"].ToString(), partial, scopes, manifest, uploads));

                }, logger, httpContextAccessor, nameof(Submit));
        }

        [HttpGet("Diff")]
        public async Task<IActionResult> Diff(int submissionId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.GetDiff(submissionId)),
                logger, httpContextAccessor, nameof(Diff));
        }

        [HttpPost("Approve")]
        public async Task<IActionResult> Approve(int submissionId, string? note)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.Approve(submissionId, note)),
                logger, httpContextAccessor, nameof(Approve));
        }

        [HttpPost("Reject")]
        public async Task<IActionResult> Reject(int submissionId, string? note)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.Reject(submissionId, note)),
                logger, httpContextAccessor, nameof(Reject));
        }
    }
}
