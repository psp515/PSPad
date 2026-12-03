using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record HabitCreated(Guid AggregateId, Guid UserId, DateTimeOffset At, string Name, int Points, bool ShowOnMyDay)
    : DomainEvent(AggregateId, UserId, At);
