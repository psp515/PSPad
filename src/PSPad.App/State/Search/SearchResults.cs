namespace PSPad.App.State.Search;

public sealed record SearchResults(IReadOnlyList<SearchGroup> Groups, bool FinishedWouldMatch, bool Partial = false)
{
    public static readonly SearchResults None = new([], false);

    public IReadOnlyList<SearchHit> Visible => [.. Groups.SelectMany(group => group.Visible)];

    public int Count => Groups.Sum(group => group.Hits.Count);
}
