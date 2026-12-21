using PSPad.Abstractions;
using PSPad.Module.Tasks.Areas;

namespace PSPad.App.State.Search;

public sealed class AreaSearchSource(IDocumentStore<Area> areas) : ISearchSource
{
    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct) =>
    [
        .. (await areas.LoadAllAsync(scope.UserId, ct))
            .Where(area => !area.Deleted && area.UserId == scope.UserId)
            .Select(area => new SearchEntry(
                $"area-{area.Id}", SearchHitKind.Area, area.Name, "", AreaLinks.For(area.Id), recency: -area.Position))
    ];
}
