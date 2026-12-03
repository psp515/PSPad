using Microsoft.Extensions.Options;
using PSPad.Abstractions;

namespace PSPad.Api.Points;

public sealed class PointsDayScheduler(
    IServiceScopeFactory scopes, IClock clock, IOptions<PointsOptions> options, ILogger<PointsDayScheduler> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<PointsDayCloser>().RunAsync(clock.UtcNow, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Closing points days failed; the next run retries");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
