using PSPad.Module.Tasks.Tasks;

namespace PSPad.Module.Tasks.Today;

public static class TodayRule
{
    public static DateOnly TodayIn(DateTimeOffset instant, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).Date);

    public static IReadOnlyList<TodayEntry> Select(IEnumerable<TodoTask> tasks, DateOnly today) =>
        tasks
            .Where(task => !task.Deleted)
            .Select(task => Consider(task, today))
            .OfType<TodayEntry>()
            .OrderByDescending(entry => entry.Overdue)
            .ThenByDescending(entry => entry.Starred)
            .ThenByDescending(entry => entry.Priority)
            .ThenBy(entry => entry.DueOn ?? today)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public const int UpcomingDays = 7;

    public static DayPlan Plan(IEnumerable<TodoTask> tasks, DateOnly day, DateOnly today, TimeZoneInfo zone)
    {
        var live = tasks.Where(task => !task.Deleted).ToArray();
        var completed = live
            .Where(task => CompletedOn(task, day, zone))
            .OrderByDescending(task => task.CompletedAt)
            .ThenBy(task => task.Name, StringComparer.OrdinalIgnoreCase)
            .Select(task => Entry(task, overdue: false, dueOn: task.IsRecurring ? day : task.DueOn))
            .ToArray();

        var skipped = live
            .Where(task => task.IsRecurring && task.SkippedDays.Contains(day))
            .Select(task => Entry(task, overdue: false, dueOn: day))
            .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (day < today)
        {
            var missed = live
                .Where(task => task.IsRecurring && task.OpenOn(day))
                .Select(task => Entry(task, overdue: false, dueOn: day))
                .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return new DayPlan([], [], [], [], [], completed, missed, skipped);
        }

        var onDay = day == today ? Select(live, today) : [.. OverdueBy(live, day), .. DueOn(live, day)];
        var due = onDay.Where(entry => !entry.Overdue).ToArray();

        return new DayPlan(
            [.. onDay.Where(entry => entry.Overdue)],
            [.. due.Where(entry => entry.Time is not null)
                .OrderBy(entry => entry.Time!.Start)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)],
            [.. due.Where(entry => entry.Time is null)],
            Starred(live, day),
            day == today ? ComingUp(live, today) : [],
            completed,
            [],
            skipped);
    }

    static TodayEntry[] DueOn(IEnumerable<TodoTask> tasks, DateOnly day) =>
        tasks
            .Where(task => task.IsRecurring
                ? task.OpenOn(day)
                : task.CompletedAt is null && TriggerOf(task) == day)
            .Select(task => Entry(task, overdue: false, dueOn: day))
            .OrderByDescending(entry => entry.Starred)
            .ThenByDescending(entry => entry.Priority)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static IReadOnlyList<Step> StepsDueBy(TodoTask task, DateOnly day) =>
        task.IsRecurring || task.CompletedAt is not null
            ? []
            : [.. task.Steps.Where(step => !step.Checked && step.DueOn <= day)];

    static TodayEntry[] OverdueBy(IEnumerable<TodoTask> tasks, DateOnly day) =>
        tasks
            .Where(task => !task.IsRecurring && task.CompletedAt is null && TriggerOf(task) < day)
            .Select(task => Entry(task, overdue: true, dueOn: TriggerOf(task)))
            .OrderByDescending(entry => entry.Starred)
            .ThenByDescending(entry => entry.Priority)
            .ThenBy(entry => entry.DueOn)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    static TodayEntry[] Starred(IEnumerable<TodoTask> tasks, DateOnly day) =>
        tasks
            .Where(task => IsStarredAhead(task, day))
            .Select(task => Entry(task, overdue: false, dueOn: TriggerOf(task)))
            .OrderBy(entry => entry.DueOn ?? DateOnly.MinValue)
            .ThenByDescending(entry => entry.Priority)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    static TodayEntry[] ComingUp(IEnumerable<TodoTask> tasks, DateOnly today) =>
        tasks
            .Where(task => !IsStarredAhead(task, today))
            .Select(task => Ahead(task, today))
            .OfType<TodayEntry>()
            .OrderBy(entry => entry.DueOn)
            .ThenByDescending(entry => entry.Starred)
            .ThenByDescending(entry => entry.Priority)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static bool CompletedOn(TodoTask task, DateOnly day, TimeZoneInfo zone) =>
        task.IsRecurring
            ? task.CompletedDays.Contains(day)
            : task.CompletedAt is { } at && TodayIn(at, zone) == day;

    static bool IsStarredAhead(TodoTask task, DateOnly day) =>
        task is { Starred: true, IsRecurring: false, CompletedAt: null }
        && (TriggerOf(task) ?? DateOnly.MaxValue) > day;

    static TodayEntry? Ahead(TodoTask task, DateOnly today)
    {
        var next = task.IsRecurring ? NextOccurrence(task, today) : Upcoming(task, today);

        return next is null ? null : Entry(task, overdue: false, dueOn: next);
    }

    static DateOnly? NextOccurrence(TodoTask task, DateOnly today)
    {
        for (var day = today.AddDays(1); day <= today.AddDays(UpcomingDays); day = day.AddDays(1))
        {
            if (task.OpenOn(day))
            {
                return day;
            }
        }

        return null;
    }

    static DateOnly? Upcoming(TodoTask task, DateOnly today)
    {
        if (task.CompletedAt is not null)
        {
            return null;
        }

        var trigger = TriggerOf(task);

        return trigger is { } day && day > today && day <= today.AddDays(UpcomingDays) ? day : null;
    }

    static TodayEntry? Consider(TodoTask task, DateOnly today)
    {
        if (task.IsRecurring)
        {
            var due = task.OpenOn(today);
            return due ? Entry(task, overdue: false, dueOn: today) : null;
        }

        if (task.CompletedAt is not null)
        {
            return null;
        }

        var trigger = TriggerOf(task);
        if (trigger is null || trigger > today)
        {
            return null;
        }

        return Entry(task, overdue: trigger < today, dueOn: trigger);
    }

    public static DateOnly? TriggerOf(TodoTask task)
    {
        var stepDue = task.EarliestDueStep?.DueOn;

        return (task.DueOn, stepDue) switch
        {
            (null, null) => null,
            (var due, null) => due,
            (null, var step) => step,
            var (due, step) => due <= step ? due : step
        };
    }

    public const int DateHorizonDays = 400;

    public static DateOnly? DateOf(TodoTask task, DateOnly today)
    {
        if (!task.IsRecurring)
        {
            return TriggerOf(task);
        }

        var last = today.AddDays(DateHorizonDays);
        if (task.DueOn is { } until && until < last)
        {
            last = until;
        }

        for (var day = today; day <= last; day = day.AddDays(1))
        {
            if (task.OpenOn(day))
            {
                return day;
            }
        }

        return null;
    }

    static TodayEntry Entry(TodoTask task, bool overdue, DateOnly? dueOn) =>
        new(task.Id, task.ListId, task.Name, overdue, dueOn, task.IsRecurring,
            task.Starred, (int)task.Priority, task.EffectiveTime);
}
