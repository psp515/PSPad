using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record TaskPointsUnlinked(Guid AggregateId, Guid UserId, DateTimeOffset At, Guid TaskId)
    : DomainEvent(AggregateId, UserId, At);
