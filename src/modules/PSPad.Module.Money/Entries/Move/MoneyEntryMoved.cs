using PSPad.Abstractions;

namespace PSPad.Module.Money.Entries;

public sealed record MoneyEntryMoved(Guid AggregateId, Guid UserId, DateTimeOffset At, Guid ToBudgetId, Guid NewEntryId)
    : DomainEvent(AggregateId, UserId, At);
