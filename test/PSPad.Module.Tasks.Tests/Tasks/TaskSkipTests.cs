using PSPad.Abstractions;
using PSPad.Module.Tasks.Recurrence;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Tasks.Tests.Tasks;

[UnitTest]
public class TaskSkipTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly DateTimeOffset Now = new(2026, 9, 12, 8, 0, 0, TimeSpan.Zero);
    static readonly DateOnly Today = new(2026, 9, 12);

    [Fact]
    public void SkippingTodayRecordsTheDayAndLeavesItOpenNoLonger()
    {
        var task = Daily();

        var events = TodoTask.Decide(task, Skip(task, Today, true), Now);
        task.ApplyAll(events);

        var skipped = Assert.IsType<OccurrenceSkipped>(Assert.Single(events));
        Assert.Equal(Today, skipped.Day);
        Assert.Contains(Today, task.SkippedDays);
        Assert.False(task.OpenOn(Today));
        Assert.DoesNotContain(Today, task.CompletedDays);
    }

    [Fact]
    public void UndoingASkipOpensTheDayAgain()
    {
        var task = Daily();
        task.ApplyAll(TodoTask.Decide(task, Skip(task, Today, true), Now));

        task.ApplyAll(TodoTask.Decide(task, Skip(task, Today, false), Now));

        Assert.Empty(task.SkippedDays);
        Assert.True(task.OpenOn(Today));
    }

    [Fact]
    public void SkippingASkippedDayAgainChangesNothing()
    {
        var task = Daily();
        task.ApplyAll(TodoTask.Decide(task, Skip(task, Today, true), Now));

        Assert.Empty(TodoTask.Decide(task, Skip(task, Today, true), Now));
    }

    [Fact]
    public void SkippingATaskThatDoesNotRepeatIsRejected()
    {
        var task = TodoTaskTests.Existing();

        var rejection = Assert.Throws<DomainRejectedException>(() => TodoTask.Decide(task, Skip(task, Today, true), Now));

        Assert.Equal("That task does not repeat.", rejection.Message);
    }

    [Fact]
    public void SkippingADayTheTaskDoesNotFallOnIsRejected()
    {
        var task = Daily();
        task.ApplyAll(TodoTask.Decide(task, new SetTaskDueDate(Guid.NewGuid(), User, task.Id, Today), Now));

        var rejection = Assert.Throws<DomainRejectedException>(
            () => TodoTask.Decide(task, Skip(task, Today.AddDays(1), true), Now));

        Assert.Equal("That task does not repeat on that day.", rejection.Message);
    }

    [Fact]
    public void SkippingADoneDayIsRejected()
    {
        var task = Daily();
        task.ApplyAll(TodoTask.Decide(task, Tick(task, Today, true), Now));

        var rejection = Assert.Throws<DomainRejectedException>(() => TodoTask.Decide(task, Skip(task, Today, true), Now));

        Assert.Equal("That day is already done.", rejection.Message);
    }

    [Fact]
    public void TickingASkippedDayClearsTheSkipAndCompletesIt()
    {
        var task = Daily();
        task.ApplyAll(TodoTask.Decide(task, Skip(task, Today, true), Now));

        var events = TodoTask.Decide(task, Tick(task, Today, true), Now);
        task.ApplyAll(events);

        Assert.Collection(events,
            first => Assert.False(Assert.IsType<OccurrenceSkipped>(first).Skipped),
            second => Assert.True(Assert.IsType<OccurrenceCompleted>(second).Completed));
        Assert.Empty(task.SkippedDays);
        Assert.Contains(Today, task.CompletedDays);
    }

    [Fact]
    public void ARepeatThatStopsForgetsItsSkippedDays()
    {
        var task = Daily();
        task.ApplyAll(TodoTask.Decide(task, Skip(task, Today, true), Now));

        task.ApplyAll(TodoTask.Decide(task, new SetTaskRecurrence(Guid.NewGuid(), User, task.Id, null), Now));

        Assert.Empty(task.SkippedDays);
    }

    static SkipOccurrence Skip(TodoTask task, DateOnly day, bool skipped) =>
        new(Guid.NewGuid(), User, task.Id, day, skipped);

    static CompleteOccurrence Tick(TodoTask task, DateOnly day, bool completed) =>
        new(Guid.NewGuid(), User, task.Id, day, completed);

    static TodoTask Daily()
    {
        var task = TodoTaskTests.Existing();
        task.ApplyAll(TodoTask.Decide(
            task, new SetTaskRecurrence(Guid.NewGuid(), User, task.Id, RecurrenceRule.Daily(Today.AddDays(-7))), Now));
        return task;
    }
}
