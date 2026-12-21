namespace PSPad.App.State.Search;

public sealed record SearchNeedle(string Whole, IReadOnlyList<string> Terms)
{
    public const int MaxLength = 100;

    public bool IsEmpty => Terms.Count == 0;

    public static SearchNeedle From(string query)
    {
        var trimmed = query.Trim();
        var capped = trimmed.Length > MaxLength ? trimmed[..MaxLength].Trim() : trimmed;
        var whole = SearchText.Fold(capped);
        return new SearchNeedle(whole, whole.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
