using PSPad.Module.Tasks.Points;

namespace PSPad.App.State.Points;

public sealed record HistoryDay(DateOnly Day, int Result, int ToPlus, int ToMinus, IReadOnlyList<PointEntry> Entries);
