using System.Text.Json.Serialization;
using PSPad.Abstractions;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.Module.Tasks.Points;

public sealed class PointsBoard : Aggregate
{
    [JsonInclude]
    List<LinkedTask> _tasks = [];

    [JsonIgnore]
    public IReadOnlyDictionary<Guid, int> Tasks => _tasks.ToDictionary(link => link.TaskId, link => link.Points);

    public int? ValueOf(Guid taskId) => _tasks.FirstOrDefault(link => link.TaskId == taskId)?.Points;

    public static IReadOnlyList<DomainEvent> Decide(PointsBoard? board, ICommand command, DateTimeOffset at, TodoTask? task, ListAccess? access = null)
    {
        switch (command)
        {
            case LinkTaskPoints link:
                var linked = task is { Deleted: false } && task.Id == link.TaskId && task.UserId == (access?.OwnerId ?? link.UserId)
                    ? task
                    : throw new DomainRejectedException("That task no longer exists.");
                var points = RequirePoints(link.Points);
                RequireOwner(board, link.UserId);
                return board?.ValueOf(linked.Id) == points
                    ? []
                    : [new TaskPointsLinked(board?.Id ?? PointIds.Board(link.UserId), link.UserId, at, linked.Id, points)];

            case UnlinkTaskPoints unlink:
                RequireOwner(board, unlink.UserId);
                return board?.ValueOf(unlink.TaskId) is null
                    ? []
                    : [new TaskPointsUnlinked(board.Id, unlink.UserId, at, unlink.TaskId)];

            default:
                throw new DomainRejectedException($"A points board cannot handle {command.GetType().Name}.");
        }
    }

    static int RequirePoints(int points) =>
        points is 0 or > PointsLimits.MostPoints or < -PointsLimits.MostPoints
            ? throw new DomainRejectedException("A task is worth −1000 to 1000 points, never 0.")
            : points;

    static void RequireOwner(PointsBoard? board, Guid userId)
    {
        if (board is not null && board.UserId != userId)
        {
            throw new DomainRejectedException("That board is not yours.");
        }
    }

    protected override void When(DomainEvent @event)
    {
        switch (@event)
        {
            case TaskPointsLinked linked:
                if (Id == Guid.Empty)
                {
                    Id = linked.AggregateId;
                    UserId = linked.UserId;
                }

                _tasks.RemoveAll(link => link.TaskId == linked.TaskId);
                _tasks.Add(new LinkedTask(linked.TaskId, linked.Points));
                break;
            case TaskPointsUnlinked unlinked:
                _tasks.RemoveAll(link => link.TaskId == unlinked.TaskId);
                break;
        }
    }
}
