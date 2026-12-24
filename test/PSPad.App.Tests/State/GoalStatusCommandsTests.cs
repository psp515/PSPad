using PSPad.App.State;
using PSPad.Module.Tasks.Goals;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class GoalStatusCommandsTests
{
    static readonly Guid Me = Guid.NewGuid();
    static readonly DateTimeOffset At = new(2026, 12, 24, 8, 0, 0, TimeSpan.Zero);

    static Goal Make(GoalStatus status = GoalStatus.InProgress)
    {
        var id = Guid.NewGuid();
        var goal = new Goal();
        goal.ApplyAll(Goal.Decide(null, new CreateGoal(Guid.NewGuid(), Me, id, "Run 10k"), At));
        if (status != GoalStatus.InProgress)
        {
            goal.ApplyAll(Goal.Decide(goal, new SetGoalStatus(Guid.NewGuid(), Me, id, status), At));
        }

        return goal;
    }

    [Fact]
    public void ClosingSetsTheStatusOnlyOnGoalsThatDifferFromIt()
    {
        var open = Make();
        var missed = Make(GoalStatus.NotAchieved);

        var commands = GoalStatusCommands.Change([open, missed], GoalStatus.NotAchieved, Me);

        var set = Assert.IsType<SetGoalStatus>(Assert.Single(commands));
        Assert.Equal((open.Id, GoalStatus.NotAchieved, Me), (set.GoalId, set.Status, set.UserId));
    }

    [Fact]
    public void ChangingToInProgressReopensTheGoal()
    {
        var achieved = Make(GoalStatus.Achieved);

        var commands = GoalStatusCommands.Change([achieved], GoalStatus.InProgress, Me);

        Assert.Equal(achieved.Id, Assert.IsType<ReopenGoal>(Assert.Single(commands)).GoalId);
    }

    [Fact]
    public void RestoringPutsEachChangedGoalBackToTheStatusItHadBefore()
    {
        var open = Make();
        var achieved = Make(GoalStatus.Achieved);
        var missed = Make(GoalStatus.NotAchieved);

        var commands = GoalStatusCommands.Restore([open, achieved, missed], GoalStatus.NotAchieved, Me);

        Assert.Collection(commands,
            command => Assert.Equal(open.Id, Assert.IsType<ReopenGoal>(command).GoalId),
            command =>
            {
                var set = Assert.IsType<SetGoalStatus>(command);
                Assert.Equal((achieved.Id, GoalStatus.Achieved), (set.GoalId, set.Status));
            });
    }
}
