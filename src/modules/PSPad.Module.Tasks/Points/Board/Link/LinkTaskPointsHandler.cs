using PSPad.Abstractions;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.Module.Tasks.Points;

public sealed class LinkTaskPointsHandler(
    IDocumentStore<PointsBoard> boards,
    IDocumentStore<TodoTask> tasks,
    IUnitOfWork work,
    IClock clock) : ICommandHandler<LinkTaskPoints>
{
    public async Task<CommandResult> HandleAsync(LinkTaskPoints command, CancellationToken ct)
    {
        var existing = await boards.LoadAsync(PointIds.Board(command.UserId), ct);
        var task = await tasks.LoadAsync(command.TaskId, ct);

        try
        {
            var events = PointsBoard.Decide(existing, command, clock.UtcNow, task);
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
