namespace PSPad.App.State.Search;

public sealed record SearchSnapshot(IReadOnlyList<SearchEntry> Entries, bool Partial);
