using PSPad.Abstractions;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State.Search;

public sealed class TaskSearchSource(ListPathsLoader paths, IDocumentStore<TodoTask> tasks) : ISearchSource
{
    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct)
    {
        var placed = await paths.LoadAsync(scope, ct);
        var entries = new List<SearchEntry>();

        foreach (var task in await tasks.LoadAllAsync(scope.UserId, ct))
        {
            if (!task.Deleted && placed.PathOf(task.ListId) is { } path)
            {
                entries.Add(new SearchEntry(
                    $"task-{task.Id}", SearchHitKind.Task, task.Name, path,
                    TaskQuery.For($"/lists/{task.ListId}", task.Id),
                    [.. task.Steps.Select(step => step.Name)],
                    SearchText.Plain(task.Description),
                    Finished(task, scope.Today) ? SearchFinish.Done : SearchFinish.None,
                    task.CreatedAt?.UtcTicks ?? 0));
            }
        }

        return entries;
    }

    static bool Finished(TodoTask task, DateOnly today) =>
        task.IsRecurring ? task.EndedBy(today) : task.CompletedAt is not null;
}
