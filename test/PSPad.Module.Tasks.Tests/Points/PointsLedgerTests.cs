using PSPad.Abstractions;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Tasks.Tests.Points;

[UnitTest]
public class PointsLedgerTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    static readonly DateOnly Today = new(2026, 12, 1);

    static PointEntry Entry(PointEntryKind kind, int points, DateOnly day, bool deleted = false)
    {
        var entry = new PointEntry();
        entry.Apply(new PointEntryRecorded(Guid.NewGuid(), User, Now, kind, points, day, null, null, ""));
        if (deleted)
        {
            entry.Apply(new PointEntryDeleted(entry.Id, User, Now));
        }

        return entry;
    }

    static PointEntry Behaviour(int points, DateOnly day) => Entry(PointEntryKind.Behaviour, points, day);

    static PointsBalance Compute(DateOnly? snapshotDay, int plus, int minus, params PointEntry[] entries)
    {
        PointsDay? from = null;
        if (snapshotDay is { } day)
        {
            from = new PointsDay();
            from.Apply(new PointsDayClosed(PointIds.Day(User, day), User, Now, day, 0, plus, minus));
        }

        return PointsLedger.Compute(entries, from, Today);
    }

    static PointsBalance Compute(params PointEntry[] entries) => Compute(null, 0, 0, entries);

    static readonly DateOnly Yesterday = Today.AddDays(-1);

    [Fact]
    public void APositiveClosedDayFillsThePlusPool()
    {
        var balance = Compute(Behaviour(10, Yesterday));
        Assert.Equal(10, balance.Plus);
        Assert.Equal(0, balance.Minus);
    }

    [Fact]
    public void ANegativeClosedDayFillsTheMinusPool()
    {
        var balance = Compute(Behaviour(-10, Yesterday));
        Assert.Equal(0, balance.Plus);
        Assert.Equal(10, balance.Minus);
    }

    [Fact]
    public void ADayOfExactlyZeroFillsNeither()
    {
        var balance = Compute(Behaviour(5, Yesterday), Behaviour(-5, Yesterday));
        Assert.Equal(0, balance.Plus);
        Assert.Equal(0, balance.Minus);
    }

    [Fact]
    public void EntriesOfOneDayAreNetted()
    {
        var balance = Compute(Behaviour(12, Yesterday), Behaviour(-5, Yesterday));
        Assert.Equal(7, balance.Plus);
        Assert.Equal(0, balance.Minus);
    }

    [Fact]
    public void TodaysEntriesAreOnlyInToday()
    {
        var balance = Compute(Behaviour(9, Today));
        Assert.Equal(9, balance.Today);
        Assert.Equal(0, balance.Plus);
        Assert.Equal(0, balance.Minus);
    }

    [Fact]
    public void DeletedEntriesAreIgnored()
    {
        var balance = Compute(Entry(PointEntryKind.Behaviour, 10, Yesterday, deleted: true), Entry(PointEntryKind.Behaviour, 4, Today, deleted: true));
        Assert.Equal(0, balance.Plus);
        Assert.Equal(0, balance.Today);
        Assert.Empty(balance.Days);
    }

    [Fact]
    public void SpendingLowersThePlusPoolBelowZero()
    {
        var balance = Compute(Entry(PointEntryKind.Spend, 5, Yesterday));
        Assert.Equal(-5, balance.Plus);
    }

    [Fact]
    public void PayingOffMovesPointsFromBothPools()
    {
        var balance = Compute(Behaviour(10, Yesterday.AddDays(-2)), Behaviour(-8, Yesterday.AddDays(-1)), Entry(PointEntryKind.PayOff, 4, Yesterday));
        Assert.Equal(6, balance.Plus);
        Assert.Equal(4, balance.Minus);
    }

    [Fact]
    public void ReducingStopsAtZero()
    {
        var balance = Compute(Behaviour(-3, Yesterday.AddDays(-1)), Entry(PointEntryKind.Reduce, 10, Yesterday));
        Assert.Equal(0, balance.Minus);
    }

    [Fact]
    public void PoolMovesMadeTodayCountNow()
    {
        var balance = Compute(Behaviour(10, Yesterday), Behaviour(-6, Yesterday.AddDays(-1)), Entry(PointEntryKind.Spend, 3, Today), Entry(PointEntryKind.Reduce, 2, Today));
        Assert.Equal(7, balance.Plus);
        Assert.Equal(4, balance.Minus);
    }

    [Fact]
    public void AReduceBeforeLaterMinusDaysFloorsAtZeroOnItsOwnDay()
    {
        var balance = Compute(Entry(PointEntryKind.Reduce, 5, Yesterday.AddDays(-2)), Behaviour(-3, Yesterday));
        Assert.Equal(3, balance.Minus);
    }

    [Fact]
    public void AFullRecomputeEqualsTheChainOfDailySnapshots()
    {
        var first = Yesterday.AddDays(-4);
        PointEntry[] entries =
        [
            Behaviour(-4, first),
            Entry(PointEntryKind.Reduce, 9, first.AddDays(1)),
            Behaviour(-3, first.AddDays(2)),
            Entry(PointEntryKind.Spend, 2, first.AddDays(2)),
            Behaviour(6, first.AddDays(3)),
            Entry(PointEntryKind.PayOff, 1, Yesterday),
            Behaviour(-2, Yesterday),
            Entry(PointEntryKind.Reduce, 1, Today),
            Behaviour(5, Today),
        ];

        PointsDay? previous = null;
        for (var day = first; day < Today; day = day.AddDays(1))
        {
            var dayEntries = entries.Where(entry => entry.Day == day).ToList();
            var events = PointsDay.Decide(null, new ClosePointsDay(Guid.NewGuid(), User, day), Now, previous, dayEntries);
            var closed = new PointsDay();
            closed.ApplyAll(events);
            previous = closed;
        }

        var chained = PointsLedger.Compute(entries.Where(entry => entry.Day == Today), previous, Today);
        var full = PointsLedger.Compute(entries, null, Today);
        Assert.Equal(chained.Plus, full.Plus);
        Assert.Equal(chained.Minus, full.Minus);
    }

    [Fact]
    public void ASnapshotIsTheStartAndOnlyLaterEntriesAreAdded()
    {
        var snapshotDay = new DateOnly(2026, 11, 29);
        var balance = Compute(snapshotDay, 50, 3, Behaviour(100, snapshotDay), Behaviour(-2, snapshotDay.AddDays(1)));
        Assert.Equal(50, balance.Plus);
        Assert.Equal(5, balance.Minus);
    }

    [Fact]
    public void DaysListsEveryCountingDayAscendingIncludingToday()
    {
        var balance = Compute(Behaviour(1, Today), Behaviour(2, Yesterday), Behaviour(3, Yesterday.AddDays(-3)), Entry(PointEntryKind.Spend, 5, Yesterday.AddDays(-2)));
        Assert.Equal([new DayResult(Yesterday.AddDays(-3), 3), new DayResult(Yesterday, 2), new DayResult(Today, 1)], balance.Days);
    }
}
