using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class UnlinkTaskPointsHandler(IDocumentStore<PointsBoard> boards, IUnitOfWork work, IClock clock)
    : ICommandHandler<UnlinkTaskPoints>
{
    public async Task<CommandResult> HandleAsync(UnlinkTaskPoints command, CancellationToken ct)
    {
        var board = await boards.LoadAsync(PointIds.Board(command.UserId), ct);

        try
        {
            var events = PointsBoard.Decide(board, command, clock.UtcNow, null);
            board?.ApplyAll(events);
            if (board is not null)
            {
                work.Stage(board, events);
            }

            await work.CommitAsync(command.CommandId, command.UserId, ct);
            return CommandResult.Ok();
        }
        catch (DomainRejectedException rejection)
        {
            return CommandResult.Rejected(rejection);
        }
    }
}
