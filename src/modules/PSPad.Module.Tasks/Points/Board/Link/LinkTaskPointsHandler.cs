using PSPad.Abstractions;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.Module.Tasks.Points;

public sealed class LinkTaskPointsHandler(
    IDocumentStore<PointsBoard> boards,
    IDocumentStore<TodoTask> tasks,
    IDocumentStore<TaskList> lists,
    IUnitOfWork work,
    IClock clock) : ICommandHandler<LinkTaskPoints>
{
    public async Task<CommandResult> HandleAsync(LinkTaskPoints command, CancellationToken ct)
    {
        var existing = await boards.LoadAsync(PointIds.Board(command.UserId), ct);
        var task = await tasks.LoadAsync(command.TaskId, ct);

        try
        {
            var access = await lists.AccessAsync(task?.ListId, command.UserId, ct);
            var events = PointsBoard.Decide(existing, command, clock.UtcNow, task, access);
            var board = existing ?? new PointsBoard();
            board.ApplyAll(events);
            work.Stage(board, events);
            await work.CommitAsync(command.CommandId, command.UserId, ct);
            return CommandResult.Ok();
        }
        catch (DomainRejectedException rejection)
        {
            return CommandResult.Rejected(rejection);
        }
    }
}
