using PSPad.App.State.Search;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Search;

[UnitTest]
public class SearchIndexTests
{
    static readonly SearchScope Scope = new(SearchWorld.User, SearchWorld.Today, "Shared with me");

    [Fact]
    public async Task ManyQueriesReadTheReplicaOnce()
    {
        var source = new CountingSource();
        var world = new SearchWorld(source);

        await world.FindAsync("a");
        await world.FindAsync("ab");

        Assert.Equal(1, source.Loads);
    }

    [Fact]
    public async Task AChangeMakesTheNextQueryReadAgain()
    {
        var source = new CountingSource();
        var world = new SearchWorld(source);
        await world.FindAsync("a");

        world.Index.Invalidate();
        await world.FindAsync("a");

        Assert.Equal(2, source.Loads);
    }

    [Fact]
    public async Task AnotherUserOrDayReadsAgain()
    {
        var source = new CountingSource();
        var world = new SearchWorld(source);
        await world.Index.EntriesAsync(Scope);

        await world.Index.EntriesAsync(Scope with { Today = Scope.Today.AddDays(1) });
        await world.Index.EntriesAsync(Scope with { UserId = Guid.NewGuid() });

        Assert.Equal(3, source.Loads);
    }

    [Fact]
    public async Task AFailingSourceLeavesTheOthersSearchable()
    {
        var world = new SearchWorld(new FailingSource());
        world.Area("Dom");

        var results = await world.ResultsAsync("dom");

        Assert.Single(results.Groups);
        Assert.True(results.Partial);
    }

    [Fact]
    public async Task ResultsFromHealthySourcesAreWhole()
    {
        var world = new SearchWorld();
        world.Area("Dom");

        Assert.False((await world.ResultsAsync("dom")).Partial);
    }

    sealed class CountingSource : ISearchSource
    {
        public int Loads { get; private set; }

        public Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct)
        {
            Loads++;
            return Task.FromResult<IReadOnlyList<SearchEntry>>([]);
        }
    }

    sealed class FailingSource : ISearchSource
    {
        public Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct) =>
            throw new InvalidOperationException("broken");
    }
}
