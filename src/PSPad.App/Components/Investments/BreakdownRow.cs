namespace PSPad.App.Components.Investments;

public sealed record BreakdownRow(
    string Key, string Label, string Text, decimal Amount, bool Signed, bool Lead, string? Secondary = null, string? Meta = null);
