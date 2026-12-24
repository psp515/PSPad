using PSPad.App.State;
using PSPad.Module.Tasks.Goals;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class GoalRowMenuTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACurrentYearRowOffersOnlyNotAchieved(bool phone) =>
        Assert.Equal([GoalStatus.NotAchieved], GoalRowMenu.Statuses(GoalStatus.InProgress, pastYear: false, phone));

    [Fact]
    public void ADesktopPastYearRowOffersNoStatus() =>
        Assert.Empty(GoalRowMenu.Statuses(GoalStatus.InProgress, pastYear: true, phone: false));

    [Fact]
    public void APhonePastYearRowOffersNotAchieved() =>
        Assert.Equal([GoalStatus.NotAchieved], GoalRowMenu.Statuses(GoalStatus.InProgress, pastYear: true, phone: true));

    [Theory]
    [InlineData(GoalStatus.Achieved, GoalStatus.InProgress, GoalStatus.NotAchieved)]
    [InlineData(GoalStatus.NotAchieved, GoalStatus.InProgress, GoalStatus.Achieved)]
    public void AClosedRowOffersTheOtherTwo(GoalStatus status, GoalStatus first, GoalStatus second)
    {
        Assert.Equal([first, second], GoalRowMenu.Statuses(status, pastYear: true, phone: false));
        Assert.Equal([first, second], GoalRowMenu.Statuses(status, pastYear: false, phone: true));
    }
}
