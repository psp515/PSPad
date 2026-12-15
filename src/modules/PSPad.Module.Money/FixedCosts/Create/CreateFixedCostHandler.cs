using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.FixedCosts;

public sealed class CreateFixedCostHandler(
    IDocumentStore<Budget> budgets, IDocumentStore<FixedCost> costs, IUnitOfWork work, IClock clock)
    : ICommandHandler<CreateFixedCost>
{
    public async Task<CommandResult> HandleAsync(CreateFixedCost command, CancellationToken ct)
    {
        var budget = await budgets.LoadAsync(command.BudgetId, ct);
        var cost = await costs.LoadAsync(FixedCost.IdFor(command.TaskId), ct);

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
