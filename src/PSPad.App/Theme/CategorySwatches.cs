namespace PSPad.App.Theme;

public static class CategorySwatches
{
    const string OtherVariable = "var(--pspad-chart-other)";

    static readonly string[] Variables = [.. Enumerable.Range(1, ChartTheme.MaxCategories).Select(index => $"var(--pspad-chart-{index})")];

    public static IReadOnlyList<string> For(IReadOnlyList<string> names, IReadOnlyList<string> palette, string other, string otherName)
    {
        var next = 0;
        var swatches = new string[names.Count];
        for (var index = 0; index < names.Count; index++)
        {
            var isOther = string.Equals(names[index], otherName, StringComparison.OrdinalIgnoreCase);
            swatches[index] = !isOther && next < palette.Count ? palette[next++] : other;
        }

        return swatches;
    }

    public static IReadOnlyList<string> Css(IReadOnlyList<string> names, string otherName) =>
        For(names, Variables, OtherVariable, otherName);
}
