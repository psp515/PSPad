using PSPad.App.State;
using PSPad.Module.Tasks.Goals;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class GoalsDueSoonTests
{
    static readonly Guid Me = Guid.NewGuid();
    static readonly DateTimeOffset At = new(2026, 12, 20, 8, 0, 0, TimeSpan.Zero);

    static Goal Make(string name, DateOnly? due, GoalStatus status = GoalStatus.InProgress)
    {
        var id = Guid.NewGuid();
        var goal = new Goal();
        goal.ApplyAll(Goal.Decide(null, new CreateGoal(Guid.NewGuid(), Me, id, name), At));
        if (due is not null)
        {
            goal.ApplyAll(Goal.Decide(goal, new SetGoalDueDate(Guid.NewGuid(), Me, id, due), At));
        }

        if (status != GoalStatus.InProgress)
        {
            goal.ApplyAll(Goal.Decide(goal, new SetGoalStatus(Guid.NewGuid(), Me, id, status), At));
        }

        return goal;
    }

    [Fact]
    public void OnlyInProgressGoalsWithADueDateCount()
    {
        var dated = Make("Run 10k", new DateOnly(2027, 1, 10));
        var undated = Make("Read more", null);
        var achieved = Make("Move flat", new DateOnly(2027, 1, 1), GoalStatus.Achieved);

        Assert.Equal([dated], GoalsDueSoon.Pick([undated, achieved, dated]));
    }

    [Fact]
    public void NearestFirstThenByNameAndAtMostThree()
    {
        var late = Make("Z late", new DateOnly(2027, 3, 1));
        var b = Make("B", new DateOnly(2027, 1, 5));
        var a = Make("A", new DateOnly(2027, 1, 5));
        var overdue = Make("Overdue", new DateOnly(2026, 12, 1));

        Assert.Equal([overdue, a, b], GoalsDueSoon.Pick([late, b, a, overdue]));
    }

    [Fact]
    public void ADeletedGoalIsLeftOut()
    {
        var kept = Make("Run 10k", new DateOnly(2027, 1, 10));
        var deleted = Make("Move flat", new DateOnly(2027, 1, 1));
        deleted.ApplyAll(Goal.Decide(deleted, new DeleteGoal(Guid.NewGuid(), Me, deleted.Id), At));

        Assert.Equal([kept], GoalsDueSoon.Pick([deleted, kept]));
    }
}
