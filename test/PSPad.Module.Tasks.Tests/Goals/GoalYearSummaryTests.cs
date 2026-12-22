using PSPad.Module.Tasks.Goals;
using PSPad.TestInfrastructure;
using static PSPad.Module.Tasks.Tests.Goals.GoalYearTests;

namespace PSPad.Module.Tasks.Tests.Goals;

[UnitTest]
public class GoalYearSummaryTests
{
    static readonly DateOnly Today = new(2026, 12, 22);
    static readonly DateTimeOffset At = new(2026, 2, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AYearCountsOnlyItsOwnLiveGoalsByStatus()
    {
        var goals = new[]
        {
            Created(At, new DateOnly(2026, 3, 1), GoalStatus.Achieved),
            Created(At, new DateOnly(2026, 4, 1), GoalStatus.Achieved),
            Created(At, new DateOnly(2026, 5, 1), GoalStatus.NotAchieved),
            Created(At),
            Created(At, new DateOnly(2027, 1, 1), GoalStatus.Achieved),
            Deleted(Created(At, new DateOnly(2026, 6, 1), GoalStatus.Achieved))
        };

        var summary = GoalYearSummary.For(goals, 2026, TimeZoneInfo.Utc, Today);

        Assert.Equal(new GoalYearSummary(Achieved: 2, NotAchieved: 1, InProgress: 1), summary);
        Assert.Equal(4, summary.Total);
    }

    [Fact]
    public void AYearWithNoGoalsCountsNothing()
    {
        Assert.Equal(0, GoalYearSummary.For([], 2020, TimeZoneInfo.Utc, Today).Total);
    }
}
