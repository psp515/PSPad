using PSPad.App.State;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class GoalYearWindowTests
{
    static readonly int[] EightYears = [.. Enumerable.Range(2019, 8)];

    [Fact]
    public void FewerYearsThanTheWindowShowsThemAll() =>
        Assert.Equal([2025, 2026], GoalYearWindow.Around([2025, 2026], 2026));

    [Fact]
    public void TheLastYearShowsTheFourBeforeIt() =>
        Assert.Equal([2022, 2023, 2024, 2025, 2026], GoalYearWindow.Around(EightYears, 2026));

    [Fact]
    public void TheFirstYearShowsTheFourAfterIt() =>
        Assert.Equal([2019, 2020, 2021, 2022, 2023], GoalYearWindow.Around(EightYears, 2019));

    [Fact]
    public void AMiddleYearSitsInTheMiddle() =>
        Assert.Equal([2021, 2022, 2023, 2024, 2025], GoalYearWindow.Around(EightYears, 2023));

    [Fact]
    public void ThisYearIsOfferedWhenTheWindowLeavesItOut() =>
        Assert.True(GoalYearWindow.LeavesOut(EightYears, 2019, 2026));

    [Fact]
    public void ThisYearIsNotOfferedWhenItIsInTheWindow() =>
        Assert.False(GoalYearWindow.LeavesOut(EightYears, 2023, 2025));
}
