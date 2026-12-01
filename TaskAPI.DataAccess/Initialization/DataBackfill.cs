using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Rules.Business;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;

namespace TaskAPI.DataAccess.Initialization
{
    // Açılışta bir kez gereken veri tamamlamaları. Her çalıştırmada güvenlidir: yapılacak iş yoksa hiçbir şey değişmez.
    public class DataBackfill(AppDbContext context, ILogger<DataBackfill> logger)
    {
        public void Run()
        {
            NumberTasks();
            ParseCommitReferences();
        }

        // Numarası olmayan (0) görevler proje içinde oluşturulma sırasıyla, var olan en büyük numaradan sonra numaralanır.
        // Silinmiş görevler de numara alır; geri alınınca kendi numarasıyla döner. Sayaç da en büyük numaranın bir fazlasına çekilir.
        private void NumberTasks()
        {
            var numbered = context.Database.ExecuteSqlRaw(@"
WITH pending AS (
    SELECT t.Id,
           ROW_NUMBER() OVER (PARTITION BY t.ProjectId ORDER BY t.CreatedAt, t.Id)
             + ISNULL((SELECT MAX(x.Number) FROM Tasks x WHERE x.ProjectId = t.ProjectId), 0) AS NewNumber
    FROM Tasks t
    WHERE t.Number = 0
)
UPDATE t SET t.Number = pending.NewNumber
FROM Tasks t JOIN pending ON pending.Id = t.Id;");

            context.Database.ExecuteSqlRaw(@"
UPDATE p SET p.NextTaskNumber = m.MaxNumber + 1
FROM Projects p
CROSS APPLY (SELECT ISNULL(MAX(t.Number), 0) AS MaxNumber FROM Tasks t WHERE t.ProjectId = p.Id) m
WHERE p.NextTaskNumber <= m.MaxNumber;");

            if (numbered > 0)
                logger.LogInformation("{Count} tasks received project numbers.", numbered);
        }

        // Görev bağı eklenmeden önce alınmış commit'lerin mesajları bir kez okunur.
        private void ParseCommitReferences()
        {
            var commits = context.SourceCommits.Where(commit => !commit.RefsParsed).ToList();
            if (commits.Count == 0)
                return;

            foreach (var commit in commits)
            {
                foreach (var number in TaskRules.FindTaskNumbers(commit.Message))
                    context.SourceCommitTasks.Add(new SourceCommitTask { CommitId = commit.Id, ProjectId = commit.ProjectId, TaskNumber = number });

                commit.RefsParsed = true;
            }

            context.SaveChanges();
            logger.LogInformation("Task references read from {Count} commits.", commits.Count);
        }
    }
}
