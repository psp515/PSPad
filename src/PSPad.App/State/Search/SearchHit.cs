using PSPad.Module.Tasks.Lists;

namespace PSPad.App.State.Search;

public sealed record SearchHit(
    string Key, SearchHitKind Kind, MarkedText Name, string Path, MarkedText? Snippet, string Href,
    SearchFinish Finish, int Rank, long Recency, ListKind? ListKind = null);
