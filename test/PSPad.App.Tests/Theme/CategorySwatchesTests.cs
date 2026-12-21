using PSPad.App.Theme;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.Theme;

[UnitTest]
public class CategorySwatchesTests
{
    static readonly string[] Palette = ["a", "b", "c", "d", "e", "f"];

    [Fact]
    public void CategoriesTakeThePaletteInOrder()
    {
        var swatches = CategorySwatches.For(["Home", "Food", "Car"], Palette, "grey", "Other");

        Assert.Equal(["a", "b", "c"], swatches);
    }

    [Fact]
    public void CategoriesPastThePaletteReadAsOther()
    {
        var swatches = CategorySwatches.For(["1", "2", "3", "4", "5", "6", "7", "8"], Palette, "grey", "Other");

        Assert.Equal(["a", "b", "c", "d", "e", "f", "grey", "grey"], swatches);
    }

    [Fact]
    public void TheOtherCategoryIsGreyAndTakesNoPaletteSlot()
    {
        var swatches = CategorySwatches.For(["Home", "other", "Food"], Palette, "grey", "Other");

        Assert.Equal(["a", "grey", "b"], swatches);
    }

    [Fact]
    public void CssVariablesFollowTheChartTokens()
    {
        var swatches = CategorySwatches.Css(["Home", "Food", "Other"], "Other");

        Assert.Equal(["var(--pspad-chart-1)", "var(--pspad-chart-2)", "var(--pspad-chart-other)"], swatches);
    }
}
