using PSPad.App.State;
using PSPad.Module.Tasks.Recurrence;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class SkipChoiceTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly DateOnly Today = new(2026, 9, 12);
    static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;

    [Fact]
    public void AnOpenRepeatTodayCanBeSkipped() =>
        Assert.Equal(SkipAction.Skip, SkipChoice.For(Daily(), Today));

    [Fact]
    public void ASkippedRepeatTodayCanBeUndone()
    {
        var task = Daily();
        task.ApplyAll(TodoTask.Decide(task, new SkipOccurrence(Guid.NewGuid(), User, task.Id, Today, true), At));

        Assert.Equal(SkipAction.Undo, SkipChoice.For(task, Today));
    }

    [Fact]
    public void ADoneRepeatTodayOffersNoSkip()
    {
        var task = Daily();
        task.ApplyAll(TodoTask.Decide(task, new CompleteOccurrence(Guid.NewGuid(), User, task.Id, Today, true), At));

        Assert.Equal(SkipAction.None, SkipChoice.For(task, Today));
    }

    [Fact]
    public void ARepeatNotFallingTodayOffersNoSkip() =>
        Assert.Equal(SkipAction.None, SkipChoice.For(Daily(startsOn: Today.AddDays(1)), Today));

    static TodoTask Daily(DateOnly? startsOn = null)
    {
        var task = new TodoTask();
        task.Apply(new TaskCreated(Guid.NewGuid(), User, At, Guid.NewGuid(), "Stretch"));
        task.ApplyAll(TodoTask.Decide(
            task, new SetTaskRecurrence(Guid.NewGuid(), User, task.Id, RecurrenceRule.Daily(startsOn ?? Today.AddDays(-7))), At));
        return task;
    }
}
