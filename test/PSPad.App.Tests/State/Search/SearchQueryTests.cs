using PSPad.App.State.Search;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Search;

[UnitTest]
public class SearchQueryTests
{
    [Fact]
    public void AnEmptyQueryLinksToTheBarePage()
    {
        Assert.Equal("/search", SearchQuery.Empty.Href);
    }

    [Fact]
    public void TextFinishedAndExpandedGroupsSurviveARoundTrip()
    {
        var query = SearchQuery.Empty.WithText("żółw & dom").WithFinished(true)
            .WithExpanded(SearchGroupKind.Entries).WithExpanded(SearchGroupKind.Tasks);

        var read = SearchQuery.From($"https://app.example{query.Href}");

        Assert.Equal("żółw & dom", read.Text);
        Assert.True(read.Finished);
        Assert.Equal([SearchGroupKind.Tasks, SearchGroupKind.Entries], read.Expanded.Order());
    }

    [Fact]
    public void NewTextCollapsesTheExpandedGroups()
    {
        var query = SearchQuery.Empty.WithText("dom").WithExpanded(SearchGroupKind.Tasks).WithText("domy");

        Assert.Empty(query.Expanded);
    }

    [Fact]
    public void AnUnknownGroupInTheAddressIsIgnored()
    {
        Assert.Empty(SearchQuery.From("https://app.example/search?q=dom&all=nonsense,7").Expanded);
    }

    [Theory]
    [InlineData("search", true)]
    [InlineData("search?q=dom", true)]
    [InlineData("lists/search", false)]
    [InlineData("", false)]
    public void ItKnowsTheSearchPage(string path, bool expected)
    {
        Assert.Equal(expected, SearchQuery.IsSearch(path));
    }
}
