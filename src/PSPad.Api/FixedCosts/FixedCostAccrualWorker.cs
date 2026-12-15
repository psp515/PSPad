using PSPad.Api.Commands;
using PSPad.Module.Money.FixedCosts;

namespace PSPad.Api.FixedCosts;

public sealed class FixedCostAccrualWorker(
    FixedCostAccrualQueue queue, IServiceScopeFactory scopes, ILogger<FixedCostAccrualWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var request in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<CommandDispatcher>();
                var result = await dispatcher.RunAsync(
                    new AccrueFixedCost(request.EntryId, request.UserId, request.FixedCostId, request.Occurrence, request.Day),
                    stoppingToken);
                if (!result.Accepted)
                {
                    logger.LogWarning(
                        "Fixed cost {FixedCostId} did not accrue for seq {Seq}: {Rejection}",
                        request.FixedCostId, request.Seq, result.Rejection);
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(
                    exception, "Fixed cost {FixedCostId} failed to accrue for seq {Seq}", request.FixedCostId, request.Seq);
            }
        }
    }
}
