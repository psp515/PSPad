using PSPad.Abstractions;

namespace PSPad.Module.Money.FixedCosts;

public sealed record AccrueFixedCost(Guid CommandId, Guid UserId, Guid FixedCostId, DateOnly? Occurrence, DateOnly Day)
    : IServerOnlyCommand;
