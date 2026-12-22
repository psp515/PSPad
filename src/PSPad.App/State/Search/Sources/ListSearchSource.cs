namespace PSPad.App.State.Search;

public sealed class ListSearchSource(ListPathsLoader paths) : ISearchSource
{
    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct)
    {
        var placed = await paths.LoadAsync(scope, ct);

        return
        [
            .. placed.Lists.Select(list => new SearchEntry(
                $"list-{list.Id}", SearchHitKind.List, list.Name, placed.AreaOf(list), $"/lists/{list.Id}",
                recency: list.CreatedAt?.UtcTicks ?? 0, listKind: list.Kind))
        ];
    }
}
