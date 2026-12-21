using PSPad.App.State.Search;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Search;

[UnitTest]
public class SearchMatcherTests
{
    [Theory]
    [InlineData("FARB")]
    [InlineData("zolw")]
    [InlineData("ŻÓŁW")]
    [InlineData("  kupic   zolw ")]
    public void ItMatchesWhateverTheCaseOrDiacritics(string query)
    {
        Assert.NotNull(Match(Entry("Kupić farbę i żółw"), query));
    }

    [Fact]
    public void EveryTermMustBeFoundSomewhere()
    {
        var entry = Entry("Kupić farbę", secondary: ["Sklep budowlany"], longText: "biała, matowa");

        Assert.NotNull(Match(entry, "farb sklep biala"));
        Assert.Null(Match(entry, "farb zielona"));
    }

    [Fact]
    public void AnEmptyQueryMatchesNothing()
    {
        Assert.Null(Match(Entry("Kupić farbę"), "   "));
    }

    [Fact]
    public void AQueryIsCappedAtAHundredCharacters()
    {
        var needle = SearchNeedle.From(new string('a', 150));

        Assert.Equal(100, needle.Whole.Length);
    }

    [Theory]
    [InlineData("Dom i ogród", "dom", 1)]
    [InlineData("Nasz dom", "dom", 2)]
    [InlineData("Wiadomość", "dom", 3)]
    public void ANameHitRanksByWhereItStarts(string name, string query, int rank)
    {
        Assert.Equal(rank, Match(Entry(name), query)!.Rank);
    }

    [Fact]
    public void ATermFoundOnlyInAStepRanksBelowTheNameAndShowsTheStep()
    {
        var hit = Match(Entry("Remont", secondary: ["Zamówić farbę", "Umyć okna"]), "okna")!;

        Assert.Equal(4, hit.Rank);
        Assert.Equal("Umyć okna", hit.Snippet!.Text);
    }

    [Fact]
    public void ATermFoundOnlyInTheDescriptionRanksLastAndShowsAnExcerptAroundIt()
    {
        var description = $"{new string('a', 200)} termin u hydraulika {new string('b', 200)}";

        var hit = Match(Entry("Remont", longText: description), "hydraulik")!;

        Assert.Equal(5, hit.Rank);
        Assert.StartsWith("…", hit.Snippet!.Text);
        Assert.EndsWith("…", hit.Snippet.Text);
        Assert.Contains("hydraulika", hit.Snippet.Text);
        Assert.True(hit.Snippet.Text.Length <= SearchMatcher.SnippetLength + 2);
    }

    [Fact]
    public void AShortDescriptionIsShownWhole()
    {
        var hit = Match(Entry("Remont", longText: "termin u hydraulika"), "hydraulik")!;

        Assert.Equal("termin u hydraulika", hit.Snippet!.Text);
    }

    [Fact]
    public void ANameHitHasNoSnippet()
    {
        Assert.Null(Match(Entry("Remont", longText: "remont kuchni"), "remont")!.Snippet);
    }

    [Fact]
    public void MatchedTermsAreMarkedInTheOriginalSpelling()
    {
        var hit = Match(Entry("Kupić żółwia"), "zolw kup")!;

        Assert.Equal(
            [("Kup", true), ("ić ", false), ("żółw", true), ("ia", false)],
            hit.Name.Segments.Select(segment => (segment.Text, segment.Marked)));
    }

    [Fact]
    public void HitsAreOrderedByRankThenUnfinishedThenNewest()
    {
        var hits = new[]
        {
            Match(Entry("Stary dom", key: "word-old", recency: 1), "dom")!,
            Match(Entry("Dom skończony", key: "start-finished", finish: SearchFinish.Done, recency: 9), "dom")!,
            Match(Entry("Nowy dom", key: "word-new", recency: 5), "dom")!,
            Match(Entry("Dom otwarty", key: "start-open", recency: 1), "dom")!
        };

        Assert.Equal(
            ["start-open", "start-finished", "word-new", "word-old"],
            SearchMatcher.Order(hits).Select(hit => hit.Key));
    }

    [Fact]
    public void LinkTargetsAndBareUrlsAreLeftOutOfDescriptions()
    {
        var plain = SearchText.Plain("See [the offer](https://shop.example/farba)\nand https://other.example/x now");

        Assert.Equal("See [the offer] and now", plain);
    }

    static SearchHit? Match(SearchEntry entry, string query) => SearchMatcher.Match(entry, SearchNeedle.From(query));

    static SearchEntry Entry(
        string name, string key = "key", IReadOnlyList<string>? secondary = null, string longText = "",
        SearchFinish finish = SearchFinish.None, long recency = 0) =>
        new(key, SearchHitKind.Task, name, "", "/x", secondary, longText, finish, recency);
}
