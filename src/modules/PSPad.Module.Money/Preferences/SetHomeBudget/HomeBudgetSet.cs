using PSPad.Abstractions;

namespace PSPad.Module.Money.Preferences;

public sealed record HomeBudgetSet(Guid AggregateId, Guid UserId, DateTimeOffset At, Guid? BudgetId)
    : DomainEvent(AggregateId, UserId, At);
