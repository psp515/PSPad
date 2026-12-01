namespace PSPad.Module.Tasks.Points;

public static class PointsLedger
{
    public static PointsBalance Compute(IEnumerable<PointEntry> entries, PointsDay? from, DateOnly today)
    {
        var live = entries
            .Where(entry => !entry.Deleted && entry.Day <= today && (from is null || entry.Day > from.Day))
            .ToList();

        var days = live
            .Where(entry => entry.CountsTowardDay)
            .GroupBy(entry => entry.Day)
            .OrderBy(group => group.Key)
            .Select(group => new DayResult(group.Key, group.Sum(entry => entry.Points)))
            .ToList();

        var plus = from?.Plus ?? 0;
        var minus = from?.Minus ?? 0;

        foreach (var day in days.Where(day => day.Day < today))
        {
            plus += Math.Max(day.Result, 0);
            minus += Math.Max(-day.Result, 0);
        }

        foreach (var move in live.Where(entry => !entry.CountsTowardDay).OrderBy(entry => entry.Day).ThenBy(entry => entry.Seq))
        {
            switch (move.Kind)
            {
                case PointEntryKind.Spend:
                    plus -= move.Points;
                    break;
                case PointEntryKind.PayOff:
                    plus -= move.Points;
                    minus = Math.Max(minus - move.Points, 0);
                    break;
                case PointEntryKind.Reduce:
                    minus = Math.Max(minus - move.Points, 0);
                    break;
            }
        }

        return new PointsBalance(plus, minus, days.Where(day => day.Day == today).Sum(day => day.Result), days);
    }
}
