using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record HabitDeleted(Guid AggregateId, Guid UserId, DateTimeOffset At) : DomainEvent(AggregateId, UserId, At);
