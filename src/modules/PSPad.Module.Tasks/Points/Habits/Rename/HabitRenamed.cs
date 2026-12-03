using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record HabitRenamed(Guid AggregateId, Guid UserId, DateTimeOffset At, string Name) : DomainEvent(AggregateId, UserId, At);
