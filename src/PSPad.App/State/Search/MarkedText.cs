namespace PSPad.App.State.Search;

public sealed record MarkedText(string Text, IReadOnlyList<MarkedRange> Marks)
{
    public static MarkedText Plain(string text) => new(text, []);

    public static MarkedText Of(string text, IReadOnlyList<string> terms)
    {
        var folded = SearchText.Fold(text);
        var found = new List<MarkedRange>();

        foreach (var term in terms)
        {
            for (var at = folded.IndexOf(term, StringComparison.Ordinal);
                 at >= 0;
                 at = folded.IndexOf(term, at + term.Length, StringComparison.Ordinal))
            {
                found.Add(new MarkedRange(at, term.Length));
            }
        }

        return new MarkedText(text, Merge(found));
    }

    public IReadOnlyList<MarkedSegment> Segments
    {
        get
        {
            var segments = new List<MarkedSegment>();
            var at = 0;

            foreach (var mark in Marks)
            {
                if (mark.Start > at)
                {
                    segments.Add(new MarkedSegment(Text[at..mark.Start], false));
                }

                segments.Add(new MarkedSegment(Text.Substring(mark.Start, mark.Length), true));
                at = mark.Start + mark.Length;
            }

            if (at < Text.Length)
            {
                segments.Add(new MarkedSegment(Text[at..], false));
            }

            return segments;
        }
    }

    static IReadOnlyList<MarkedRange> Merge(List<MarkedRange> found)
    {
        var merged = new List<MarkedRange>();

        foreach (var mark in found.OrderBy(mark => mark.Start).ThenByDescending(mark => mark.Length))
        {
            if (merged.Count > 0 && merged[^1] is var last && mark.Start <= last.Start + last.Length)
            {
                var end = Math.Max(last.Start + last.Length, mark.Start + mark.Length);
                merged[^1] = new MarkedRange(last.Start, end - last.Start);
            }
            else
            {
                merged.Add(mark);
            }
        }

        return merged;
    }
}
