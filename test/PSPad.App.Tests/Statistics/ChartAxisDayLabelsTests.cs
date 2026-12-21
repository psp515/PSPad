using System.Globalization;
using PSPad.App.Statistics;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.Statistics;

[UnitTest]
public class ChartAxisDayLabelsTests
{
    static readonly DateOnly Last = new(2026, 12, 21);
    static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");
    static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    [Theory]
    [InlineData(30, 6)]
    [InlineData(90, 6)]
    [InlineData(365, 6)]
    [InlineData(30, 3)]
    [InlineData(365, 3)]
    public void NoMoreLabelsThanAskedAndTheLastDayIsAlwaysLabelled(int days, int most)
    {
        var labels = ChartAxis.DayLabels(Days(days), day => day, most, culture: English);

        Assert.Equal(days, labels.Length);
        Assert.InRange(labels.Count(label => label.Length > 0), 2, most);
        Assert.NotEqual("", labels[^1]);
    }

    [Fact]
    public void ShortRangesReadAsDayAndMonthName()
    {
        var labels = ChartAxis.DayLabels(Days(30), day => day, culture: English);

        Assert.Equal("21 Dec", labels[^1]);
        Assert.All(labels.Where(label => label.Length > 0), label => Assert.Matches(@"^\d{1,2} [A-Z][a-z]{2}$", label));
    }

    [Fact]
    public void TheMonthNameFollowsTheCulture() =>
        Assert.Equal("21 gru", ChartAxis.DayLabels(Days(30), day => day, culture: Polish)[^1]);

    [Fact]
    public void AYearReadsAsMonthAndYear() =>
        Assert.Equal("Dec 2026", ChartAxis.DayLabels(Days(365), day => day, culture: English)[^1]);

    [Fact]
    public void WeeksSpanningAYearAreLabelledByMonth()
    {
        var weeks = Enumerable.Range(0, 53).Select(week => Last.AddDays(-7 * (52 - week))).ToArray();

        var labels = ChartAxis.DayLabels(weeks, week => week, formatOverRange: 364, culture: English);

        Assert.Equal("Dec 2026", labels[^1]);
    }

    [Fact]
    public void OnePointIsLabelled() =>
        Assert.Equal(["21 Dec"], ChartAxis.DayLabels(Days(1), day => day, culture: English));

    [Fact]
    public void NoPointsMeansNoLabels() =>
        Assert.Empty(ChartAxis.DayLabels(Array.Empty<DateOnly>(), day => day));

    static DateOnly[] Days(int count) =>
        [.. Enumerable.Range(0, count).Select(index => Last.AddDays(index - (count - 1)))];
}
