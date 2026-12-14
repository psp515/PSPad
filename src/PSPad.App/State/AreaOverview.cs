using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Tasks;
using PSPad.Module.Tasks.Today;

namespace PSPad.App.State;

public sealed record AreaOverview(IReadOnlyList<AreaSummary> Areas, AreaSummary Total)
{
    public static AreaOverview For(
        ListPlacement placement, IReadOnlyList<Area> areas, IEnumerable<TodoTask> tasks,
        DateOnly today, TimeZoneInfo zone, DateOnly weekStart, string sharedWithMeName)
    {
        var live = tasks.Where(task => !task.Deleted).ToArray();
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var entries = TodayRule.Select(live, today).ToDictionary(entry => entry.TaskId);

        var rows = areas
            .Where(area => !area.Deleted)
            .OrderBy(area => area.Position)
            .Select(area => area.Id)
            .ToList();

        if (placement.HasShared)
        {
            rows.Add(SharedWithMe.AreaId);
        }

        var summaries = rows
            .Select(areaId => Summarise(
                areaId, placement.AreaName(areaId, sharedWithMeName), placement.InArea(areaId),
                live, entries, today, zone, weekStart, monthStart))
            .ToArray();

        var total = new AreaSummary(
            Guid.Empty, "",
            summaries.Sum(row => row.Lists), summaries.Sum(row => row.Open),
            summaries.Sum(row => row.Overdue), summaries.Sum(row => row.DueToday),
            summaries.Sum(row => row.DoneThisWeek), summaries.Sum(row => row.DoneThisMonth));

        return new AreaOverview(summaries, total);
    }

    static AreaSummary Summarise(
        Guid areaId, string name, IReadOnlyList<TaskList> placed, TodoTask[] live,
        Dictionary<Guid, TodayEntry> entries, DateOnly today, TimeZoneInfo zone, DateOnly weekStart, DateOnly monthStart)
    {
        var taskLists = placed.Where(list => list.Kind == ListKind.Tasks).Select(list => list.Id).ToHashSet();
        var inArea = live.Where(task => taskLists.Contains(task.ListId)).ToArray();

        var open = inArea.Count(task => task.IsRecurring ? !task.EndedBy(today) : task.CompletedAt is null);
        var due = inArea.Select(task => entries.GetValueOrDefault(task.Id)).OfType<TodayEntry>().ToArray();
        var doneDays = inArea.SelectMany(task => DoneDays(task, zone)).ToArray();

        return new AreaSummary(
            areaId, name, taskLists.Count, open,
            due.Count(entry => entry.Overdue), due.Count(entry => !entry.Overdue),
            doneDays.Count(day => day >= weekStart && day <= today),
            doneDays.Count(day => day >= monthStart && day <= today));
    }

    static IEnumerable<DateOnly> DoneDays(TodoTask task, TimeZoneInfo zone)
    {
        if (task.IsRecurring)
        {
            return task.CompletedDays;
        }

        return task.CompletedAt is { } at ? [TodayRule.TodayIn(at, zone)] : [];
    }
}
