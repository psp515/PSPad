using PSPad.Abstractions;
using PSPad.Module.Presentation.AreaViews;
using PSPad.Module.Presentation.ListViews;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;

namespace PSPad.App.State.Search;

public sealed class ListPathsLoader(
    IDocumentStore<Area> areas,
    IDocumentStore<TaskList> lists,
    IDocumentStore<AreaView> areaViews,
    IDocumentStore<ListView> listViews)
{
    public async Task<ListPaths> LoadAsync(SearchScope scope, CancellationToken ct)
    {
        var placement = ListPlacement.For(
            scope.UserId,
            await areas.LoadAllAsync(scope.UserId, ct),
            await lists.LoadAllAsync(scope.UserId, ct),
            await areaViews.LoadAllAsync(scope.UserId, ct),
            await listViews.LoadAllAsync(scope.UserId, ct));

        return new ListPaths(placement, scope.SharedWithMeName);
    }
}
