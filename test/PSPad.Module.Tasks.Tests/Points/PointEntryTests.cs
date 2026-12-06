using PSPad.Abstractions;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Tasks.Tests.Points;

[UnitTest]
public class PointEntryTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly Guid Stranger = Guid.Parse("22222222-2222-2222-2222-222222222222");
    static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    static readonly DateOnly Today = new(2026, 12, 1);

    static Habit AHabit(Guid? owner = null, int points = 3)
    {
        var habit = new Habit();
        habit.ApplyAll(Habit.Decide(null, new CreateHabit(Guid.NewGuid(), owner ?? User, Guid.NewGuid(), "Water", points, true), Now));
        return habit;
    }

    static PointEntry Apply(ICommand command, Habit? habit = null)
    {
        var entry = new PointEntry();
        entry.ApplyAll(PointEntry.Decide(null, command, Now, habit));
        return entry;
    }

    static PointEntry Behaviour(int points = 5) => Apply(new RecordBehaviour(Guid.NewGuid(), User, Guid.NewGuid(), points, Today, ""));

    static string Reject(Action action) => Assert.Throws<DomainRejectedException>(action).Message;

    [Fact]
    public void LoggingAHabitRecordsItsCurrentValue()
    {
        var habit = AHabit(points: -4);
        var entry = Apply(new LogHabit(Guid.NewGuid(), User, Guid.NewGuid(), habit.Id, Today), habit);
        Assert.Equal(PointEntryKind.Habit, entry.Kind);
        Assert.Equal(-4, entry.Points);
        Assert.Equal(habit.Id, entry.HabitId);
        Assert.Equal(Today, entry.Day);
        Assert.True(entry.CountsTowardDay);
    }

    [Fact]
    public void ADeletedHabitCannotBeLogged()
    {
        var habit = AHabit();
        habit.ApplyAll(Habit.Decide(habit, new DeleteHabit(Guid.NewGuid(), User, habit.Id), Now));
        Assert.Equal("That habit no longer exists.", Reject(() =>
            PointEntry.Decide(null, new LogHabit(Guid.NewGuid(), User, Guid.NewGuid(), habit.Id, Today), Now, habit)));
    }

    [Fact]
    public void AnotherPersonsHabitCannotBeLogged()
    {
        var habit = AHabit(Stranger);
        Assert.Equal("That habit no longer exists.", Reject(() =>
            PointEntry.Decide(null, new LogHabit(Guid.NewGuid(), User, Guid.NewGuid(), habit.Id, Today), Now, habit)));
    }

    [Fact]
    public void AMissingHabitCannotBeLogged()
    {
        Assert.Equal("That habit no longer exists.", Reject(() =>
            PointEntry.Decide(null, new LogHabit(Guid.NewGuid(), User, Guid.NewGuid(), Guid.NewGuid(), Today), Now)));
    }

    [Fact]
    public void AnExistingEntryIdIsRejected()
    {
        var existing = Behaviour();
        Assert.Equal("That entry already exists.", Reject(() =>
            PointEntry.Decide(existing, new RecordBehaviour(Guid.NewGuid(), User, existing.Id, 1, Today, ""), Now)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(1000)]
    [InlineData(-1000)]
    public void ABehaviourAcceptsOneToAThousandEitherWay(int points)
    {
        var entry = Behaviour(points);
        Assert.Equal(PointEntryKind.Behaviour, entry.Kind);
        Assert.Equal(points, entry.Points);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    [InlineData(-1001)]
    public void ABehaviourOutsideTheRangeIsRejected(int points) =>
        Assert.Equal("An entry is worth −1000 to 1000 points, never 0.", Reject(() => Behaviour(points)));

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    public void PoolMovesAcceptOneToAThousand(int points)
    {
        Assert.Equal(PointEntryKind.Spend, Apply(new SpendPoints(Guid.NewGuid(), User, Guid.NewGuid(), points, Today, "")).Kind);
        Assert.Equal(PointEntryKind.PayOff, Apply(new PayOffMinus(Guid.NewGuid(), User, Guid.NewGuid(), points, Today, "")).Kind);
        var reduce = Apply(new ReduceMinus(Guid.NewGuid(), User, Guid.NewGuid(), points, Today, ""));
        Assert.Equal(PointEntryKind.Reduce, reduce.Kind);
        Assert.Equal(points, reduce.Points);
        Assert.False(reduce.CountsTowardDay);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1001)]
    public void PoolMovesOutsideTheRangeAreRejected(int points)
    {
        const string message = "Spend, pay off or reduce 1 to 1000 points.";
        Assert.Equal(message, Reject(() => Apply(new SpendPoints(Guid.NewGuid(), User, Guid.NewGuid(), points, Today, ""))));
        Assert.Equal(message, Reject(() => Apply(new PayOffMinus(Guid.NewGuid(), User, Guid.NewGuid(), points, Today, ""))));
        Assert.Equal(message, Reject(() => Apply(new ReduceMinus(Guid.NewGuid(), User, Guid.NewGuid(), points, Today, ""))));
    }

    [Fact]
    public void ANoteIsTrimmed()
    {
        var entry = Apply(new RecordBehaviour(Guid.NewGuid(), User, Guid.NewGuid(), 2, Today, "  kind  "));
        Assert.Equal("kind", entry.Note);
    }

    [Fact]
    public void ANoteOverTwoHundredCharactersIsRejected()
    {
        Assert.Equal("A note can be at most 200 characters.", Reject(() =>
            Apply(new RecordBehaviour(Guid.NewGuid(), User, Guid.NewGuid(), 2, Today, new string('a', 201)))));
        Assert.Equal(200, Apply(new RecordBehaviour(Guid.NewGuid(), User, Guid.NewGuid(), 2, Today, new string('a', 200))).Note.Length);
    }

    [Theory]
    [InlineData(2026, 12, 2, true)]
    [InlineData(2026, 12, 3, false)]
    [InlineData(2026, 10, 31, true)]
    [InlineData(2026, 10, 30, false)]
    public void TheDayMustBeWithinTheWindow(int year, int month, int day, bool accepted)
    {
        var command = new RecordBehaviour(Guid.NewGuid(), User, Guid.NewGuid(), 2, new DateOnly(year, month, day), "");
        if (accepted)
        {
            Assert.Equal(new DateOnly(year, month, day), Apply(command).Day);
        }
        else
        {
            Assert.Equal("Points can be recorded from 31 days back to tomorrow.", Reject(() => Apply(command)));
        }
    }

    [Fact]
    public void AnEntryIsDeleted()
    {
        var entry = Behaviour();
        entry.ApplyAll(PointEntry.Decide(entry, new DeletePointEntry(Guid.NewGuid(), User, entry.Id), Now));
        Assert.True(entry.Deleted);
    }

    [Fact]
    public void APoolMoveIsDeleted()
    {
        var entry = Apply(new SpendPoints(Guid.NewGuid(), User, Guid.NewGuid(), 5, Today, ""));
        entry.ApplyAll(PointEntry.Decide(entry, new DeletePointEntry(Guid.NewGuid(), User, entry.Id), Now));
        Assert.True(entry.Deleted);
    }

    [Fact]
    public void AnotherPersonsEntryCannotBeDeleted()
    {
        var entry = Behaviour();
        Assert.Equal("That entry no longer exists.", Reject(() =>
            PointEntry.Decide(entry, new DeletePointEntry(Guid.NewGuid(), Stranger, entry.Id), Now)));
    }

    [Fact]
    public void ADeletedOrMissingEntryCannotBeDeleted()
    {
        Assert.Equal("That entry no longer exists.", Reject(() =>
            PointEntry.Decide(null, new DeletePointEntry(Guid.NewGuid(), User, Guid.NewGuid()), Now)));
    }

    [Fact]
    public void PointsFromATaskStay()
    {
        var taskId = Guid.NewGuid();
        var entry = new PointEntry();
        entry.ApplyAll(PointEntry.ForTask(User, taskId, null, Today, 7, Now));
        Assert.Equal("Points from a task stay.", Reject(() =>
            PointEntry.Decide(entry, new DeletePointEntry(Guid.NewGuid(), User, entry.Id), Now)));
    }

    [Fact]
    public void ATaskEntryHasADeterministicId()
    {
        var taskId = Guid.NewGuid();
        var occurrence = new DateOnly(2026, 11, 30);
        var entry = new PointEntry();
        entry.ApplyAll(PointEntry.ForTask(User, taskId, occurrence, Today, 7, Now));
        Assert.Equal(PointIds.TaskEntry(User, taskId, occurrence), entry.Id);
        Assert.Equal(PointEntryKind.Task, entry.Kind);
        Assert.Equal(taskId, entry.TaskId);
        Assert.Equal(7, entry.Points);
        Assert.True(entry.CountsTowardDay);
    }

    [Fact]
    public void AMissingNoteIsRecordedAsEmpty()
    {
        var commands = new ICommand[]
        {
            new RecordBehaviour(Guid.NewGuid(), User, Guid.NewGuid(), 5, Today, null!),
            new SpendPoints(Guid.NewGuid(), User, Guid.NewGuid(), 5, Today, null!),
            new PayOffMinus(Guid.NewGuid(), User, Guid.NewGuid(), 5, Today, null!),
            new ReduceMinus(Guid.NewGuid(), User, Guid.NewGuid(), 5, Today, null!),
        };

        Assert.All(commands, command => Assert.Equal("", Apply(command).Note));
    }
}
