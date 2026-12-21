using PSPad.Module.Tasks.Lists;

namespace PSPad.App.State.Search;

public sealed class SearchEntry
{
    public SearchEntry(
        string key, SearchHitKind kind, string name, string path, string href,
        IReadOnlyList<string>? secondary = null, string longText = "",
        SearchFinish finish = SearchFinish.None, long recency = 0, ListKind? listKind = null)
    {
        Key = key;
        Kind = kind;
        Name = name;
        Path = path;
        Href = href;
        Secondary = [.. (secondary ?? []).Where(text => text.Length > 0)];
        LongText = longText;
        Finish = finish;
        Recency = recency;
        ListKind = listKind;
        FoldedName = SearchText.Fold(name);
        FoldedSecondary = [.. Secondary.Select(SearchText.Fold)];
        FoldedLongText = SearchText.Fold(longText);
    }

    public string Key { get; }

    public SearchHitKind Kind { get; }

    public string Name { get; }

    public string Path { get; }

    public string Href { get; }

    public IReadOnlyList<string> Secondary { get; }

    public string LongText { get; }

    public SearchFinish Finish { get; }

    public long Recency { get; }

    public ListKind? ListKind { get; }

    public string FoldedName { get; }

    public IReadOnlyList<string> FoldedSecondary { get; }

    public string FoldedLongText { get; }

    public bool Finished => Finish != SearchFinish.None;
}
