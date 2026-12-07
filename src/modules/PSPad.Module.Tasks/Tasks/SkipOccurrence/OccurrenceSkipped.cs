using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Tasks;

public sealed record OccurrenceSkipped(
    Guid AggregateId, Guid UserId, DateTimeOffset At, DateOnly Day, bool Skipped,
    string Name, Guid ListId)
    : DomainEvent(AggregateId, UserId, At);
