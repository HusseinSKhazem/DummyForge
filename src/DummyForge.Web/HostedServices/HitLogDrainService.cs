using DummyForge.Web.Data;
using DummyForge.Web.Data.Entities;
using DummyForge.Web.Services;

namespace DummyForge.Web.HostedServices;

public class HitLogDrainService(IHitLogger logger, IServiceScopeFactory scopes, ILogger<HitLogDrainService> log) : BackgroundService
{
    private const int BatchSize = 100;
    private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var buffer = new List<HitLog>(BatchSize);
        var reader = logger.Reader;
        var nextFlush = DateTime.UtcNow + FlushInterval;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var timeout = nextFlush - DateTime.UtcNow;
                if (timeout <= TimeSpan.Zero) timeout = TimeSpan.FromMilliseconds(50);
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                cts.CancelAfter(timeout);

                try
                {
                    while (await reader.WaitToReadAsync(cts.Token))
                    {
                        while (reader.TryRead(out var entry))
                        {
                            buffer.Add(entry);
                            if (buffer.Count >= BatchSize) break;
                        }
                        if (buffer.Count >= BatchSize) break;
                    }
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                {
                }

                if (buffer.Count > 0)
                {
                    await FlushAsync(buffer, stoppingToken);
                    buffer.Clear();
                }
                nextFlush = DateTime.UtcNow + FlushInterval;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogError(ex, "Hit log drain failed");
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
        }

        if (buffer.Count > 0)
            await FlushAsync(buffer, CancellationToken.None);
    }

    private async Task FlushAsync(List<HitLog> entries, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.HitLogs.AddRangeAsync(entries, ct);
        await db.SaveChangesAsync(ct);
    }
}
