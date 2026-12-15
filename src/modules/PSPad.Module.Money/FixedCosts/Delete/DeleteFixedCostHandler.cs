using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.FixedCosts;

public sealed class DeleteFixedCostHandler(
    IDocumentStore<Budget> budgets, IDocumentStore<FixedCost> costs, IUnitOfWork work, IClock clock)
    : ICommandHandler<DeleteFixedCost>
{
    public async Task<CommandResult> HandleAsync(DeleteFixedCost command, CancellationToken ct)
    {
        var cost = await costs.LoadAsync(command.FixedCostId, ct);
        var budget = cost is null ? null : await budgets.LoadAsync(cost.BudgetId, ct);

        try
        {
            foreach (var (aggregate, events) in FixedCostCascade.Write(cost, budget, command, clock.UtcNow))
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
