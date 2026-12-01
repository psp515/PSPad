using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record HabitShownOnMyDay(Guid AggregateId, Guid UserId, DateTimeOffset At, bool Show) : DomainEvent(AggregateId, UserId, At);
