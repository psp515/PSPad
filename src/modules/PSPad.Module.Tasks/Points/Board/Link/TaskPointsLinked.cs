using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record TaskPointsLinked(Guid AggregateId, Guid UserId, DateTimeOffset At, Guid TaskId, int Points)
    : DomainEvent(AggregateId, UserId, At);
