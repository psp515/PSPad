using MudBlazor;
using MudBlazor.Utilities;
using PSPad.App.Theme;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.Theme;

[UnitTest]
public class ChartThemeTests
{
    const double MinimumUiContrast = 3.0;

    public static TheoryData<string, bool> EveryAccentAndGround()
    {
        var data = new TheoryData<string, bool>();
        foreach (var accent in PSPadTheme.Presets.Select(preset => preset.ToString()).Concat(["#1565c0", "#ffeb3b", "#808080"]))
        {
            data.Add(accent, false);
            data.Add(accent, true);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryAccentAndGround))]
    public void EveryCategoryReadsOnARaisedTile(string accent, bool dark)
    {
        var theme = ThemeOf(accent);
        var raised = PSPadTheme.NeutralsOf(theme, dark).Raised;

        var colors = ChartTheme.ColorsOf(theme, dark);

        Assert.All(colors.Categorical.Append(colors.Other),
            colour => Assert.True(ColorContrast.Ratio(new MudColor(colour), raised) >= MinimumUiContrast, $"{colour} on {raised}"));
    }

    [Theory]
    [MemberData(nameof(EveryAccentAndGround))]
    public void SixDistinctCategoriesStartWithTheAccent(string accent, bool dark)
    {
        var theme = ThemeOf(accent);
        var categorical = ChartTheme.ColorsOf(theme, dark).Categorical;

        Assert.Equal(ChartTheme.MaxCategories, categorical.Count);
        Assert.Equal(categorical.Count, categorical.Select(Hex).Distinct().Count());
        Assert.Equal(Hex(PaletteOf(theme, dark).Primary), Hex(categorical[0]));
    }

    [Theory]
    [MemberData(nameof(EveryAccentAndGround))]
    public void NoOtherCategoryWearsTheAccentHue(string accent, bool dark)
    {
        var theme = ThemeOf(accent);
        var primary = PaletteOf(theme, dark).Primary;
        if (primary.S < 0.15)
        {
            return;
        }

        Assert.All(ChartTheme.ColorsOf(theme, dark).Categorical.Skip(1),
            colour => Assert.True(HueDistance(new MudColor(colour).H, primary.H) >= ChartTheme.MinimumHueDistance, $"{colour} beside {primary}"));
    }

    [Theory]
    [MemberData(nameof(EveryAccentAndGround))]
    public void ASingleSeriesIsTheAccent(string accent, bool dark)
    {
        var theme = ThemeOf(accent);
        var options = ChartTheme.ColorsOf(theme, dark).SingleOptions<BarChartOptions>();

        Assert.Equal([Hex(PaletteOf(theme, dark).Primary)], options.ChartPalette.Select(Hex));
        Assert.False(options.ShowLegend);
    }

    [Theory]
    [MemberData(nameof(EveryAccentAndGround))]
    public void AComparisonSitsInMutedTextBehindTheAccent(string accent, bool dark)
    {
        var theme = ThemeOf(accent);
        var palette = PaletteOf(theme, dark);
        var options = ChartTheme.ColorsOf(theme, dark).ComparisonOptions<LineChartOptions>();

        Assert.Equal([Hex(palette.Primary), Hex(palette.TextSecondary)], options.ChartPalette.Select(Hex));
    }

    [Theory]
    [MemberData(nameof(EveryAccentAndGround))]
    public void DivergingSeriesUseSuccessAboveAndErrorBelow(string accent, bool dark)
    {
        var theme = ThemeOf(accent);
        var palette = PaletteOf(theme, dark);
        var options = ChartTheme.ColorsOf(theme, dark).DivergingOptions<BarChartOptions>();

        Assert.Equal([Hex(palette.Success), Hex(palette.Error)], options.ChartPalette.Select(Hex));
    }

    [Fact]
    public void CategoriesPastSixFallIntoOther()
    {
        var colors = ChartTheme.ColorsOf(PSPadTheme.For(Accent.Amber), false);
        var options = colors.CategoricalOptions<StackedBarChartOptions>(8);

        Assert.Equal(8, options.ChartPalette.Length);
        Assert.Equal(colors.Categorical.Select(Hex), options.ChartPalette.Take(6).Select(Hex));
        Assert.All(options.ChartPalette.Skip(6), colour => Assert.Equal(Hex(colors.Other), Hex(colour)));
    }

    [Fact]
    public void StackedBarsDrawNothingForAZeroDay()
    {
        var colors = ChartTheme.ColorsOf(PSPadTheme.For(Accent.Amber), true);

        Assert.False(colors.ComparisonOptions<StackedBarChartOptions>().ShowZeroValues);
        Assert.False(colors.CategoricalOptions<StackedBarChartOptions>(3).ShowZeroValues);
    }

    [Fact]
    public void FewerCategoriesTakeTheFirstColours()
    {
        var colors = ChartTheme.ColorsOf(PSPadTheme.For(Accent.Teal), true);

        Assert.Equal(colors.Categorical.Take(3).Select(Hex), colors.CategoricalOptions<BarChartOptions>(3).ChartPalette.Select(Hex));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CustomChartsReadTheSameColoursFromCssVariables(bool dark)
    {
        var theme = PSPadTheme.For(Accent.Amber);
        var colors = ChartTheme.ColorsOf(theme, dark);
        var css = ChartTheme.CssVariables(theme, dark);

        for (var index = 0; index < ChartTheme.MaxCategories; index++)
        {
            Assert.Contains($"--pspad-chart-{index + 1}:{colors.Categorical[index]};", css);
        }

        Assert.Contains($"--pspad-chart-series:{colors.Series};", css);
        Assert.Contains($"--pspad-chart-comparison:{colors.Comparison};", css);
        Assert.Contains($"--pspad-chart-positive:{colors.Positive};", css);
        Assert.Contains($"--pspad-chart-negative:{colors.Negative};", css);
        Assert.Contains($"--pspad-chart-other:{colors.Other};", css);
    }

    static MudTheme ThemeOf(string accent) =>
        Enum.TryParse<Accent>(accent, out var preset) ? PSPadTheme.For(preset) : PSPadTheme.ForCustom(accent);

    static Palette PaletteOf(MudTheme theme, bool dark) => dark ? theme.PaletteDark : theme.PaletteLight;

    static string Hex(MudColor color) => color.ToString(MudColorOutputFormats.Hex).ToLowerInvariant();

    static string Hex(string color) => Hex(new MudColor(color));

    static double HueDistance(double a, double b)
    {
        var distance = Math.Abs(a - b) % 360;
        return Math.Min(distance, 360 - distance);
    }
}
