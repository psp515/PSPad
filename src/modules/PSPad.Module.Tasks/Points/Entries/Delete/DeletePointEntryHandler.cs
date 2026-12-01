using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class DeletePointEntryHandler(IDocumentStore<PointEntry> store, IUnitOfWork work, IClock clock)
    : ICommandHandler<DeletePointEntry>
{
    public async Task<CommandResult> HandleAsync(DeletePointEntry command, CancellationToken ct)
    {
        var existing = await store.LoadAsync(command.EntryId, ct);

        try
        {
            var events = PointEntry.Decide(existing, command, clock.UtcNow);
            var entry = existing ?? new PointEntry();
            entry.ApplyAll(events);
            work.Stage(entry, events);
            await work.CommitAsync(command.CommandId, command.UserId, ct);
            return CommandResult.Ok();
        }
        catch (DomainRejectedException rejection)
        {
            return CommandResult.Rejected(rejection);
        }
    }
}
