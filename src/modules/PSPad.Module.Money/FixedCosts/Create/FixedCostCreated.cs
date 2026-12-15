using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.FixedCosts;

public sealed record FixedCostCreated(
    Guid AggregateId, Guid UserId, DateTimeOffset At, Guid BudgetId, Guid TaskId, CategoryKind Kind, string Name,
    string Category, decimal Amount) : DomainEvent(AggregateId, UserId, At);
