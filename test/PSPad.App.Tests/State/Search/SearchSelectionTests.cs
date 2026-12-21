using PSPad.App.State.Search;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Search;

[UnitTest]
public class SearchSelectionTests
{
    [Fact]
    public void WithNothingHighlightedTheFirstHitIsChosen()
    {
        var selection = Showing("a", "b");

        Assert.Equal("a", selection.Chosen!.Key);
    }

    [Fact]
    public void MovingDownThenUpWalksTheHitsAndStopsAtTheEnds()
    {
        var selection = Showing("a", "b");

        selection.Move(1);
        Assert.Equal("a", selection.ActiveKey);
        selection.Move(1);
        selection.Move(1);
        Assert.Equal("b", selection.Chosen!.Key);
        selection.Move(-1);
        selection.Move(-1);
        Assert.Equal("a", selection.Chosen!.Key);
    }

    [Fact]
    public void AHighlightThatLeftTheResultsIsDropped()
    {
        var selection = Showing("a", "b");
        selection.Move(1);
        selection.Move(1);

        selection.Show([Hit("c")]);

        Assert.Null(selection.ActiveKey);
        Assert.Equal("c", selection.Chosen!.Key);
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
