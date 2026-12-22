using PSPad.App.State.Search;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Search;

[UnitTest]
public class SearchSelectionTests
{
    [Fact]
    public void NewResultsHighlightTheirFirstHitSoEnterIsVisible()
    {
        var selection = Showing("a", "b");

        Assert.Equal("a", selection.ActiveKey);
        Assert.Equal("a", selection.Chosen!.Key);
    }

    [Fact]
    public void MovingWalksTheHitsAndStopsAtTheEnds()
    {
        var selection = Showing("a", "b");

        selection.Move(1);
        selection.Move(1);
        Assert.Equal("b", selection.Chosen!.Key);
        selection.Move(-1);
        selection.Move(-1);
        Assert.Equal("a", selection.Chosen!.Key);
    }

    [Fact]
    public void AHighlightStillInTheResultsIsKept()
    {
        var selection = Showing("a", "b");
        selection.Move(1);

        selection.Show([Hit("c"), Hit("b")]);

        Assert.Equal("b", selection.ActiveKey);
    }

    [Fact]
    public void AHighlightThatLeftTheResultsMovesToTheFirstHit()
    {
        var selection = Showing("a", "b");
        selection.Move(1);

        selection.Show([Hit("c")]);

        Assert.Equal("c", selection.ActiveKey);
    }

    [Fact]
    public void NoResultsLeaveNothingToOpen()
    {
        var selection = Showing();

        Assert.Null(selection.ActiveKey);
        Assert.Null(selection.Chosen);
    }

    [Fact]
    public void AnOpenRequestIsTakenOnce()
    {
        var selection = Showing("a");

        selection.RequestOpen();

        Assert.True(selection.TakeOpenRequest());
        Assert.False(selection.TakeOpenRequest());
    }

    static SearchSelection Showing(params string[] keys)
    {
        var selection = new SearchSelection();
        selection.Show([.. keys.Select(Hit)]);
        return selection;
    }

    static SearchHit Hit(string key) =>
        new(key, SearchHitKind.Task, MarkedText.Plain(key), "", null, "/x", SearchFinish.None, 1, 0);
}
