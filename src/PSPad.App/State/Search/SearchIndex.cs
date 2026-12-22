using Microsoft.Extensions.Logging;

namespace PSPad.App.State.Search;

public sealed class SearchIndex(IEnumerable<ISearchSource> sources, ILogger<SearchIndex> logger)
{
    readonly ISearchSource[] _sources = [.. sources];
    SearchScope? _builtFor;
    Task<SearchSnapshot>? _entries;

    public void Invalidate() => _entries = null;

    public Task<SearchSnapshot> EntriesAsync(SearchScope scope)
    {
        if (_entries is null || _builtFor != scope)
        {
            _builtFor = scope;
            _entries = BuildAsync(scope);
        }

        return _entries;
    }

    async Task<SearchSnapshot> BuildAsync(SearchScope scope)
    {
        var entries = new List<SearchEntry>();
        var partial = false;

        foreach (var source in _sources)
        {
            try
            {
                entries.AddRange(await source.LoadAsync(scope, CancellationToken.None));
            }
            catch (Exception exception)
            {
                partial = true;
                logger.LogError(exception, "Search source {Source} failed", source.GetType().Name);
            }
        }

        return new SearchSnapshot(entries, partial);
    }
}
