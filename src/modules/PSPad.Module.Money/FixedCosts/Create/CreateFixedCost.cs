using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.FixedCosts;

public sealed record CreateFixedCost(
    Guid CommandId, Guid UserId, Guid BudgetId, Guid TaskId, CategoryKind Kind, string Name, string Category,
    decimal Amount) : ICommand;
