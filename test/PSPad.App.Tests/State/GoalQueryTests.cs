using PSPad.App.State;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class GoalQueryTests
{
    [Fact]
    public void AUrlWithNoQueryOpensNoGoal()
    {
        Assert.Null(GoalQuery.From("https://pspad.local/goals"));
        Assert.False(GoalQuery.IsNew("https://pspad.local/goals"));
    }

    [Fact]
    public void ANewGoalUrlIsNewAndOpensNoExistingGoal()
    {
        var uri = GoalQuery.ForNew("https://pspad.local/goals?task=" + Guid.NewGuid());

        Assert.Equal("https://pspad.local/goals?goal=new", uri);
        Assert.True(GoalQuery.IsNew(uri));
        Assert.Null(GoalQuery.From(uri));
    }

    [Fact]
    public void ANewGoalForAnotherYearKeepsTheYearAndDraftsItsDueDate()
    {
        var uri = GoalQuery.ForNew("https://pspad.local/goals?year=2025", new DateOnly(2025, 12, 31));

        Assert.Equal("https://pspad.local/goals?year=2025&goal=new&due=2025-12-31", uri);
        Assert.True(GoalQuery.IsNew(uri));
        Assert.Equal(new DateOnly(2025, 12, 31), GoalQuery.NewGoalDueFrom(uri));
    }

    [Fact]
    public void OpeningAndClosingAGoalPanelKeepsTheYear()
    {
        var goalId = Guid.NewGuid();
        var open = GoalQuery.For("https://pspad.local/goals?year=2025", goalId);

        Assert.Equal($"https://pspad.local/goals?year=2025&goal={goalId}", open);
        Assert.Equal("https://pspad.local/goals?year=2025", PanelQuery.Without(open));
    }

    [Fact]
    public void AnExistingGoalHasNoDraftDueDate()
    {
        Assert.Null(GoalQuery.NewGoalDueFrom($"https://pspad.local/goals?goal={Guid.NewGuid()}&due=2025-12-31"));
    }

    [Theory]
    [InlineData("https://pspad.local/goals", 2026)]
    [InlineData("https://pspad.local/goals?year=2025", 2025)]
    [InlineData("https://pspad.local/goals?year=1999", 2026)]
    [InlineData("https://pspad.local/goals?year=soon", 2026)]
    public void TheYearComesFromTheAddressWhenItHasGoals(string uri, int expected)
    {
        Assert.Equal(expected, GoalQuery.Year(uri, [2025, 2026], 2026));
    }

    [Fact]
    public void TheCurrentYearHasAPlainAddress()
    {
        Assert.Equal("https://pspad.local/goals", GoalQuery.ForYear("https://pspad.local/goals?year=2025", 2026, 2026));
        Assert.Equal("https://pspad.local/goals?year=2024", GoalQuery.ForYear("https://pspad.local/goals", 2024, 2026));
    }

    [Fact]
    public void TheGoalsListOfTheCurrentYearIsPlainAndAnotherYearCarriesIt()
    {
        Assert.Equal("/goals", GoalQuery.List(2026, 2026));
        Assert.Equal("/goals?year=2025", GoalQuery.List(2025, 2026));
    }

    [Fact]
    public void AGoalLinkCarriesAYearOtherThanTheCurrentOne()
    {
        var goalId = Guid.NewGuid();

        Assert.Equal($"/goals/{goalId}", GoalQuery.Page(goalId, 2026, 2026));
        Assert.Equal($"/goals/{goalId}?year=2025", GoalQuery.Page(goalId, 2025, 2026));
    }

    [Theory]
    [InlineData("https://pspad.local/goals/7?year=2025", "/goals?year=2025")]
    [InlineData("https://pspad.local/goals/7?year=2026", "/goals")]
    [InlineData("https://pspad.local/goals/7?year=soon", "/goals")]
    [InlineData("https://pspad.local/goals/7", "/goals")]
    public void TheWayBackKeepsTheYearInTheAddress(string uri, string expected)
    {
        Assert.Equal(expected, GoalQuery.ListFrom(uri, 2026));
    }
}
