using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskAPI.Core.Helpers;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SourceController(
        ISourceService sourceService,
        ISourceSyncRunner syncRunner,
        ISourceSyncQueue syncQueue,
        ILogger<SourceController> logger,
        IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("Status")]
        public async Task<IActionResult> Status(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.GetStatus(projectId)),
                logger, httpContextAccessor, nameof(Status));
        }

        // Proje açılınca: kullanıcının almadığı commit'ler.
        [HttpGet("Updates")]
        public async Task<IActionResult> Updates(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.GetUpdates(projectId)),
                logger, httpContextAccessor, nameof(Updates));
        }

        [HttpPost("Connect")]
        public async Task<IActionResult> Connect(SourceConnectDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.Connect(dto)),
                logger, httpContextAccessor, nameof(Connect));
        }

        [HttpPost("Disconnect")]
        public async Task<IActionResult> Disconnect(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.Disconnect(projectId)),
                logger, httpContextAccessor, nameof(Disconnect));
        }

        [HttpPost("Refresh")]
        public async Task<IActionResult> Refresh(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.Refresh(projectId)),
                logger, httpContextAccessor, nameof(Refresh));
        }

        // "Güncellemeyi aldım": kullanıcı için dalın şimdiki başı görüldü sayılır.
        [HttpPost("Acknowledge")]
        public async Task<IActionResult> Acknowledge(int projectId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.Acknowledge(projectId)),
                logger, httpContextAccessor, nameof(Acknowledge));
        }

        [HttpGet("File")]
        public async Task<IActionResult> File(int projectId, string path)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.GetFile(projectId, path)),
                logger, httpContextAccessor, nameof(File));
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

        [HttpGet("TaskCommits")]
        public async Task<IActionResult> TaskCommits(int taskId)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.GetTaskCommits(taskId)),
                logger, httpContextAccessor, nameof(TaskCommits));
        }

        // days: 7, 30, 90 ya da 0 (tümü).
        [HttpGet("Stats")]
        public async Task<IActionResult> Stats(int projectId, int days = 30)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.GetStats(projectId, days)),
                logger, httpContextAccessor, nameof(Stats));
        }

        [HttpPost("MapAuthor")]
        public async Task<IActionResult> MapAuthor(SourceAuthorMapDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await sourceService.MapAuthor(dto)),
                logger, httpContextAccessor, nameof(MapAuthor));
        }

        // GitHub → Settings → Webhooks: Payload URL bu adres, Content type application/json, Secret bağlantı ekranındaki sır.
        // İmza doğrulanır; senkron arka planda yapılır (GitHub 10 saniye bekler).
        [AllowAnonymous]
        [HttpPost("Webhook/{projectId:int}")]
        [RequestSizeLimit(5 * 1024 * 1024)]
        public async Task<IActionResult> Webhook(int projectId)
        {
            using var buffer = new MemoryStream();
            await Request.Body.CopyToAsync(buffer);
            var body = buffer.ToArray();
            var signature = Request.Headers["X-Hub-Signature-256"].ToString();

            if (!await syncRunner.VerifyWebhook(projectId, signature, body))
            {
                logger.LogWarning("Rejected source webhook for project {ProjectId}.", projectId);
                return Unauthorized();
            }

            var eventName = Request.Headers["X-GitHub-Event"].ToString();
            if (eventName == "ping")
                return Ok();

            if (eventName != "push")
                return NoContent();

            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;
                var gitRef = root.TryGetProperty("ref", out var value) ? value.GetString() : null;

                if (gitRef is not null && await syncRunner.IsTrackedBranch(projectId, gitRef))
                {
                    // Dal silme olayı push sayılmaz.
                    var deleted = root.TryGetProperty("deleted", out var deletedValue) && deletedValue.ValueKind == JsonValueKind.True;
                    if (!deleted)
                        await syncRunner.RecordPush(projectId, ReadPush(root));

                    syncQueue.Enqueue(projectId);
                }
            }
            catch (JsonException)
            {
                return BadRequest();
            }

            return Accepted();
        }

        // Push eden: GitHub hesabı (sender.login); adı ve e-postası pusher'dan.
        private static GitHubPushInfo ReadPush(JsonElement root)
        {
            static string? Text(JsonElement element, string name) =>
                element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

            var pusher = root.TryGetProperty("pusher", out var pusherElement) ? pusherElement : default;
            var sender = root.TryGetProperty("sender", out var senderElement) ? senderElement : default;
            var commits = root.TryGetProperty("commits", out var commitsElement) && commitsElement.ValueKind == JsonValueKind.Array
                ? commitsElement.EnumerateArray().Select(commit => Text(commit, "id")).OfType<string>().ToList()
                : [];

            return new GitHubPushInfo
            {
                PusherLogin = Text(sender, "login") ?? Text(pusher, "name"),
                PusherName = Text(pusher, "name") ?? Text(sender, "login") ?? "?",
                PusherEmail = Text(pusher, "email"),
                HeadSha = Text(root, "after") ?? string.Empty,
                Shas = commits,
            };
        }
    }
}
