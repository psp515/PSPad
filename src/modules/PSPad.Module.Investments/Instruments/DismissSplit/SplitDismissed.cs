using PSPad.Abstractions;

namespace PSPad.Module.Investments.Instruments;

public sealed record SplitDismissed(Guid AggregateId, Guid UserId, DateTimeOffset At, StockSplit Split)
    : DomainEvent(AggregateId, UserId, At);
