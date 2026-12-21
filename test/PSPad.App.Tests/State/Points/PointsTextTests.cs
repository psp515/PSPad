using PSPad.App.State.Points;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Points;

[UnitTest]
public class PointsTextTests
{
    [Theory]
    [InlineData(-2, "−2")]
    [InlineData(0, "0")]
    [InlineData(128, "128")]
    public void AFigureShowsNoPlusAndATrueMinus(int points, string expected) =>
        Assert.Equal(expected, PointsText.Figure(points));

    [Theory]
    [InlineData(-3, "−3")]
    [InlineData(0, "0")]
    [InlineData(5, "+5")]
    public void ASignedResultAlwaysShowsItsSign(int points, string expected) =>
        Assert.Equal(expected, PointsText.Signed(points));
}
