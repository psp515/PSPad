using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PSPad.App.State.Search;

public static partial class SearchText
{
    public static string Fold(string text) =>
        string.Create(text.Length, text, static (folded, source) =>
        {
            for (var index = 0; index < source.Length; index++)
            {
                folded[index] = Fold(source[index]);
            }
        });

    public static string Plain(string markdown) =>
        Whitespace().Replace(BareUrl().Replace(LinkTarget().Replace(markdown, "]"), ""), " ").Trim();

    static char Fold(char letter)
    {
        if (letter < 128)
        {
            return char.ToLowerInvariant(letter);
        }

        if (letter is 'ł' or 'Ł')
        {
            return 'l';
        }

        if (char.IsSurrogate(letter))
        {
            return letter;
        }

        foreach (var part in letter.ToString().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(part) != UnicodeCategory.NonSpacingMark)
            {
                return char.ToLowerInvariant(part);
            }
        }

        return letter;
    }

    [GeneratedRegex(@"\]\([^)]*\)")]
    private static partial Regex LinkTarget();

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex BareUrl();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
