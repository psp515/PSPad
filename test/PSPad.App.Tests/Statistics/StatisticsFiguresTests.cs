using PSPad.App.Statistics;
using PSPad.Contracts;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.Statistics;

[UnitTest]
public class StatisticsFiguresTests
{
    static readonly DateOnly Today = new(2026, 12, 21);

    [Fact]
    public void TheFiguresComeFromTheTilesAndTheOpenTasksLine()
    {
        var figures = StatisticsFigures.Of(Overview(
            new StatisticsTilesView(4, 3, 27, -3),
            completions: [(2, 1), (3, 1)],
            outstanding: [44, 41]));

        Assert.Equal(4, figures.DoneToday);
        Assert.Equal(1, figures.DoneTodayVersusYesterday);
        Assert.Equal(3, figures.AddedToday);
        Assert.Equal(27, figures.DoneInSevenDays);
        Assert.Equal(27 / 7.0, figures.DonePerDay, 3);
        Assert.Equal(41, figures.OpenTasks);
        Assert.Equal(-3, figures.OpenChange);
        Assert.Equal(Today.AddDays(-1), figures.OpenSince);
    }

    [Fact]
    public void WithoutAYesterdayThereIsNoComparison()
    {
        var figures = StatisticsFigures.Of(Overview(new StatisticsTilesView(1, 0, 1, 0), completions: [(1, 0)], outstanding: []));

        Assert.Null(figures.DoneTodayVersusYesterday);
        Assert.Equal(0, figures.OpenTasks);
        Assert.Null(figures.OpenSince);
    }

    [Theory]
    [InlineData(3, "+3")]
    [InlineData(0, "0")]
    [InlineData(-4, "−4")]
    public void ChangesShowTheirSign(int change, string text) => Assert.Equal(text, StatisticsFigures.Signed(change));

    [Fact]
    public void GoalsAreRankedByCountAndEmptyWhenNothingWasDone()
    {
        GoalTotalView[] goals = [new(null, "No goal", 1), new(Guid.NewGuid(), "Run 10k", 3), new(Guid.NewGuid(), "Release", 0)];

        Assert.Equal(["Run 10k", "No goal"], StatisticsFigures.Ranked(goals).Select(goal => goal.Name));
        Assert.Empty(StatisticsFigures.Ranked([new GoalTotalView(null, "No goal", 0)]));
    }

    static StatisticsOverview Overview(
        StatisticsTilesView tiles, (int Planned, int Unplanned)[] completions, int[] outstanding) =>
        new(
            tiles,
            [.. completions.Select((day, index) => new DailyCompletionsView(Today.AddDays(index - completions.Length + 1), day.Planned, day.Unplanned))],
            [],
            [.. outstanding.Select((count, index) => new DailyCountView(Today.AddDays(index - outstanding.Length + 1), count))],
            [],
            [],
            []);
}
