using PSPad.Abstractions;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.Module.Tasks.Points;

public static class TaskPoints
{
    public static IReadOnlyList<DomainEvent> For(
        PointsBoard? board, Guid completer, Guid taskId, DateOnly? occurrence, DateOnly day,
        bool alreadyRecorded, IReadOnlyList<DomainEvent> taskEvents, DateTimeOffset at)
    {
        var completed = taskEvents.Any(@event => @event is TaskCompleted or OccurrenceCompleted { Completed: true });
        if (!completed || alreadyRecorded || board is null || board.UserId != completer)
        {
            return [];
        }

        return board.ValueOf(taskId) is { } points
            ? PointEntry.ForTask(completer, taskId, occurrence, day, points, at)
            : [];
    }
}
