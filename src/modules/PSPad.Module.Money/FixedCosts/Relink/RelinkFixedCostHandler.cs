using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.FixedCosts;

public sealed class RelinkFixedCostHandler(
    IDocumentStore<Budget> budgets, IDocumentStore<FixedCost> costs, IUnitOfWork work, IClock clock)
    : ICommandHandler<RelinkFixedCost>
{
    public async Task<CommandResult> HandleAsync(RelinkFixedCost command, CancellationToken ct)
    {
        var cost = await costs.LoadAsync(command.FixedCostId, ct);
        var target = await costs.LoadAsync(FixedCost.IdFor(command.TaskId), ct);
        var budget = cost is null ? null : await budgets.LoadAsync(cost.BudgetId, ct);

        try
        {
            foreach (var (aggregate, events) in FixedCostCascade.Relink(cost, target, budget, command, clock.UtcNow))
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
