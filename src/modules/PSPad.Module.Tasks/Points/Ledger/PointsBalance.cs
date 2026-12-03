namespace PSPad.Module.Tasks.Points;

public sealed record PointsBalance(int Plus, int Minus, int Today, IReadOnlyList<DayResult> Days);
