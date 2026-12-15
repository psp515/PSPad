using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.FixedCosts;

public sealed record EditFixedCost(
    Guid CommandId, Guid UserId, Guid FixedCostId, CategoryKind Kind, string Name, string Category, decimal Amount)
    : ICommand;
