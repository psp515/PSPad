using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record PointsDayClosed(Guid AggregateId, Guid UserId, DateTimeOffset At, DateOnly Day, int Result, int Plus, int Minus)
    : DomainEvent(AggregateId, UserId, At);
