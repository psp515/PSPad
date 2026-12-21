using MudBlazor;
using MudBlazor.Charts;

namespace PSPad.App.Theme;

public sealed record ChartColors(
    string Series,
    string Comparison,
    string Positive,
    string Negative,
    IReadOnlyList<string> Categorical,
    string Other)
{
    public TOptions SingleOptions<TOptions>() where TOptions : DefaultChartOptions, new() => Options<TOptions>([Series]);

    public TOptions ComparisonOptions<TOptions>() where TOptions : DefaultChartOptions, new() =>
        Options<TOptions>([Series, Comparison]);

    public TOptions DivergingOptions<TOptions>() where TOptions : DefaultChartOptions, new() =>
        Options<TOptions>([Positive, Negative]);

    public TOptions CategoricalOptions<TOptions>(int count) where TOptions : DefaultChartOptions, new() =>
        Options<TOptions>([.. CategoriesFor(count)]);

    public IEnumerable<string> CategoriesFor(int count) =>
        Enumerable.Range(0, Math.Max(1, count)).Select(index => index < Categorical.Count ? Categorical[index] : Other);

    static TOptions Options<TOptions>(string[] palette) where TOptions : DefaultChartOptions, new()
    {
        var options = new TOptions { ChartPalette = palette, ShowLegend = false };
        if (options is DefaultAxisChartOptions axis)
        {
            axis.YAxisLines = true;
            axis.XAxisLines = false;
        }

        if (options is DefaultAxisLineChartOptions line)
        {
            line.LineStrokeWidth = 2;
            line.ShowDataMarkers = false;
        }

        if (options is StackedBarChartOptions stacked)
        {
            stacked.ShowZeroValues = false;
        }

        return options;
    }
}
