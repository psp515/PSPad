using System.Globalization;

namespace PSPad.App.State.Search;

public static class SearchMatcher
{
    public const int SnippetLength = 80;

    const int SnippetLead = 30;
    const string Cut = "…";

    public static SearchHit? Match(SearchEntry entry, SearchNeedle needle)
    {
        if (needle.IsEmpty)
        {
            return null;
        }

        string? secondaryOnly = null;
        string? longOnly = null;

        foreach (var term in needle.Terms)
        {
            if (entry.FoldedName.Contains(term, StringComparison.Ordinal))
            {
                continue;
            }

            if (SecondaryWith(entry, term) is not null)
            {
                secondaryOnly ??= term;
            }
            else if (entry.FoldedLongText.Contains(term, StringComparison.Ordinal))
            {
                longOnly ??= term;
            }
            else
            {
                return null;
            }
        }

        var rank = longOnly is not null ? 5 : secondaryOnly is not null ? 4 : NameRank(entry.FoldedName, needle);

        var snippet = longOnly is not null
            ? MarkedText.Of(Excerpt(entry.LongText, entry.FoldedLongText, longOnly), needle.Terms)
            : secondaryOnly is not null
                ? MarkedText.Of(SecondaryWith(entry, secondaryOnly)!, needle.Terms)
                : null;

        return new SearchHit(
            entry.Key, entry.Kind, MarkedText.Of(entry.Name, needle.Terms), entry.Path, snippet, entry.Href,
            entry.Finish, rank, entry.Recency, entry.ListKind);
    }

    public static IReadOnlyList<SearchHit> Order(IEnumerable<SearchHit> hits) =>
    [
        .. hits
            .OrderBy(hit => hit.Kind)
            .ThenBy(hit => hit.Rank)
            .ThenBy(hit => hit.Finish != SearchFinish.None)
            .ThenByDescending(hit => hit.Recency)
            .ThenBy(hit => hit.Name.Text, StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true))
    ];

    static int NameRank(string name, SearchNeedle needle) =>
        name.StartsWith(needle.Whole, StringComparison.Ordinal) ? 1
        : StartsAWord(name, needle.Terms[0]) ? 2
        : 3;

    static bool StartsAWord(string name, string term)
    {
        for (var at = name.IndexOf(term, StringComparison.Ordinal);
             at >= 0;
             at = name.IndexOf(term, at + 1, StringComparison.Ordinal))
        {
            if (at == 0 || !char.IsLetterOrDigit(name[at - 1]))
            {
                return true;
            }
        }

        return false;
    }

    static string? SecondaryWith(SearchEntry entry, string term)
    {
        for (var index = 0; index < entry.FoldedSecondary.Count; index++)
        {
            if (entry.FoldedSecondary[index].Contains(term, StringComparison.Ordinal))
            {
                return entry.Secondary[index];
            }
        }

        return null;
    }

    static string Excerpt(string text, string folded, string term)
    {
        if (text.Length <= SnippetLength)
        {
            return text;
        }

        var found = folded.IndexOf(term, StringComparison.Ordinal);
        var start = Math.Clamp(found - SnippetLead, 0, text.Length - SnippetLength);
        var body = text.Substring(start, SnippetLength).Trim();
        return $"{(start > 0 ? Cut : "")}{body}{(start + SnippetLength < text.Length ? Cut : "")}";
    }
}
