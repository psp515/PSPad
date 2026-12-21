using MudBlazor;
using MudBlazor.Utilities;

namespace PSPad.App.Theme;

public static class ChartTheme
{
    public const int MaxCategories = 6;

    public const double MinimumHueDistance = 20;

    sealed record Pair(string Light, string Dark);

    static readonly Pair Purple = new("#6A4FB3", "#B39DDB");
    static readonly Pair Teal = new("#00796B", "#4DB6AC");
    static readonly Pair Pink = new(Colors.Pink.Darken3, Colors.Pink.Lighten3);
    static readonly Pair Brown = new(Colors.Brown.Default, Colors.Brown.Lighten3);

    public static ChartColors ColorsOf(MudTheme theme, bool dark)
    {
        Palette palette = dark ? theme.PaletteDark : theme.PaletteLight;
        var accent = palette.Primary;
        var candidates = new[]
        {
            palette.Info,
            palette.Success,
            new MudColor(dark ? Purple.Dark : Purple.Light),
            new MudColor(dark ? Teal.Dark : Teal.Light),
            palette.Warning,
            new MudColor(dark ? Pink.Dark : Pink.Light),
            new MudColor(dark ? Brown.Dark : Brown.Light)
        };
        var others = candidates.Where(colour => !Near(colour, accent)).Take(MaxCategories - 1);

        return new ChartColors(
            Hex(accent),
            Hex(palette.TextSecondary),
            Hex(palette.Success),
            Hex(palette.Error),
            [Hex(accent), .. others.Select(Hex)],
            Hex(palette.TextSecondary));
    }

    public static string CssVariables(MudTheme theme, bool dark)
    {
        var colors = ColorsOf(theme, dark);
        var categories = string.Concat(colors.Categorical.Select((colour, index) => $"--pspad-chart-{index + 1}:{colour};"));

        return categories
            + $"--pspad-chart-series:{colors.Series};"
            + $"--pspad-chart-comparison:{colors.Comparison};"
            + $"--pspad-chart-positive:{colors.Positive};"
            + $"--pspad-chart-negative:{colors.Negative};"
            + $"--pspad-chart-other:{colors.Other};";
    }

    static bool Near(MudColor colour, MudColor accent)
    {
        if (accent.S < 0.15)
        {
            return false;
        }

        var distance = Math.Abs(colour.H - accent.H) % 360;
        return Math.Min(distance, 360 - distance) < MinimumHueDistance;
    }

    static string Hex(MudColor color) => color.ToString(MudColorOutputFormats.Hex);
}
