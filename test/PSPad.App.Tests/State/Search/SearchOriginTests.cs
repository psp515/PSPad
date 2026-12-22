using PSPad.App.State.Search;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Search;

[UnitTest]
public class SearchOriginTests
{
    [Fact]
    public void WithNoPageBeforeSearchItLeadsToMyDay()
    {
        Assert.Equal("", new SearchOrigin().Path);
    }

    [Fact]
    public void ItRemembersTheLastPageThatIsNotSearch()
    {
        var origin = new SearchOrigin();

        origin.Record("inbox");
        origin.Record("goals?goal=1");
        origin.Record("search?q=dom");
        origin.Record("search?q=domy");

        Assert.Equal("goals?goal=1", origin.Path);
    }
}
