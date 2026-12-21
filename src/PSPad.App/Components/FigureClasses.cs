namespace PSPad.App.Components;

public static class FigureClasses
{
    public static string Of(FigureSize size, FigureTone tone, string extra)
    {
        var sizeClass = size switch
        {
            FigureSize.Hero => "pspad-figure-size-hero",
            FigureSize.Row => "pspad-figure-size-row",
            _ => "pspad-figure-size-strip"
        };
        var toneClass = tone switch
        {
            FigureTone.Positive => "pspad-figure-positive",
            FigureTone.Negative => "pspad-figure-negative",
            _ => ""
        };
        return string.Join(' ', new[] { "pspad-figure", sizeClass, toneClass, extra }
            .Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part.Trim()));
    }
}
