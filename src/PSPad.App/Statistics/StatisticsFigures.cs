using PSPad.Contracts;

namespace PSPad.App.Statistics;

public sealed record StatisticsFigures(
    int DoneToday,
    int? DoneTodayVersusYesterday,
    int AddedToday,
    int DoneInSevenDays,
    double DonePerDay,
    int OpenTasks,
    int OpenChange,
    DateOnly? OpenSince)
{
    const int WeekLength = 7;

    public static StatisticsFigures Of(StatisticsOverview overview)
    {
        var tiles = overview.Tiles;
        var days = overview.Completions;
        int? versusYesterday = days.Count < 2 ? null : tiles.DoneToday - (days[^2].Planned + days[^2].Unplanned);
        var open = overview.Outstanding;

        return new StatisticsFigures(
            tiles.DoneToday,
            versusYesterday,
            tiles.OpenedToday,
            tiles.DoneThisWeek,
            tiles.DoneThisWeek / (double)WeekLength,
            open.Count == 0 ? 0 : open[^1].Count,
            tiles.NetChange,
            open.Count == 0 ? null : open[0].Day);
    }

    public static string Signed(int change) => change switch
    {
        > 0 => $"+{change}",
        < 0 => $"−{-change}",
        _ => "0"
    };

    public static IReadOnlyList<GoalTotalView> Ranked(IEnumerable<GoalTotalView> goals) =>
        [.. goals.Where(goal => goal.Count > 0).OrderByDescending(goal => goal.Count)];
}
