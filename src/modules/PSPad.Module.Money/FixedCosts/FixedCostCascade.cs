using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.FixedCosts;

public static class FixedCostCascade
{
    public static IReadOnlyList<(Aggregate Aggregate, IReadOnlyList<DomainEvent> Events)> Write(
        FixedCost? cost, Budget? budget, ICommand command, DateTimeOffset at)
    {
        var costEvents = FixedCost.Decide(cost, budget, command, at);
        var written = cost ?? new FixedCost();
        written.ApplyAll(costEvents);

        if (costEvents.Count == 0 || command is DeleteFixedCost)
        {
            return [(written, costEvents)];
        }

        var owner = budget!;
        var categoryEvents = Budget.Decide(owner,
            new AddCategory(command.CommandId, command.UserId, owner.Id, written.Kind, written.Category), at);
        owner.ApplyAll(categoryEvents);

        return categoryEvents.Count == 0
            ? [(written, costEvents)]
            : [(owner, categoryEvents), (written, costEvents)];
    }

    public static IReadOnlyList<(Aggregate Aggregate, IReadOnlyList<DomainEvent> Events)> Relink(
        FixedCost? cost, FixedCost? target, Budget? budget, RelinkFixedCost command, DateTimeOffset at)
    {
        var moving = FixedCost.RequireLive(cost);
        BudgetAccess.Writable(BudgetAccess.To(budget, command.UserId));

        if (FixedCost.IdFor(command.TaskId) == moving.Id)
        {
            return [];
        }

        if (target is { Deleted: false })
        {
            throw new DomainRejectedException("That task already pays a fixed cost.", Unrecoverable: true);
        }

        var removed = new FixedCostDeleted(moving.Id, moving.UserId, at);
        var created = new FixedCostCreated(FixedCost.IdFor(command.TaskId), moving.UserId, at, moving.BudgetId,
            command.TaskId, moving.Kind, moving.Name, moving.Category, moving.Amount);
        var revived = target ?? new FixedCost();
        moving.ApplyAll([removed]);
        revived.ApplyAll([created]);

        return [(moving, [removed]), (revived, [created])];
    }
}
