using PSPad.App.State.Points;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Points;

[UnitTest]
public class PointsViewTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    static readonly DateOnly Today = new(2026, 12, 2);

    static PointsView View(
        IReadOnlyList<PointEntry>? entries = null,
        IReadOnlyList<PointsDay>? days = null,
        IReadOnlyList<Habit>? habits = null,
        PointsBoard? board = null,
        bool commandsPending = false) =>
        PointsView.From(habits ?? [], board, entries ?? [], days ?? [], [], Today, commandsPending);

    static PointEntry ForTask(DateOnly day, int points, long seq)
    {
        var entry = new PointEntry { Seq = seq };
        entry.ApplyAll(PointEntry.ForTask(User, Guid.NewGuid(), null, day, points, Now));
        return entry;
    }

    static PointEntry Behaviour(DateOnly day, int points, long seq = 1)
    {
        var entry = new PointEntry { Seq = seq };
        entry.ApplyAll([new PointEntryRecorded(Guid.NewGuid(), User, Now, PointEntryKind.Behaviour, points, day, null, null, "")]);
        return entry;
    }

    static PointEntry Spend(DateOnly day, int points, long seq = 1)
    {
        var entry = new PointEntry { Seq = seq };
        entry.ApplyAll([new PointEntryRecorded(Guid.NewGuid(), User, Now, PointEntryKind.Spend, points, day, null, null, "")]);
        return entry;
    }

    static PointEntry Ticked(Habit habit, DateOnly day, long seq = 1)
    {
        var entry = new PointEntry { Seq = seq };
        entry.ApplyAll(PointEntry.Decide(null, new LogHabit(Guid.NewGuid(), User, Guid.NewGuid(), habit.Id, day), Now, habit));
        return entry;
    }

    static Habit AHabit(int points = 2)
    {
        var habit = new Habit();
        habit.ApplyAll(Habit.Decide(null, new CreateHabit(Guid.NewGuid(), User, Guid.NewGuid(), "Water", points, true), Now));
        return habit;
    }

    static PointsDay Closed(DateOnly day, int result, int plus, int minus, long seq)
    {
        var closed = new PointsDay { Seq = seq };
        closed.ApplyAll([new PointsDayClosed(PointIds.Day(User, day), User, Now, day, result, plus, minus)]);
        return closed;
    }

    [Fact]
    public void WithoutASnapshotPoolsComeFromAllEntries()
    {
        var view = View([Behaviour(Today.AddDays(-2), 5), Behaviour(Today.AddDays(-1), -3), Behaviour(Today, 4)]);

        Assert.Equal(5, view.Plus);
        Assert.Equal(3, view.Minus);
        Assert.Equal(4, view.Today);
    }

    [Fact]
    public void ASnapshotReplacesTheEntriesBeforeIt()
    {
        var snapshot = Closed(Today.AddDays(-2), 5, 50, 7, seq: 10);
        var view = View([Behaviour(Today.AddDays(-2), 5, seq: 4), Behaviour(Today.AddDays(-1), 2, seq: 12)], [snapshot]);

        Assert.Equal(52, view.Plus);
        Assert.Equal(7, view.Minus);
    }

    [Fact]
    public void TheLatestSnapshotWins()
    {
        var older = Closed(Today.AddDays(-3), 1, 10, 0, seq: 5);
        var newer = Closed(Today.AddDays(-2), 1, 20, 0, seq: 6);

        Assert.Equal(20, View([], [older, newer]).Plus);
    }

    [Fact]
    public void AnEntryChangedAfterTheSnapshotMakesItStale()
    {
        var snapshot = Closed(Today.AddDays(-2), 5, 50, 0, seq: 10);
        var edited = Behaviour(Today.AddDays(-3), 9, seq: 11);

        Assert.Equal(9, View([edited], [snapshot]).Plus);
    }

    [Fact]
    public void ALocalEntryNotYetSyncedMakesTheSnapshotStale()
    {
        var snapshot = Closed(Today.AddDays(-2), 5, 50, 0, seq: 10);
        var local = Behaviour(Today.AddDays(-2), 3, seq: 0);

        Assert.Equal(3, View([local], [snapshot]).Plus);
    }

    [Fact]
    public void ALocalEntryAfterTheSnapshotDayKeepsTheSnapshotUsable()
    {
        var snapshot = Closed(Today.AddDays(-2), 5, 50, 0, seq: 10);
        var local = Behaviour(Today.AddDays(-1), 3, seq: 0);

        Assert.Equal(53, View([local], [snapshot]).Plus);
    }

    [Fact]
    public void SpendingAfterTheSnapshotLowersPlus()
    {
        var snapshot = Closed(Today.AddDays(-2), 5, 50, 0, seq: 10);

        Assert.Equal(40, View([Spend(Today, 10, seq: 12)], [snapshot]).Plus);
    }

    [Fact]
    public void HabitCountsSplitIntoTodayWeekAndMonth()
    {
        var habit = AHabit();
        var entries = new[]
        {
            Ticked(habit, Today),
            Ticked(habit, Today),
            Ticked(habit, new DateOnly(2026, 11, 30)),
            Ticked(habit, new DateOnly(2026, 11, 29)),
            Ticked(habit, new DateOnly(2026, 11, 20)),
            Ticked(habit, new DateOnly(2026, 12, 1)),
        };

        var count = Assert.Single(View(entries, habits: [habit]).Habits);

        Assert.Equal(2, count.Today);
        Assert.Equal(4, count.Week);
        Assert.Equal(3, count.Month);
    }

    [Fact]
    public void ATrackedTaskCountsItsEntries()
    {
        var taskId = Guid.NewGuid();
        var board = new PointsBoard();
        board.ApplyAll([new TaskPointsLinked(PointIds.Board(User), User, Now, taskId, 4)]);
        var entry = new PointEntry { Seq = 1 };
        entry.ApplyAll(PointEntry.ForTask(User, taskId, null, Today, 4, Now));

        var count = Assert.Single(View([entry], board: board).Tasks);

        Assert.Equal(4, count.Points);
        Assert.Equal(1, count.Today);
        Assert.Equal(1, count.Month);
    }

    [Fact]
    public void DeletedEntriesAreNotCounted()
    {
        var habit = AHabit();
        var entry = Ticked(habit, Today);
        entry.ApplyAll([new PointEntryDeleted(entry.Id, User, Now)]);

        Assert.Equal(0, Assert.Single(View([entry], habits: [habit]).Habits).Today);
        Assert.Equal(0, View([entry]).Today);
    }

    [Fact]
    public void HistoryStartsWithTodayThenClosedDaysNewestFirst()
    {
        var view = View([Behaviour(Today.AddDays(-3), 5), Behaviour(Today.AddDays(-1), -2), Behaviour(Today, 1)]);

        Assert.Equal([Today, Today.AddDays(-1), Today.AddDays(-3)], view.History.Select(day => day.Day));
        Assert.Equal((0, 2), (view.History[1].ToPlus, view.History[1].ToMinus));
        Assert.Equal((5, 0), (view.History[2].ToPlus, view.History[2].ToMinus));
    }

    [Fact]
    public void TodayHistoryListsEntriesNewestFirst()
    {
        var local = Behaviour(Today, 1, seq: 0);
        var older = Behaviour(Today, 2, seq: 5);
        var newer = Behaviour(Today, 3, seq: 9);

        var today = View([older, newer, local]).History[0];

        Assert.Equal([local, newer, older], today.Entries);
    }

    [Fact]
    public void WithNothingRecordedHistoryHasOnlyAnEmptyToday()
    {
        var today = Assert.Single(View().History);

        Assert.Equal(Today, today.Day);
        Assert.Empty(today.Entries);
    }

    [Fact]
    public void HistoryAndDayResultsIncludeDaysBeforeTheSnapshot()
    {
        var snapshot = Closed(Today.AddDays(-1), 2, 50, 0, seq: 10);
        var old = Behaviour(Today.AddDays(-3), 5, seq: 4);
        var recent = Behaviour(Today.AddDays(-1), 2, seq: 5);

        var view = View([old, recent], [snapshot]);

        Assert.Equal([Today, Today.AddDays(-1), Today.AddDays(-3)], view.History.Select(day => day.Day));
        var oldDay = view.History[2];
        Assert.Equal(5, oldDay.ToPlus);
        Assert.Equal([old], oldDay.Entries);
        Assert.Equal([Today.AddDays(-3), Today.AddDays(-1)], view.DayResults.Select(day => day.Day));
        Assert.Equal(50, view.Plus);
    }

    [Fact]
    public void ADayWithOnlyPoolMovesStaysInHistory()
    {
        var spent = Spend(Today.AddDays(-2), 3);

        var view = View([Behaviour(Today.AddDays(-4), 5), spent]);

        Assert.Equal([Today, Today.AddDays(-2), Today.AddDays(-4)], view.History.Select(day => day.Day));
        var moves = view.History[1];
        Assert.Equal((0, 0, 0), (moves.Result, moves.ToPlus, moves.ToMinus));
        Assert.Equal([spent], moves.Entries);
    }

    [Fact]
    public void AnUnsyncedTaskEntryCountsWhileCommandsArePending()
    {
        var view = View([ForTask(Today.AddDays(-1), 4, seq: 0)], commandsPending: true);

        Assert.Equal(4, view.Plus);
        Assert.Equal(2, view.History.Count);
    }

    [Fact]
    public void AnUnsyncedTaskEntryIsIgnoredOnceNoCommandsArePending()
    {
        var view = View([ForTask(Today.AddDays(-1), 4, seq: 0), ForTask(Today, 2, seq: 0)]);

        Assert.Equal((0, 0), (view.Plus, view.Today));
        Assert.Empty(Assert.Single(view.History).Entries);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASyncedTaskEntryAlwaysCounts(bool commandsPending)
    {
        var view = View([ForTask(Today.AddDays(-1), 4, seq: 7)], commandsPending: commandsPending);

        Assert.Equal(4, view.Plus);
    }

    [Fact]
    public void AnUnsyncedHandEntryCountsWithNothingPending()
    {
        Assert.Equal(3, View([Behaviour(Today.AddDays(-1), 3, seq: 0)]).Plus);
    }

    [Fact]
    public void HistoryAndDayResultsCoverTheLastYearWhilePoolsCoverEverything()
    {
        var view = View([Behaviour(Today.AddDays(-366), 7), Spend(Today.AddDays(-400), 2), Behaviour(Today.AddDays(-365), 5)]);

        Assert.Equal([Today, Today.AddDays(-365)], view.History.Select(day => day.Day));
        Assert.Equal([Today.AddDays(-365)], view.DayResults.Select(day => day.Day));
        Assert.Equal(10, view.Plus);
    }

    [Fact]
    public void ASnapshotOfTodayIsNotUsed()
    {
        var ahead = Closed(Today, 5, 50, 0, seq: 10);

        var view = View([Behaviour(Today.AddDays(-1), 3, seq: 4), Behaviour(Today, 5, seq: 9)], [ahead]);

        Assert.Equal(3, view.Plus);
        Assert.Equal(5, view.Today);
    }
}
