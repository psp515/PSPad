using PSPad.Abstractions;
using PSPad.Api.Commands;
using PSPad.Module.Identity;
using PSPad.Module.Money.FixedCosts;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.Api.FixedCosts;

public sealed class FixedCostAccrual(
    IDocumentStore<FixedCost> costs,
    IDocumentStore<User> users,
    CommandDispatcher dispatcher,
    ILogger<FixedCostAccrual> logger) : IDomainEventHandler
{
    public async Task HandleAsync(DomainEventEnvelope envelope, CancellationToken ct)
    {
        var (taskId, occurrence, on) = envelope.Event switch
        {
            TaskCompleted completed => (completed.AggregateId, (DateOnly?)null, completed.On),
            OccurrenceCompleted { Completed: true } ticked => (ticked.AggregateId, ticked.Day, ticked.On),
            _ => (Guid.Empty, null, null)
        };
        if (taskId == Guid.Empty)
        {
            return;
        }

        var cost = await costs.LoadAsync(FixedCost.IdFor(taskId), ct);
        if (cost is null || cost.Deleted || envelope.Event.At < cost.LinkedAt)
        {
            return;
        }

        var owner = await users.LoadAsync(cost.UserId, ct);
        var day = AccrualDay.For(on, envelope.Event.At, owner?.TimeZone);
        var entryId = FixedCost.EntryIdFor(cost.Id, occurrence);
        var result = await dispatcher.RunAsync(new AccrueFixedCost(entryId, cost.UserId, cost.Id, occurrence, day), ct);
        if (!result.Accepted)
        {
            logger.LogWarning(
                "Fixed cost {FixedCostId} did not accrue for seq {Seq}: {Rejection}", cost.Id, envelope.Seq, result.Rejection);
        }
    }
}
