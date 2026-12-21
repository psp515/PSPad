namespace PSPad.App.State.Points;

public static class HistoryWindow
{
    public const int RecentDays = 7;

    public static IReadOnlyList<HistoryDay> Recent(IReadOnlyList<HistoryDay> days, DateOnly today) =>
        [.. days.Where(day => day.Entries.Count > 0 && day.Day > today.AddDays(-RecentDays))];

    public static IReadOnlyList<HistoryDay> Older(IReadOnlyList<HistoryDay> days, DateOnly today) =>
        [.. days.Where(day => day.Entries.Count > 0 && day.Day <= today.AddDays(-RecentDays))];
}
