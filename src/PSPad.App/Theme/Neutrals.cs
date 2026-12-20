using MudBlazor;
using MudBlazor.Utilities;

namespace PSPad.App.Theme;

public sealed record Neutrals(
    MudColor Background,
    MudColor Surface,
    MudColor Appbar,
    MudColor Raised,
    MudColor MessageGround,
    MudColor TextPrimary,
    MudColor TextSecondary)
{
    public static Neutrals Dark(MudColor accent) => new(
        Tinted(accent, 0.12, 0.05),
        Tinted(accent, 0.10, 0.08),
        Tinted(accent, 0.10, 0.12),
        Tinted(accent, 0.09, 0.10),
        Tinted(accent, 0.08, 0.17),
        Tinted(accent, 0.22, 0.93),
        Tinted(accent, 0.08, 0.69));

    public static Neutrals Light(MudColor accent) => new(
        Tinted(accent, 0.30, 0.95),
        new MudColor(Colors.Shades.White),
        new MudColor(Colors.Shades.White),
        new MudColor(Colors.Shades.White),
        new MudColor(Colors.Shades.White),
        Tinted(accent, 0.15, 0.10),
        Tinted(accent, 0.08, 0.38));

    static MudColor Tinted(MudColor accent, double saturation, double lightness) =>
        new(accent.H, accent.S == 0 ? 0 : saturation, lightness, 255);
}
