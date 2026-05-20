using DummyForge.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace DummyForge.Web.HostedServices;

public class HitLogRetentionService(IServiceScopeFactory scopes, ILogger<HitLogRetentionService> log) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);
    private static readonly TimeSpan Retention = TimeSpan.FromDays(7);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var cutoff = DateTime.UtcNow - Retention;
                var deleted = await db.HitLogs.Where(h => h.Timestamp < cutoff).ExecuteDeleteAsync(stoppingToken);
                if (deleted > 0)
                    log.LogInformation("Pruned {Count} hit logs older than {Cutoff}", deleted, cutoff);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogError(ex, "Hit log retention failed");
            }
            await Task.Delay(Interval, stoppingToken);
        }
    }
}
