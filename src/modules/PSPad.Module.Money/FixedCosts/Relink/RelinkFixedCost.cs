using PSPad.Abstractions;

namespace PSPad.Module.Money.FixedCosts;

public sealed record RelinkFixedCost(Guid CommandId, Guid UserId, Guid FixedCostId, Guid TaskId) : ICommand;
