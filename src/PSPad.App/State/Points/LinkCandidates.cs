using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State.Points;

public static class LinkCandidates
{
    public const int Shown = 10;

    public static IReadOnlyList<LinkCandidate> From(
        IReadOnlyList<TodoTask> tasks,
        IReadOnlyList<TaskList> lists,
        IReadOnlyList<Area> areas,
        IReadOnlyDictionary<Guid, int> linked,
        DateOnly today)
    {
        var liveLists = lists.Where(list => !list.Deleted).ToDictionary(list => list.Id);
        var areaNames = areas.Where(area => !area.Deleted).ToDictionary(area => area.Id, area => area.Name);

        return
        [
            .. tasks
                .Where(task => !task.Deleted && task.CompletedAt is null && !task.EndedBy(today) && liveLists.ContainsKey(task.ListId))
                .OrderByDescending(task => task.CreatedAt)
                .Select(task =>
                {
                    var list = liveLists[task.ListId];
                    var path = areaNames.TryGetValue(list.AreaId, out var area) ? $"{area} › {list.Name}" : list.Name;
                    return new LinkCandidate(task, path, !task.IsRecurring && task.DueOn == today, task.IsRecurring,
                        linked.TryGetValue(task.Id, out var points) ? points : null);
                }),
        ];
    }

    public static IReadOnlyList<LinkCandidate> Matching(IReadOnlyList<LinkCandidate> candidates, string? search)
    {
        var wanted = search?.Trim() ?? "";
        if (wanted.Length == 0)
        {
            return [.. candidates.Take(Shown)];
        }

        return
        [
            .. candidates
                .Where(candidate => candidate.Task.Name.Contains(wanted, StringComparison.CurrentCultureIgnoreCase))
                .OrderBy(candidate => candidate.Task.Name.StartsWith(wanted, StringComparison.CurrentCultureIgnoreCase) ? 0 : 1)
                .Take(Shown),
        ];
    }
}
