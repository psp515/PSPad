namespace PSPad.App.State.Search;

public sealed class ReplicaSearch(SearchIndex index)
{
    public async Task<SearchResults> FindAsync(SearchScope scope, SearchQuery query)
    {
        var needle = SearchNeedle.From(query.Text);

        if (needle.IsEmpty)
        {
            return SearchResults.None;
        }

        var snapshot = await index.EntriesAsync(scope);
        var matched = snapshot.Entries
            .Select(entry => SearchMatcher.Match(entry, needle))
            .OfType<SearchHit>()
            .ToArray();

        var shown = query.Finished ? matched : [.. matched.Where(hit => hit.Finish == SearchFinish.None)];

        var groups = shown
            .GroupBy(hit => SearchGroups.Of(hit.Kind))
            .OrderBy(group => group.Min(hit => hit.Rank))
            .ThenBy(group => group.Key)
            .Select(group => new SearchGroup(group.Key, SearchMatcher.Order(group), query.Expanded.Contains(group.Key)))
            .ToArray();

        return new SearchResults(groups, matched.Length > shown.Length, snapshot.Partial);
    }
}
