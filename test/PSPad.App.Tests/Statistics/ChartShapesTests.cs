using PSPad.App.Statistics;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.Statistics;

[UnitTest]
public class ChartShapesTests
{
    [Fact]
    public void NoPointsDrawNothing() => Assert.Equal(ChartShape.Nothing, ChartShapes.Of([]));

    [Fact]
    public void AnAllZeroRangeDrawsNothing() => Assert.Equal(ChartShape.Nothing, ChartShapes.Of([0, 0, 0, 0]));

    [Fact]
    public void OneDayWithNumbersIsTooLittleToDraw() => Assert.Equal(ChartShape.OnePoint, ChartShapes.Of([0, 0, 0, 7]));

    [Fact]
    public void TwoDaysWithNumbersAreEnough() => Assert.Equal(ChartShape.Enough, ChartShapes.Of([0, 2, 0, 7]));
}
