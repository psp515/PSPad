namespace PSPad.App.State.Search;

public sealed record SearchResults(IReadOnlyList<SearchGroup> Groups, bool FinishedWouldMatch)
{
    public static readonly SearchResults None = new([], false);

    public IReadOnlyList<SearchHit> Visible => [.. Groups.SelectMany(group => group.Visible)];
}
