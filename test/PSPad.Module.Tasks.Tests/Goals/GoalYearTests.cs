using PSPad.Module.Tasks.Goals;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Tasks.Tests.Goals;

[UnitTest]
public class GoalYearTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly DateOnly Today = new(2026, 12, 22);
    static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");

    [Fact]
    public void AGoalDueNextYearBelongsToNextYearEvenWhileWorkedOnNow()
    {
        var goal = Created(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero), dueOn: new DateOnly(2027, 6, 30));

        Assert.Equal(2027, GoalYear.Of(goal, Warsaw, Today));
    }

    [Fact]
    public void AGoalStillInProgressAfterItsYearStaysInThatYear()
    {
        var goal = Created(new DateTimeOffset(2025, 1, 10, 8, 0, 0, TimeSpan.Zero), dueOn: new DateOnly(2025, 12, 15));

        Assert.Equal(GoalStatus.InProgress, goal.Status);
        Assert.Equal(2025, GoalYear.Of(goal, Warsaw, Today));
    }

    [Fact]
    public void AGoalWithNoDueDateBelongsToTheYearItWasCreatedInTheUsersZone()
    {
        var goal = Created(new DateTimeOffset(2025, 12, 31, 23, 30, 0, TimeSpan.Zero));

        Assert.Equal(2026, GoalYear.Of(goal, Warsaw, Today));
        Assert.Equal(2025, GoalYear.Of(goal, TimeZoneInfo.Utc, Today));
    }

    [Fact]
    public void AGoalWithNeitherDateBelongsToTheCurrentYear()
    {
        Assert.Equal(2026, GoalYear.Of(new Goal(), Warsaw, Today));
    }

    [Fact]
    public void TheYearsAreThoseWithGoalsPlusTheCurrentAndNextOneInOrder()
    {
        var goals = new[]
        {
            Created(new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero), dueOn: new DateOnly(2028, 1, 1)),
            Created(new DateTimeOffset(2024, 5, 5, 8, 0, 0, TimeSpan.Zero)),
            Created(new DateTimeOffset(2024, 6, 5, 8, 0, 0, TimeSpan.Zero), dueOn: new DateOnly(2024, 9, 1)),
            Deleted(Created(new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero), dueOn: new DateOnly(2030, 1, 1)))
        };

        Assert.Equal(new[] { 2024, 2026, 2027, 2028 }, GoalYear.Years(goals, Warsaw, Today));
    }

    internal static Goal Created(DateTimeOffset at, DateOnly? dueOn = null, GoalStatus status = GoalStatus.InProgress)
    {
        var goal = new Goal();
        var id = Guid.NewGuid();
        goal.ApplyAll(Goal.Decide(null, new CreateGoal(Guid.NewGuid(), User, id, "Goal"), at));

        if (dueOn is { } due)
        {
            goal.ApplyAll(Goal.Decide(goal, new SetGoalDueDate(Guid.NewGuid(), User, id, due), at));
        }

        if (status != GoalStatus.InProgress)
        {
            goal.ApplyAll(Goal.Decide(goal, new SetGoalStatus(Guid.NewGuid(), User, id, status), at));
        }

        return goal;
    }

    internal static Goal Deleted(Goal goal)
    {
        goal.ApplyAll(Goal.Decide(goal, new DeleteGoal(Guid.NewGuid(), User, goal.Id), new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)));
        return goal;
    }
}
