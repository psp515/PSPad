using PSPad.Module.Tasks.Points;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State.Points;

public sealed class PointsView
{
    PointsView(int plus, int minus, int today, IReadOnlyList<HabitCount> habits, IReadOnlyList<TaskCount> tasks, IReadOnlyList<HistoryDay> history, IReadOnlyList<DayResult> dayResults)
    {
        Plus = plus;
        Minus = minus;
        Today = today;
        Habits = habits;
        Tasks = tasks;
        History = history;
        DayResults = dayResults;
    }

    public int Plus { get; }

    public int Minus { get; }

    public int Today { get; }

    public IReadOnlyList<HabitCount> Habits { get; }

    public IReadOnlyList<TaskCount> Tasks { get; }

    public IReadOnlyList<HistoryDay> History { get; }

    public IReadOnlyList<DayResult> DayResults { get; }

    const int ShownDays = 366;

    public static PointsView From(
        IReadOnlyList<Habit> habits,
        PointsBoard? board,
        IReadOnlyList<PointEntry> entries,
        IReadOnlyList<PointsDay> days,
        IReadOnlyList<TodoTask> tasks,
        DateOnly today,
        bool commandsPending)
    {
        var counted = entries.Where(entry => commandsPending || !IsUnconfirmedTaskEntry(entry)).ToList();
        var balance = PointsLedger.Compute(counted, UsableSnapshot(counted, days, today), today);
        var firstShown = today.AddDays(1 - ShownDays);
        var shown = counted.Where(entry => entry.Day >= firstShown).ToList();
        var dayResults = PointsLedger.Compute(shown, null, today).Days;
        var live = shown.Where(entry => !entry.Deleted).ToList();
        var byDay = live.ToLookup(entry => entry.Day);
        var week = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

        int Count(IEnumerable<PointEntry> source, Func<DateOnly, bool> within) => source.Count(entry => within(entry.Day));
        bool InToday(DateOnly day) => day == today;
        bool InWeek(DateOnly day) => day >= week && day <= today;
        bool InMonth(DateOnly day) => day.Year == today.Year && day.Month == today.Month && day <= today;

        var habitCounts = habits
            .Where(habit => !habit.Deleted)
            .Select(habit =>
            {
                var own = live.Where(entry => entry.Kind == PointEntryKind.Habit && entry.HabitId == habit.Id).ToList();
                return new HabitCount(habit, Count(own, InToday), Count(own, InWeek), Count(own, InMonth));
            })
            .ToList();

        var names = tasks.ToDictionary(task => task.Id, task => task.Name);
        var taskCounts = (board?.Tasks ?? new Dictionary<Guid, int>())
            .Select(link =>
            {
                var own = live.Where(entry => entry.Kind == PointEntryKind.Task && entry.TaskId == link.Key).ToList();
                return new TaskCount(link.Key, names.GetValueOrDefault(link.Key, ""), link.Value, Count(own, InToday), Count(own, InWeek), Count(own, InMonth));
            })
            .ToList();

        var results = dayResults.ToDictionary(day => day.Day, day => day.Result);
        var history = new List<HistoryDay>
        {
            new(today, balance.Today, Math.Max(balance.Today, 0), Math.Max(-balance.Today, 0), Newest(byDay[today])),
        };
        history.AddRange(byDay
            .Select(group => group.Key)
            .Where(day => day < today)
            .OrderByDescending(day => day)
            .Select(day =>
            {
                var result = results.GetValueOrDefault(day);
                return new HistoryDay(day, result, Math.Max(result, 0), Math.Max(-result, 0), Newest(byDay[day]));
            }));

        return new PointsView(balance.Plus, balance.Minus, balance.Today, habitCounts, taskCounts, history, dayResults);
    }

    static bool IsUnconfirmedTaskEntry(PointEntry entry) => entry.Kind == PointEntryKind.Task && entry.Seq == 0;

    static PointsDay? UsableSnapshot(IReadOnlyList<PointEntry> entries, IReadOnlyList<PointsDay> days, DateOnly today)
    {
        var latest = days.Where(day => !day.Deleted && day.Day < today).MaxBy(day => day.Day);
        return latest is not null && entries.Any(entry => entry.Day <= latest.Day && (entry.Seq == 0 || entry.Seq > latest.Seq))
            ? null
            : latest;
    }

    static List<PointEntry> Newest(IEnumerable<PointEntry> entries) =>
        entries.OrderBy(entry => entry.Seq == 0 ? 0 : 1).ThenByDescending(entry => entry.Seq).ToList();
}
