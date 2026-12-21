using PSPad.Module.Money.FixedCosts;

namespace PSPad.Module.Money.Reading;

public sealed record FixedCostDue(FixedCost Cost, DateOnly Due);
