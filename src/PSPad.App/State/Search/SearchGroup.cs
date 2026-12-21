namespace PSPad.App.State.Search;

public sealed record SearchGroup(SearchGroupKind Kind, IReadOnlyList<SearchHit> Hits, bool Expanded)
{
    public IReadOnlyList<SearchHit> Visible => Expanded ? Hits : [.. Hits.Take(SearchGroups.Preview)];

    public bool CanExpand => !Expanded && Hits.Count > SearchGroups.Preview;
}
