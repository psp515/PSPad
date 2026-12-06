using PSPad.Abstractions;
using PSPad.Module.Tasks.Points;
using PSPad.Module.Tasks.Tasks;
using PSPad.Module.Tasks.Tests.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Tasks.Tests.Points;

[UnitTest]
public class TaskPointsTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly Guid Stranger = Guid.Parse("22222222-2222-2222-2222-222222222222");
    static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    static readonly DateOnly Today = new(2026, 12, 1);

    static PointsBoard LinkedBoard(Guid owner, TodoTask task, int points)
    {
        var board = new PointsBoard();
        board.ApplyAll(PointsBoard.Decide(null, new LinkTaskPoints(Guid.NewGuid(), owner, task.Id, points), Now, task));
        return board;
    }

    static IReadOnlyList<DomainEvent> Completed(TodoTask task) =>
        [new TaskCompleted(task.Id, task.UserId, Now, task.Name, task.ListId, null)];

    static IReadOnlyList<DomainEvent> Ticked(TodoTask task, bool completed) =>
        [new OccurrenceCompleted(task.Id, task.UserId, Now, Today, completed, task.Name, task.ListId)];

    [Fact]
    public void ACompletedLinkedTaskRecordsItsValueForTheDay()
    {
        var task = TodoTaskTests.Existing();
        var board = LinkedBoard(task.UserId, task, 20);

        var entry = Assert.IsType<PointEntryRecorded>(Assert.Single(
            TaskPoints.For(board, task.UserId, task.Id, null, Today, false, Completed(task), Now)));

        Assert.Equal(PointEntryKind.Task, entry.Kind);
        Assert.Equal(20, entry.Points);
        Assert.Equal(Today, entry.Day);
        Assert.Equal(PointIds.TaskEntry(task.UserId, task.Id, null), entry.AggregateId);
    }

    [Fact]
    public void ATickedOccurrenceRecordsUnderItsOwnId()
    {
        var task = TodoTaskTests.Existing();
        var board = LinkedBoard(task.UserId, task, 5);

        var entry = Assert.IsType<PointEntryRecorded>(Assert.Single(
            TaskPoints.For(board, task.UserId, task.Id, Today, Today, false, Ticked(task, true), Now)));

        Assert.Equal(PointIds.TaskEntry(task.UserId, task.Id, Today), entry.AggregateId);
    }

    [Fact]
    public void ATaskWithoutALinkRecordsNothing()
    {
        var task = TodoTaskTests.Existing();
        var other = TodoTaskTests.Existing();
        var board = LinkedBoard(task.UserId, other, 5);

        Assert.Empty(TaskPoints.For(board, task.UserId, task.Id, null, Today, false, Completed(task), Now));
        Assert.Empty(TaskPoints.For(null, task.UserId, task.Id, null, Today, false, Completed(task), Now));
    }

    [Fact]
    public void WithoutACompletionNothingIsRecorded()
    {
        var task = TodoTaskTests.Existing();
        var board = LinkedBoard(task.UserId, task, 5);

        Assert.Empty(TaskPoints.For(board, task.UserId, task.Id, Today, Today, false, Ticked(task, false), Now));
        Assert.Empty(TaskPoints.For(board, task.UserId, task.Id, null, Today, false, [], Now));
    }

    [Fact]
    public void AnEntryAlreadyRecordedIsNotRecordedAgain()
    {
        var task = TodoTaskTests.Existing();
        var board = LinkedBoard(task.UserId, task, 5);

        Assert.Empty(TaskPoints.For(board, task.UserId, task.Id, null, Today, true, Completed(task), Now));
    }

    [Fact]
    public void AnotherUsersBoardRecordsNothing()
    {
        var task = TodoTaskTests.Existing();
        var board = LinkedBoard(task.UserId, task, 5);

        Assert.Empty(TaskPoints.For(board, Stranger, task.Id, null, Today, false, Completed(task), Now));
    }

    [Theory]
    [InlineData(-32)]
    [InlineData(2)]
    [InlineData(-400)]
    public void ADayOutsideTheWindowFallsBackToTheUtcDate(int offset)
    {
        var task = TodoTaskTests.Existing();
        var board = LinkedBoard(task.UserId, task, 20);

        var entry = Assert.IsType<PointEntryRecorded>(Assert.Single(
            TaskPoints.For(board, task.UserId, task.Id, null, Today.AddDays(offset), false, Completed(task), Now)));

        Assert.Equal(Today, entry.Day);
    }

    [Theory]
    [InlineData(-31)]
    [InlineData(1)]
    public void ADayAtTheEdgeOfTheWindowIsKept(int offset)
    {
        var task = TodoTaskTests.Existing();
        var board = LinkedBoard(task.UserId, task, 20);

        var entry = Assert.IsType<PointEntryRecorded>(Assert.Single(
            TaskPoints.For(board, task.UserId, task.Id, null, Today.AddDays(offset), false, Completed(task), Now)));

        Assert.Equal(Today.AddDays(offset), entry.Day);
    }
}
