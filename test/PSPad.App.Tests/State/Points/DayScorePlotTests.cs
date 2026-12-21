using PSPad.App.State.Points;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Points;

[UnitTest]
public class DayScorePlotTests
{
    static readonly DateOnly Today = new(2026, 12, 21);

    static DayScorePlot Plot(int range, params (int DaysAgo, int Result)[] days) =>
        DayScorePlot.From([.. days.Select(day => new DayResult(Today.AddDays(-day.DaysAgo), day.Result))], Today, range);

    [Fact]
    public void A_range_with_one_scored_day_is_not_enough_to_draw()
    {
        var plot = Plot(14, (0, 3));

        Assert.False(plot.HasEnoughData);
    }

    [Fact]
    public void A_range_with_only_zero_days_is_not_enough_to_draw()
    {
        var plot = Plot(14, (1, 0), (2, 0), (3, 0));

        Assert.False(plot.HasEnoughData);
    }

    [Fact]
    public void Two_scored_days_in_the_range_are_enough_to_draw()
    {
        var plot = Plot(14, (1, 3), (2, -2));

        Assert.True(plot.HasEnoughData);
    }

    [Fact]
    public void Days_before_the_range_do_not_count()
    {
        var plot = Plot(14, (1, 3), (20, 5));

        Assert.False(plot.HasEnoughData);
    }

    [Fact]
    public void Each_non_zero_day_gets_one_bar_and_today_is_marked()
    {
        var plot = Plot(14, (0, 2), (1, -4), (2, 0));

        Assert.Equal([Today.AddDays(-1), Today], plot.Bars.Select(bar => bar.Day));
        Assert.True(plot.Bars.Single(bar => bar.Day == Today).IsToday);
        Assert.True(plot.Bars.Single(bar => bar.Day == Today).Up);
        Assert.False(plot.Bars.Single(bar => bar.Day != Today).Up);
    }

    [Fact]
    public void Bars_grow_up_from_the_zero_line_when_positive_and_down_when_negative()
    {
        var plot = Plot(14, (1, 6), (2, -3));

        var up = plot.Bars.Single(bar => bar.Result == 6);
        var down = plot.Bars.Single(bar => bar.Result == -3);
        Assert.Equal(plot.Baseline, up.Y + up.Height, 6);
        Assert.Equal(plot.Baseline, down.Y, 6);
        Assert.Equal(up.Height, down.Height * 2, 6);
    }

    [Fact]
    public void The_y_ticks_are_the_highest_score_zero_and_the_lowest_score()
    {
        var plot = Plot(14, (1, 6), (2, -3));

        Assert.Equal([6, 0, -3], plot.Ticks.Select(tick => tick.Value));
        Assert.Equal(plot.Baseline / DayScorePlot.Height, plot.Ticks[1].Top, 6);
    }

    [Fact]
    public void Without_negative_days_zero_is_the_bottom_tick()
    {
        var plot = Plot(14, (1, 6), (2, 2));

        Assert.Equal([6, 0], plot.Ticks.Select(tick => tick.Value));
    }

    [Fact]
    public void The_x_labels_are_the_first_middle_and_last_day_of_the_range()
    {
        var plot = Plot(30, (1, 6), (2, 2));

        Assert.Equal([Today.AddDays(-29), Today.AddDays(-14), Today], plot.AxisDays);
    }
}
