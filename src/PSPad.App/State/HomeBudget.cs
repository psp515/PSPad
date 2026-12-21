using PSPad.Module.Money.Budgets;

namespace PSPad.App.State;

public static class HomeBudget
{
    public static IReadOnlyList<Budget> Choices(IEnumerable<Budget> budgets, Guid me) =>
        [.. BudgetOrder.For(budgets.Where(budget => !budget.Deleted && !budget.IsArchived), me)];

    public static Budget? Pick(IEnumerable<Budget> budgets, Guid me, Guid? preferred)
    {
        var choices = Choices(budgets, me);
        return choices.FirstOrDefault(budget => budget.Id == preferred) ?? choices.FirstOrDefault();
    }
}
