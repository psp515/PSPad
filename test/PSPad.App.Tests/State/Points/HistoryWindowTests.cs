using PSPad.App.State.Points;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Points;

[UnitTest]
public class HistoryWindowTests
{
    static readonly DateOnly Today = new(2026, 12, 21);

    static HistoryDay Day(int daysAgo, int entries) =>
        new(Today.AddDays(-daysAgo), entries, Math.Max(entries, 0), 0, [.. Enumerable.Range(0, entries).Select(_ => new PointEntry())]);

    [Fact]
    public void Recent_days_are_the_last_seven_with_entries()
    {
        IReadOnlyList<HistoryDay> days = [Day(0, 2), Day(1, 1), Day(6, 3), Day(7, 1), Day(30, 2)];

        Assert.Equal([Today, Today.AddDays(-1), Today.AddDays(-6)], HistoryWindow.Recent(days, Today).Select(day => day.Day));
        Assert.Equal([Today.AddDays(-7), Today.AddDays(-30)], HistoryWindow.Older(days, Today).Select(day => day.Day));
    }

    [Fact]
    public void Today_without_entries_is_hidden()
    {
        IReadOnlyList<HistoryDay> days = [Day(0, 0), Day(2, 1)];

        Assert.Equal([Today.AddDays(-2)], HistoryWindow.Recent(days, Today).Select(day => day.Day));
    }
}
