using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record PointEntryRecorded(Guid AggregateId, Guid UserId, DateTimeOffset At, PointEntryKind Kind, int Points, DateOnly Day, Guid? HabitId, Guid? TaskId, string Note)
    : DomainEvent(AggregateId, UserId, At);
