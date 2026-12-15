using PSPad.Abstractions;

namespace PSPad.Module.Money.FixedCosts;

public sealed record FixedCostDeleted(Guid AggregateId, Guid UserId, DateTimeOffset At)
    : DomainEvent(AggregateId, UserId, At);
