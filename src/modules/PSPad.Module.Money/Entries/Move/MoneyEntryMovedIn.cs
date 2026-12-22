using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.Entries;

public sealed record MoneyEntryMovedIn(
    Guid AggregateId, Guid UserId, DateTimeOffset At, Guid BudgetId, CategoryKind Kind, string Name, string Category,
    Money Money, DateOnly Date, string? Note, Guid FromEntryId) : DomainEvent(AggregateId, UserId, At);
