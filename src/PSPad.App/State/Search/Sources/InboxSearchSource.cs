using PSPad.Abstractions;
using PSPad.Module.Tasks.Inbox;

namespace PSPad.App.State.Search;

public sealed class InboxSearchSource(IDocumentStore<Inbox> inboxes) : ISearchSource
{
    const string InboxPath = "/inbox";

    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct) =>
    [
        .. (await inboxes.LoadAllAsync(scope.UserId, ct))
            .Where(inbox => !inbox.Deleted && inbox.UserId == scope.UserId)
            .SelectMany(inbox => inbox.Items)
            .Select(item => new SearchEntry(
                $"inbox-{item.Id}", SearchHitKind.InboxItem, item.Text, "", InboxQuery.For(InboxPath, item.Id),
                recency: item.CapturedAt.UtcTicks))
    ];
}
