using Microsoft.Extensions.Localization;
using PSPad.App.Resources;
using PSPad.App.State;
using PSPad.App.Tests.Localization;
using PSPad.Module.Tasks.Goals;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
[Collection("Culture")]
public class GoalStatusMessageTests : IDisposable
{
    static readonly IStringLocalizer<GoalsStrings> Strings = TestLocalizers.For<GoalsStrings>();

    readonly CultureScope _culture = new("en-GB");

    public void Dispose() => _culture.Dispose();

    [Theory]
    [InlineData(GoalStatus.Achieved, "Run 10k marked achieved")]
    [InlineData(GoalStatus.NotAchieved, "Run 10k marked not achieved")]
    [InlineData(GoalStatus.InProgress, "Run 10k reopened")]
    public void OneGoalIsNamed(GoalStatus status, string expected) =>
        Assert.Equal(expected, GoalStatusMessage.Of(["Run 10k"], status, Strings));

    [Fact]
    public void SeveralGoalsClosedTogetherAreCounted() =>
        Assert.Equal("2 goals marked not achieved", GoalStatusMessage.Of(["Run 10k", "Swim"], GoalStatus.NotAchieved, Strings));

    [Theory]
    [InlineData(GoalStatus.Achieved, "Oznaczono „Bieg” jako osiągnięty")]
    [InlineData(GoalStatus.NotAchieved, "Oznaczono „Bieg” jako nieosiągnięty")]
    [InlineData(GoalStatus.InProgress, "Otwarto ponownie „Bieg”")]
    public void PolishQuotesTheName(GoalStatus status, string expected)
    {
        CultureScope.Use("pl-PL");

        Assert.Equal(expected, GoalStatusMessage.Of(["Bieg"], status, Strings));
    }
}
