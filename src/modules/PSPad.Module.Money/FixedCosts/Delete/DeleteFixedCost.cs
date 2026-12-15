using PSPad.Abstractions;

namespace PSPad.Module.Money.FixedCosts;

public sealed record DeleteFixedCost(Guid CommandId, Guid UserId, Guid FixedCostId) : ICommand;
