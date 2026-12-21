namespace PSPad.App.State.Search;

public sealed record SearchQuery(string Text, bool Finished, IReadOnlySet<SearchGroupKind> Expanded)
{
    public const string Path = "/search";

    const string TextKey = "q";
    const string FinishedKey = "done";
    const string ExpandedKey = "all";

    public static readonly SearchQuery Empty = new("", false, new HashSet<SearchGroupKind>());

    public static SearchQuery Of(string? text, string? finished = null, string? expanded = null) => new(
        text ?? "",
        finished == "1",
        (expanded ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(SearchGroups.FromKey)
            .OfType<SearchGroupKind>()
            .ToHashSet());

    public static bool IsSearch(string baseRelativePath) =>
        baseRelativePath.Split('?', '#')[0].Trim('/').Equals(Path.Trim('/'), StringComparison.OrdinalIgnoreCase);

    public static SearchQuery From(string uri) => Of(
        Unescaped(QueryString.Value(uri, TextKey)),
        QueryString.Value(uri, FinishedKey),
        Unescaped(QueryString.Value(uri, ExpandedKey)));

    public string Href
    {
        get
        {
            var parts = new List<string>();

            if (Text.Length > 0)
            {
                parts.Add($"{TextKey}={Uri.EscapeDataString(Text)}");
            }

            if (Finished)
            {
                parts.Add($"{FinishedKey}=1");
            }

            if (Expanded.Count > 0)
            {
                parts.Add($"{ExpandedKey}={string.Join(',', Expanded.Order().Select(SearchGroups.KeyOf))}");
            }

            return parts.Count == 0 ? Path : $"{Path}?{string.Join('&', parts)}";
        }
    }

    public SearchQuery WithText(string text) => new(text, Finished, new HashSet<SearchGroupKind>());

    public SearchQuery WithFinished(bool finished) => this with { Finished = finished };

    public SearchQuery WithExpanded(SearchGroupKind group) =>
        this with { Expanded = Expanded.Append(group).ToHashSet() };

    static string? Unescaped(string? value) =>
        value is null ? null : Uri.UnescapeDataString(value.Replace('+', ' '));
}
