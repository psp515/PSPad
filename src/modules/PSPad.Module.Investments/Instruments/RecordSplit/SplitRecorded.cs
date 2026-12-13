using PSPad.Abstractions;

namespace PSPad.Module.Investments.Instruments;

public sealed record SplitRecorded(Guid AggregateId, Guid UserId, DateTimeOffset At, StockSplit Split)
    : DomainEvent(AggregateId, UserId, At);
