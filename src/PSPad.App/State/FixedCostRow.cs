using PSPad.Module.Money.FixedCosts;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State;

public sealed record FixedCostRow(FixedCost Cost, TodoTask? Task, string? Path, DateOnly? Recorded, DateOnly? Due)
{
    public bool TaskMissing => Task is null;
}
