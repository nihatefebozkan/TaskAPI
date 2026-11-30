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
    public class AttachmentController(IAttachmentService attachmentService, ILogger<AttachmentController> logger, IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        // Form isteği gövdesinde dosyanın yanında küçük alanlar için pay bırakılır.
        private const long RequestLimit = AttachmentRules.MaxFileBytes + 1024 * 1024;

        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll(int taskId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await attachmentService.GetAll(taskId)),
                logger, httpContextAccessor, nameof(GetAll));
        }

        // Form-data: "file" (tek dosya, her uzantı, en fazla 25 MB).
        [HttpPost("Upload")]
        [RequestSizeLimit(RequestLimit)]
        [RequestFormLimits(MultipartBodyLengthLimit = RequestLimit)]
        public async Task<IActionResult> Upload(int taskId, IFormFile file)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    AttachmentRules.EnsureSize(file?.Length ?? 0);

                    await using var stream = file!.OpenReadStream();

                    return Ok(await attachmentService.Upload(taskId, file.FileName, file.ContentType, file.Length, stream));

                }, logger, httpContextAccessor, nameof(Upload));
        }

        // Her zaman indirme olarak gönderilir (tarayıcıda çalıştırılmaz).
        [HttpGet("Download")]
        public async Task<IActionResult> Download(int id)
        {
            return await MethodExecutor.ExecuteAsync<IActionResult>(
                async () =>
                {
                    var attachment = await attachmentService.Download(id);
                    Response.Headers.XContentTypeOptions = "nosniff";

                    return File(attachment.Content, "application/octet-stream", attachment.FileName);

                }, logger, httpContextAccessor, nameof(Download));
        }

        [HttpDelete("Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await attachmentService.Delete(id)),
                logger, httpContextAccessor, nameof(Delete));
        }
    }
}
