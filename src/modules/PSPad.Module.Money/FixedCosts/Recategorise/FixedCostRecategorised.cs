using PSPad.Abstractions;

namespace PSPad.Module.Money.FixedCosts;

public sealed record FixedCostRecategorised(Guid AggregateId, Guid UserId, DateTimeOffset At, string Category)
    : DomainEvent(AggregateId, UserId, At);
