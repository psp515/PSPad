using PSPad.Abstractions;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Tasks.Tests.Points;

[UnitTest]
public class PointsDayTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    static readonly DateOnly Day = new(2026, 11, 30);

    static PointEntry Entry(PointEntryKind kind, int points, DateOnly? day = null)
    {
        var entry = new PointEntry();
        entry.Apply(new PointEntryRecorded(Guid.NewGuid(), User, Now, kind, points, day ?? Day, null, null, ""));
        return entry;
    }

    static PointsDay Closed(DateOnly day, int result, int plus, int minus)
    {
        var closed = new PointsDay();
        closed.Apply(new PointsDayClosed(PointIds.Day(User, day), User, Now, day, result, plus, minus));
        return closed;
    }

    static ClosePointsDay Close() => new(Guid.NewGuid(), User, Day);

    [Fact]
    public void ClosingADayRecordsItsResultAndThePoolsAfterIt()
    {
        var previous = Closed(Day.AddDays(-1), 2, 20, 5);
        var events = PointsDay.Decide(null, Close(), Now, previous, [Entry(PointEntryKind.Behaviour, 7), Entry(PointEntryKind.Behaviour, -2), Entry(PointEntryKind.Spend, 4)]);
        var closed = Assert.IsType<PointsDayClosed>(Assert.Single(events));
        Assert.Equal(PointIds.Day(User, Day), closed.AggregateId);
        Assert.Equal(Day, closed.Day);
        Assert.Equal(5, closed.Result);
        Assert.Equal(21, closed.Plus);
        Assert.Equal(5, closed.Minus);
    }

    [Fact]
    public void ANegativeDayFillsTheMinusPool()
    {
        var closed = Assert.IsType<PointsDayClosed>(Assert.Single(PointsDay.Decide(null, Close(), Now, null, [Entry(PointEntryKind.Behaviour, -6)])));
        Assert.Equal(-6, closed.Result);
        Assert.Equal(0, closed.Plus);
        Assert.Equal(6, closed.Minus);
    }

    [Fact]
    public void ClosingTheSameNumbersAgainDoesNothing()
    {
        var existing = Closed(Day, 5, 5, 0);
        Assert.Empty(PointsDay.Decide(existing, Close(), Now, null, [Entry(PointEntryKind.Behaviour, 5)]));
    }

    [Fact]
    public void ReclosingWithNewNumbersReplacesTheValues()
    {
        var existing = Closed(Day, 5, 5, 0);
        var closed = Assert.IsType<PointsDayClosed>(Assert.Single(PointsDay.Decide(existing, Close(), Now, null, [Entry(PointEntryKind.Behaviour, 8)])));
        Assert.Equal(8, closed.Result);
        existing.Apply(closed);
        Assert.Equal(8, existing.Result);
        Assert.Equal(8, existing.Plus);
        Assert.Equal(Day, existing.Day);
    }

    [Fact]
    public void AGapSincePreviousSnapshotIsCoveredByTheEntriesPassedIn()
    {
        var previous = Closed(Day.AddDays(-3), 1, 5, 2);
        PointEntry[] entries =
        [
            Entry(PointEntryKind.Behaviour, 10, Day.AddDays(-2)),
            Entry(PointEntryKind.Behaviour, -4, Day.AddDays(-1)),
            Entry(PointEntryKind.Behaviour, 3),
            Entry(PointEntryKind.Behaviour, 99, Day.AddDays(1)),
        ];
        var closed = Assert.IsType<PointsDayClosed>(Assert.Single(PointsDay.Decide(null, Close(), Now, previous, entries)));
        var full = PointsLedger.Compute(entries.Where(entry => entry.Day <= Day), previous, Day.AddDays(1));
        Assert.Equal(3, closed.Result);
        Assert.Equal(full.Plus, closed.Plus);
        Assert.Equal(full.Minus, closed.Minus);
        Assert.Equal(18, closed.Plus);
        Assert.Equal(6, closed.Minus);
    }
}
