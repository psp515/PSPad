using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.FixedCosts;

public sealed record FixedCostEdited(
    Guid AggregateId, Guid UserId, DateTimeOffset At, CategoryKind Kind, string Name, string Category, decimal Amount)
    : DomainEvent(AggregateId, UserId, At);
