using PSPad.Abstractions;

namespace PSPad.Module.Investments.Instruments;

public sealed record SplitRemoved(Guid AggregateId, Guid UserId, DateTimeOffset At, DateOnly On)
    : DomainEvent(AggregateId, UserId, At);
