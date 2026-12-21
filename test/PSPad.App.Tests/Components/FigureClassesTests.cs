using PSPad.App.Components;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.Components;

[UnitTest]
public class FigureClassesTests
{
    [Theory]
    [InlineData(FigureSize.Strip, "pspad-figure-size-strip")]
    [InlineData(FigureSize.Hero, "pspad-figure-size-hero")]
    [InlineData(FigureSize.Row, "pspad-figure-size-row")]
    public void AFigureCarriesItsSizeClass(FigureSize size, string expected)
    {
        Assert.Contains(expected, Tokens(FigureClasses.Of(size, FigureTone.Default, "")));
    }

    [Theory]
    [InlineData(FigureSize.Strip)]
    [InlineData(FigureSize.Hero)]
    [InlineData(FigureSize.Row)]
    public void AFigureNeverCarriesTheStripContainerClass(FigureSize size)
    {
        Assert.DoesNotContain("pspad-figure-strip", Tokens(FigureClasses.Of(size, FigureTone.Default, "")));
    }

    [Theory]
    [InlineData(FigureTone.Positive, "pspad-figure-positive")]
    [InlineData(FigureTone.Negative, "pspad-figure-negative")]
    public void ATonedFigureCarriesItsToneClass(FigureTone tone, string expected)
    {
        Assert.Contains(expected, Tokens(FigureClasses.Of(FigureSize.Strip, tone, "")));
    }

    [Fact]
    public void ExtraClassesFollowTheFigureClasses()
    {
        Assert.Equal(["pspad-figure", "pspad-figure-size-row", "wide"],
            Tokens(FigureClasses.Of(FigureSize.Row, FigureTone.Default, "wide")));
    }

    static string[] Tokens(string classes) => classes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
