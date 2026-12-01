using System.Threading.Channels;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Background
{
    // Webhook'tan gelen projeler bu sıraya girer; aynı proje sırada zaten varsa ikinci kez eklenmez.
    public class SourceSyncQueue : ISourceSyncQueue
    {
        private readonly Channel<int> channel = Channel.CreateUnbounded<int>();
        private readonly HashSet<int> pending = [];
        private readonly Lock gate = new();

        public void Enqueue(int projectId)
        {
            lock (gate)
            {
                if (!pending.Add(projectId))
                    return;
            }

            channel.Writer.TryWrite(projectId);
        }

        public async Task<int> Dequeue(CancellationToken cancellationToken)
        {
            var projectId = await channel.Reader.ReadAsync(cancellationToken);

            lock (gate)
                pending.Remove(projectId);

            return projectId;
        }

        public bool TryDequeue(out int projectId)
        {
            if (!channel.Reader.TryRead(out projectId))
                return false;

            lock (gate)
                pending.Remove(projectId);

            return true;
        }
    }

    // İki yol: webhook gelirse hemen, gelmezse belirli aralıkla (Sources:PollSeconds, varsayılan 120 sn) bütün bağlı depolar denetlenir.
    // ETag sayesinde değişmeyen depo için GitHub kotası harcanmaz.
    public class SourceSyncWorker(
        SourceSyncQueue queue,
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<SourceSyncWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var interval = TimeSpan.FromSeconds(Math.Max(30, configuration.GetValue("Sources:PollSeconds", 120)));
            var nextPoll = DateTime.UtcNow.AddSeconds(15);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var wait = nextPoll - DateTime.UtcNow;
                    if (wait > TimeSpan.Zero)
                    {
                        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                        timeout.CancelAfter(wait);

                        try
                        {
                            var projectId = await queue.Dequeue(timeout.Token);
                            await SyncOne(projectId, stoppingToken);
                            continue;
                        }
                        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                        {
                            // Bekleme süresi doldu: sıra yoklaması.
                        }
                    }

                    nextPoll = DateTime.UtcNow + interval;
                    await PollAll(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Source sync loop failed.");
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
            }
        }

        private async Task PollAll(CancellationToken stoppingToken)
        {
            List<int> projectIds;
            using (var scope = scopeFactory.CreateScope())
                projectIds = await scope.ServiceProvider.GetRequiredService<ISourceRepository>().GetConnectedProjectIds();

            foreach (var projectId in projectIds)
            {
                // Yoklama sürerken gelen webhook'lar bekletilmez.
                while (queue.TryDequeue(out var queued))
                    await SyncOne(queued, stoppingToken);

                await SyncOne(projectId, stoppingToken);
            }
        }

        private async Task SyncOne(int projectId, CancellationToken stoppingToken)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISourceSyncRunner>().Sync(projectId, throwOnError: false, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Source sync failed for project {ProjectId}.", projectId);
            }
        }
    }
}
