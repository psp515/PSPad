using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record HabitPointsSet(Guid AggregateId, Guid UserId, DateTimeOffset At, int Points) : DomainEvent(AggregateId, UserId, At);
