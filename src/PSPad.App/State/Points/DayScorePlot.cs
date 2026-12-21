using PSPad.Module.Tasks.Points;

namespace PSPad.App.State.Points;

public sealed class DayScorePlot
{
    public const double Width = 300;

    public const double Height = 100;

    const double Pad = 2;

    const int MinimumScoredDays = 2;

    DayScorePlot(IReadOnlyList<DateOnly> span, int highest, int lowest, IReadOnlyList<DayScoreBar> bars, double baseline)
    {
        Span = span;
        Highest = highest;
        Lowest = lowest;
        Bars = bars;
        Baseline = baseline;
    }

    public IReadOnlyList<DateOnly> Span { get; }

    public int Highest { get; }

    public int Lowest { get; }

    public IReadOnlyList<DayScoreBar> Bars { get; }

    public double Baseline { get; }

    public bool HasEnoughData => Bars.Count >= MinimumScoredDays;

    public IReadOnlyList<DateOnly> AxisDays => [Span[0], Span[Span.Count / 2], Span[^1]];

    public IReadOnlyList<DayScoreTick> Ticks
    {
        get
        {
            var ticks = new List<DayScoreTick>();
            if (Highest > 0)
            {
                ticks.Add(new DayScoreTick(Highest, Pad / Height));
            }

            ticks.Add(new DayScoreTick(0, Baseline / Height));
            if (Lowest > 0)
            {
                ticks.Add(new DayScoreTick(-Lowest, (Height - Pad) / Height));
            }

            return ticks;
        }
    }

    public static DayScorePlot From(IReadOnlyList<DayResult> days, DateOnly today, int range)
    {
        var span = Enumerable.Range(0, range).Select(offset => today.AddDays(offset - range + 1)).ToList();
        var byDay = days.GroupBy(day => day.Day).ToDictionary(group => group.Key, group => group.Last().Result);
        var results = span.Select(day => byDay.GetValueOrDefault(day)).ToList();
        var highest = Math.Max(results.Max(), 0);
        var lowest = Math.Max(-results.Min(), 0);
        var baseline = highest + lowest == 0 ? Height - Pad : Pad + (Height - 2 * Pad) * highest / (highest + lowest);
        var scale = (Height - 2 * Pad) / Math.Max(highest + lowest, 1);
        var slot = Width / range;

        var bars = new List<DayScoreBar>();
        for (var index = 0; index < span.Count; index++)
        {
            var result = results[index];
            if (result == 0)
            {
                continue;
            }

            var height = Math.Abs(result) * scale;
            bars.Add(new DayScoreBar(span[index], result, index * slot + slot * 0.15, result > 0 ? baseline - height : baseline, slot * 0.7, height,
                span[index] == today));
        }

        return new DayScorePlot(span, highest, lowest, bars, baseline);
    }
}
