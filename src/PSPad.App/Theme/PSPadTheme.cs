using MudBlazor;
using MudBlazor.Utilities;

namespace PSPad.App.Theme;

public static class PSPadTheme
{
    const string AmberInk = "#241A06";

    sealed record Shades(string Light, string LightSecondary, string Dark, string DarkSecondary, string? DarkInk = null);

    static readonly Dictionary<Accent, Shades> AccentShades = new()
    {
        [Accent.Amber] = new("#8A5A00", "#6B4500", "#F2B84B", "#F7CF7F", AmberInk),
        [Accent.Green] = new(Colors.Green.Darken3, Colors.Green.Darken4, Colors.Green.Lighten2, Colors.Green.Lighten4),
        [Accent.Teal] = new(Colors.Teal.Darken3, Colors.Teal.Darken4, Colors.Teal.Lighten2, Colors.Teal.Lighten4),
        [Accent.Blue] = new(Colors.Blue.Darken3, Colors.Blue.Darken4, Colors.Blue.Lighten2, Colors.Blue.Lighten4),
        [Accent.Indigo] = new(Colors.Indigo.Default, Colors.Indigo.Darken3, Colors.Indigo.Lighten2, Colors.Indigo.Lighten4),
        [Accent.Purple] = new(Colors.DeepPurple.Default, Colors.DeepPurple.Darken3, Colors.DeepPurple.Lighten3, Colors.DeepPurple.Lighten4),
        [Accent.Pink] = new(Colors.Pink.Darken2, Colors.Pink.Darken4, Colors.Pink.Lighten2, Colors.Pink.Lighten4),
        [Accent.Orange] = new(Colors.DeepOrange.Darken4, Colors.Brown.Darken2, Colors.Orange.Lighten2, Colors.Orange.Lighten4)
    };

    static readonly string DarkText = Colors.Gray.Darken4;

    static readonly Dictionary<Accent, MudTheme> Themes =
        AccentShades.ToDictionary(pair => pair.Key, pair => Build(pair.Value));

    public static IReadOnlyList<Accent> Presets { get; } = [.. AccentShades.Keys];

    public static MudTheme For(Accent accent) => Themes[accent];

    public static MudTheme ForCustom(string color) => Build(Derive(new MudColor(color)));

    public static Neutrals NeutralsOf(MudTheme theme, bool dark) =>
        dark ? Neutrals.Dark(theme.PaletteLight.Primary) : Neutrals.Light(theme.PaletteLight.Primary);

    public static string Swatch(Accent accent, bool dark) => dark ? AccentShades[accent].Dark : AccentShades[accent].Light;

    static Shades Derive(MudColor picked)
    {
        var ground = Neutrals.Light(picked).Background;
        var light = ColorContrast.DeepenUntil(picked, shade => ColorContrast.Ratio(shade, ground) >= 4.5);
        var dark = ColorContrast.LightenUntil(picked, shade => ColorContrast.Ratio(shade, DarkText) >= 4.5);

        return new(
            Hex(light),
            Hex(light.SetL(Math.Max(0, light.L - 0.1))),
            Hex(dark),
            Hex(dark.SetL(Math.Min(1, dark.L + 0.15))));
    }

    static string Hex(MudColor color) => color.ToString(MudColorOutputFormats.Hex);

    static MudTheme Build(Shades accent)
    {
        var light = Neutrals.Light(new MudColor(accent.Light));
        var dark = Neutrals.Dark(new MudColor(accent.Light));
        var darkInk = accent.DarkInk ?? DarkText;

        return new()
        {
            PaletteLight = new PaletteLight
            {
                Primary = accent.Light,
                PrimaryContrastText = Colors.Shades.White,
                Secondary = accent.LightSecondary,
                SecondaryContrastText = Colors.Shades.White,
                Error = Colors.Red.Darken3,
                Warning = Colors.DeepOrange.Darken3,
                Success = Colors.Green.Darken3,
                Info = Colors.Blue.Darken2,
                Background = light.Background,
                Surface = light.Surface,
                AppbarBackground = light.Appbar,
                AppbarText = light.TextPrimary,
                DrawerBackground = light.Surface,
                DrawerText = light.TextPrimary,
                DrawerIcon = accent.Light,
                LinesDefault = Colors.Gray.Darken1,
                TableLines = Colors.Gray.Darken1,
                TextPrimary = light.TextPrimary,
                TextSecondary = light.TextSecondary,
                ActionDefault = light.TextSecondary
            },
            PaletteDark = new PaletteDark
            {
                Primary = accent.Dark,
                PrimaryContrastText = darkInk,
                Secondary = accent.DarkSecondary,
                SecondaryContrastText = darkInk,
                Error = "#F28B82",
                Warning = Colors.DeepOrange.Lighten2,
                Success = Colors.Green.Lighten2,
                Info = Colors.Blue.Lighten2,
                Background = dark.Background,
                Surface = dark.Surface,
                AppbarBackground = dark.Appbar,
                AppbarText = dark.TextPrimary,
                DrawerBackground = dark.Surface,
                DrawerText = dark.TextPrimary,
                DrawerIcon = accent.Dark,
                LinesDefault = Colors.Gray.Darken1,
                TableLines = Colors.Gray.Darken1,
                TextPrimary = dark.TextPrimary,
                TextSecondary = dark.TextSecondary,
                ActionDefault = dark.TextSecondary
            },
            Typography = new Typography
            {
                Button = new ButtonTypography { TextTransform = "none" }
            },
            LayoutProperties = new LayoutProperties
            {
                DefaultBorderRadius = "12px",
                DrawerWidthLeft = "260px"
            }
        };
    }
}
