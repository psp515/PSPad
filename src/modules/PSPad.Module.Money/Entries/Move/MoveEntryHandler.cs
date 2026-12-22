using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.Entries;

public sealed class MoveEntryHandler(
    IDocumentStore<Budget> budgets, IDocumentStore<MoneyEntry> entries, IUnitOfWork work, IClock clock)
    : ICommandHandler<MoveEntry>
{
    public async Task<CommandResult> HandleAsync(MoveEntry command, CancellationToken ct)
    {
        var entry = await entries.LoadAsync(command.EntryId, ct);
        var from = entry is null ? null : await budgets.LoadAsync(entry.BudgetId, ct);
        var to = await budgets.LoadAsync(command.ToBudgetId, ct);
        var existing = await entries.LoadAsync(command.NewEntryId, ct);
        IReadOnlyList<MoneyEntry> owned = from is null ? [] : await entries.LoadAllAsync(from.UserId, ct);

        try
        {
            foreach (var (aggregate, events) in MoneyEntryMove.Write(entry, from, to, owned, existing, command, clock.UtcNow))
            {
                work.Stage(aggregate, events);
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
