using PSPad.Abstractions;
using PSPad.Module.Tasks.Points;
using PSPad.Module.Tasks.Tasks;
using PSPad.Module.Tasks.Tests.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Tasks.Tests.Points;

[UnitTest]
public class PointsBoardTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly Guid Stranger = Guid.Parse("22222222-2222-2222-2222-222222222222");
    static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    const string Worth = "A task is worth −1000 to 1000 points, never 0.";

    static PointsBoard Linked(TodoTask task, int points)
    {
        var board = new PointsBoard();
        board.ApplyAll(PointsBoard.Decide(null, new LinkTaskPoints(Guid.NewGuid(), User, task.Id, points), Now, task));
        return board;
    }

    [Fact]
    public void LinkingCreatesTheBoardWithTheValue()
    {
        var task = TodoTaskTests.Existing();
        var board = Linked(task, 5);
        Assert.Equal(PointIds.Board(User), board.Id);
        Assert.Equal(User, board.UserId);
        Assert.Equal(5, board.ValueOf(task.Id));
        Assert.Equal(5, board.Tasks[task.Id]);
    }

    [Fact]
    public void LinkingTheSameValueAgainChangesNothing()
    {
        var task = TodoTaskTests.Existing();
        var board = Linked(task, 5);
        Assert.Empty(PointsBoard.Decide(board, new LinkTaskPoints(Guid.NewGuid(), User, task.Id, 5), Now, task));
    }

    [Fact]
    public void ChangingTheValueRaisesOneEvent()
    {
        var task = TodoTaskTests.Existing();
        var board = Linked(task, 5);
        var events = PointsBoard.Decide(board, new LinkTaskPoints(Guid.NewGuid(), User, task.Id, -3), Now, task);
        board.ApplyAll(events);
        Assert.Single(events);
        Assert.Equal(-3, board.ValueOf(task.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    [InlineData(-1001)]
    public void AValueOutsideTheRangeOrZeroIsRejected(int points)
    {
        var task = TodoTaskTests.Existing();
        var rejection = Assert.Throws<DomainRejectedException>(() =>
            PointsBoard.Decide(null, new LinkTaskPoints(Guid.NewGuid(), User, task.Id, points), Now, task));
        Assert.Equal(Worth, rejection.Message);
    }

    [Fact]
    public void ADeletedTaskCannotBeLinked()
    {
        var task = TodoTaskTests.Existing();
        task.ApplyAll(TodoTask.Decide(task, new DeleteTask(Guid.NewGuid(), User, task.Id), Now));
        AssertGone(task);
    }

    [Fact]
    public void AMissingTaskCannotBeLinked() => AssertGone(null);

    [Fact]
    public void ASomebodyElsesTaskCannotBeLinked()
    {
        var task = TodoTaskTests.Existing();
        var rejection = Assert.Throws<DomainRejectedException>(() =>
            PointsBoard.Decide(null, new LinkTaskPoints(Guid.NewGuid(), Stranger, task.Id, 5), Now, task));
        Assert.Equal("That task no longer exists.", rejection.Message);
    }

    [Fact]
    public void ASomebodyElsesBoardIsRejectedOnLink()
    {
        var task = TodoTaskTests.Existing();
        var board = ForeignBoard();
        var rejection = Assert.Throws<DomainRejectedException>(() =>
            PointsBoard.Decide(board, new LinkTaskPoints(Guid.NewGuid(), User, task.Id, 5), Now, task));
        Assert.Equal("That board is not yours.", rejection.Message);
    }

    [Fact]
    public void ASomebodyElsesBoardIsRejectedOnUnlink()
    {
        var rejection = Assert.Throws<DomainRejectedException>(() =>
            PointsBoard.Decide(ForeignBoard(), new UnlinkTaskPoints(Guid.NewGuid(), User, Guid.NewGuid()), Now, null));
        Assert.Equal("That board is not yours.", rejection.Message);
    }

    static PointsBoard ForeignBoard()
    {
        var board = new PointsBoard();
        board.Apply(new TaskPointsLinked(PointIds.Board(Stranger), Stranger, Now, Guid.NewGuid(), 5));
        return board;
    }

    [Fact]
    public void UnlinkingRemovesTheTask()
    {
        var task = TodoTaskTests.Existing();
        var board = Linked(task, 5);
        board.ApplyAll(PointsBoard.Decide(board, new UnlinkTaskPoints(Guid.NewGuid(), User, task.Id), Now, null));
        Assert.Null(board.ValueOf(task.Id));
        Assert.Empty(board.Tasks);
    }

    [Fact]
    public void UnlinkingATaskThatIsNotLinkedChangesNothing()
    {
        var task = TodoTaskTests.Existing();
        Assert.Empty(PointsBoard.Decide(null, new UnlinkTaskPoints(Guid.NewGuid(), User, task.Id), Now, null));
        Assert.Empty(PointsBoard.Decide(Linked(task, 5), new UnlinkTaskPoints(Guid.NewGuid(), User, Guid.NewGuid()), Now, null));
    }

    [Fact]
    public void PointIdsAreDeterministicAndDistinct()
    {
        var task = Guid.NewGuid();
        var day = new DateOnly(2026, 12, 1);
        Assert.Equal(PointIds.Board(User), PointIds.Board(User));
        Assert.NotEqual(PointIds.Board(User), PointIds.Board(Stranger));
        Assert.Equal(PointIds.TaskEntry(User, task, day), PointIds.TaskEntry(User, task, day));
        Assert.NotEqual(PointIds.TaskEntry(User, task, day), PointIds.TaskEntry(User, task, day.AddDays(1)));
        Assert.NotEqual(PointIds.TaskEntry(User, task, null), PointIds.TaskEntry(User, task, day));
        Assert.NotEqual(PointIds.TaskEntry(User, task, day), PointIds.TaskEntry(Stranger, task, day));
        Assert.Equal(PointIds.Day(User, day), PointIds.Day(User, day));
        Assert.NotEqual(PointIds.Day(User, day), PointIds.Day(User, day.AddDays(1)));
        Assert.NotEqual(PointIds.Day(User, day), PointIds.Day(Stranger, day));
    }

    static void AssertGone(TodoTask? task)
    {
        var rejection = Assert.Throws<DomainRejectedException>(() =>
            PointsBoard.Decide(null, new LinkTaskPoints(Guid.NewGuid(), User, task?.Id ?? Guid.NewGuid(), 5), Now, task));
        Assert.Equal("That task no longer exists.", rejection.Message);
    }
}
