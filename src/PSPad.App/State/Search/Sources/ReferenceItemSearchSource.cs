using PSPad.Abstractions;
using PSPad.Module.Tasks.References;

namespace PSPad.App.State.Search;

public sealed class ReferenceItemSearchSource(ListPathsLoader paths, IDocumentStore<ReferenceItem> items) : ISearchSource
{
    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct)
    {
        var placed = await paths.LoadAsync(scope, ct);
        var entries = new List<SearchEntry>();

        foreach (var item in await items.LoadAllAsync(scope.UserId, ct))
        {
            if (!item.Deleted && placed.PathOf(item.ListId) is { } path)
            {
                entries.Add(new SearchEntry(
                    $"item-{item.Id}", SearchHitKind.ReferenceItem, item.Name, path,
                    ReferenceQuery.ForItem($"/lists/{item.ListId}", item.Id),
                    [.. item.Fields.SelectMany(field => new[] { field.Label, field.Value })],
                    SearchText.Plain(item.Description),
                    recency: item.CreatedAt?.UtcTicks ?? 0));
            }
        }

        return entries;
    }
}
