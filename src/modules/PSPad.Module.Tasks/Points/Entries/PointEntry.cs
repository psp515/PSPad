using System.Text.Json.Serialization;
using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class PointEntry : Aggregate
{
    [JsonInclude]
    public PointEntryKind Kind { get; private set; }

    [JsonInclude]
    public int Points { get; private set; }

    [JsonInclude]
    public DateOnly Day { get; private set; }

    [JsonInclude]
    public Guid? HabitId { get; private set; }

    [JsonInclude]
    public Guid? TaskId { get; private set; }

    [JsonInclude]
    public string Note { get; private set; } = "";

    [JsonIgnore]
    public bool CountsTowardDay => Kind is PointEntryKind.Habit or PointEntryKind.Task or PointEntryKind.Behaviour;

    public static IReadOnlyList<DomainEvent> ForTask(Guid userId, Guid taskId, DateOnly? occurrence, DateOnly day, int points, DateTimeOffset at) =>
        [new PointEntryRecorded(PointIds.TaskEntry(userId, taskId, occurrence), userId, at, PointEntryKind.Task, points, DayWithinWindowOr(day, at), null, taskId, "")];

    public static IReadOnlyList<DomainEvent> Decide(PointEntry? entry, ICommand command, DateTimeOffset at, Habit? habit = null)
    {
        switch (command)
        {
            case LogHabit log:
                RequireNew(entry);
                var logged = habit is { Deleted: false } && habit.Id == log.HabitId && habit.UserId == log.UserId
                    ? habit
                    : throw new DomainRejectedException("That habit no longer exists.");
                return [new PointEntryRecorded(log.EntryId, log.UserId, at, PointEntryKind.Habit, logged.Points, RequireDay(log.Day, at), logged.Id, null, "")];

            case RecordBehaviour behaviour:
                RequireNew(entry);
                return [Hand(behaviour.EntryId, behaviour.UserId, at, PointEntryKind.Behaviour, RequireSigned(behaviour.Points), behaviour.Day, behaviour.Note)];

            case SpendPoints spend:
                RequireNew(entry);
                return [Hand(spend.EntryId, spend.UserId, at, PointEntryKind.Spend, RequireAmount(spend.Points), spend.Day, spend.Note)];

            case PayOffMinus payOff:
                RequireNew(entry);
                return [Hand(payOff.EntryId, payOff.UserId, at, PointEntryKind.PayOff, RequireAmount(payOff.Points), payOff.Day, payOff.Note)];

            case ReduceMinus reduce:
                RequireNew(entry);
                return [Hand(reduce.EntryId, reduce.UserId, at, PointEntryKind.Reduce, RequireAmount(reduce.Points), reduce.Day, reduce.Note)];

            case DeletePointEntry delete:
                var deleting = entry is { Deleted: false } && entry.UserId == delete.UserId
                    ? entry
                    : throw new DomainRejectedException("That entry no longer exists.");
                return deleting.Kind is PointEntryKind.Task
                    ? throw new DomainRejectedException("Points from a task stay.")
                    : [new PointEntryDeleted(deleting.Id, delete.UserId, at)];

            default:
                throw new DomainRejectedException($"A point entry cannot handle {command.GetType().Name}.");
        }
    }

    static PointEntryRecorded Hand(Guid id, Guid userId, DateTimeOffset at, PointEntryKind kind, int points, DateOnly day, string note) =>
        new(id, userId, at, kind, points, RequireDay(day, at), null, null, RequireNote(note));

    static void RequireNew(PointEntry? entry)
    {
        if (entry is not null)
        {
            throw new DomainRejectedException("That entry already exists.");
        }
    }

    static int RequireSigned(int points) =>
        points is 0 or > PointsLimits.MostPoints or < -PointsLimits.MostPoints
            ? throw new DomainRejectedException("An entry is worth −1000 to 1000 points, never 0.")
            : points;

    static int RequireAmount(int points) =>
        points is <= 0 or > PointsLimits.MostPoints
            ? throw new DomainRejectedException("Spend, pay off or reduce 1 to 1000 points.")
            : points;

    static string RequireNote(string? note) => ContentLimits.Within((note ?? "").Trim(), PointsLimits.NoteLength, "A note");

    static DateOnly RequireDay(DateOnly day, DateTimeOffset at) =>
        WithinWindow(day, at)
            ? day
            : throw new DomainRejectedException("Points can be recorded from 31 days back to tomorrow.");

    static DateOnly DayWithinWindowOr(DateOnly day, DateTimeOffset at) =>
        WithinWindow(day, at) ? day : DateOnly.FromDateTime(at.UtcDateTime);

    static bool WithinWindow(DateOnly day, DateTimeOffset at)
    {
        var today = DateOnly.FromDateTime(at.UtcDateTime);
        return day <= today.AddDays(PointsLimits.DaysAhead) && day >= today.AddDays(-PointsLimits.DaysBack);
    }

    protected override void When(DomainEvent @event)
    {
        switch (@event)
        {
            case PointEntryRecorded recorded:
                Id = recorded.AggregateId;
                UserId = recorded.UserId;
                Kind = recorded.Kind;
                Points = recorded.Points;
                Day = recorded.Day;
                HabitId = recorded.HabitId;
                TaskId = recorded.TaskId;
                Note = recorded.Note;
                break;
            case PointEntryDeleted:
                Deleted = true;
                break;
        }
    }
}
