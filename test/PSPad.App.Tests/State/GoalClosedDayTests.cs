using PSPad.App.State;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class GoalClosedDayTests
{
    static readonly TimeZoneInfo Warsaw = LocalToday.Zone("Europe/Warsaw");

    [Fact]
    public void TheClosingDayIsTheDayInTheUsersZone()
    {
        var closedAt = new DateTimeOffset(2026, 12, 11, 23, 30, 0, TimeSpan.Zero);

        Assert.Equal(new DateOnly(2026, 12, 12), GoalClosedDay.Of(closedAt, Warsaw));
    }

    [Fact]
    public void AClosingDayThisYearLeavesTheYearOut()
    {
        var text = GoalClosedDay.Text(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 24));

        Assert.DoesNotContain("2026", text);
        Assert.Contains("12", text);
    }

    [Fact]
    public void AClosingDayInAnotherYearShowsTheYear()
    {
        var text = GoalClosedDay.Text(new DateOnly(2025, 12, 12), new DateOnly(2026, 1, 3));

        Assert.EndsWith("2025", text);
    }
}
