using PSPad.Abstractions;
using PSPad.Module.Identity;
using PSPad.Module.Money.FixedCosts;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.Api.FixedCosts;

public sealed class FixedCostAccrual(
    IDocumentStore<FixedCost> costs,
    IDocumentStore<User> users,
    FixedCostAccrualQueue queue) : IDomainEventHandler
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
        queue.Enqueue(new FixedCostAccrualRequest(
            cost.Id, FixedCost.EntryIdFor(cost.Id, occurrence), cost.UserId, occurrence, day, envelope.Seq));
    }
}
