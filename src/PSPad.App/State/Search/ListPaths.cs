using PSPad.Module.Tasks.Lists;

namespace PSPad.App.State.Search;

public sealed class ListPaths(ListPlacement placement, string sharedWithMeName)
{
    const string Separator = " › ";

    readonly Dictionary<Guid, TaskList> _lists = placement.All.ToDictionary(list => list.Id);

    public IReadOnlyList<TaskList> Lists => placement.All;

    public string AreaOf(TaskList list) => placement.AreaName(placement.AreaOf(list), sharedWithMeName);

    public string? PathOf(Guid listId) =>
        _lists.TryGetValue(listId, out var list) ? $"{AreaOf(list)}{Separator}{list.Name}" : null;
}
