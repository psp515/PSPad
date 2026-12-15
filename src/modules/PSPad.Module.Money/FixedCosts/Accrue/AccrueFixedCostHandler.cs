using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;

namespace PSPad.Module.Money.FixedCosts;

public sealed class AccrueFixedCostHandler(
    IDocumentStore<Budget> budgets, IDocumentStore<FixedCost> costs, IDocumentStore<MoneyEntry> entries,
    IUnitOfWork work, IClock clock) : ICommandHandler<AccrueFixedCost>
{
    public async Task<CommandResult> HandleAsync(AccrueFixedCost command, CancellationToken ct)
    {
        var cost = await costs.LoadAsync(command.FixedCostId, ct);
        var budget = cost is null ? null : await budgets.LoadAsync(cost.BudgetId, ct);
        var existing = await entries.LoadAsync(FixedCost.EntryIdFor(command.FixedCostId, command.Occurrence), ct);

        try
        {
            foreach (var (aggregate, events) in FixedCost.Accrue(cost, budget, existing, command, clock.UtcNow))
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
