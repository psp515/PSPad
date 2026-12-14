using PSPad.App.State;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class AreaFiguresTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 0, 100)]
    [InlineData(0, 3, 0)]
    [InlineData(1, 3, 25)]
    public void DoneShareIsDoneThisMonthAgainstDoneAndStillOpen(int doneThisMonth, int open, double share)
    {
        var figures = new AreaFigures(Guid.NewGuid(), "Home", 1, open, 0, 0, 0, doneThisMonth);

        Assert.Equal(share, figures.DoneShare);
    }
}
