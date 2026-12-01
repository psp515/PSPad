using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record PointEntryDeleted(Guid AggregateId, Guid UserId, DateTimeOffset At) : DomainEvent(AggregateId, UserId, At);
