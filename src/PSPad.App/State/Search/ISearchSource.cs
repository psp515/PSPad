namespace PSPad.App.State.Search;

public interface ISearchSource
{
    Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct);
}
