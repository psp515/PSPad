namespace PSPad.App.State.Search;

public sealed class SearchSelection
{
    IReadOnlyList<SearchHit> _hits = [];
    bool _openRequested;

    public event Action? Changed;

    public string? ActiveKey { get; private set; }

    public SearchHit? Chosen => _hits.FirstOrDefault(hit => hit.Key == ActiveKey);

    public static string ElementId(string key) => $"search-hit-{key}";

    public void Show(IReadOnlyList<SearchHit> hits)
    {
        _hits = hits;

        if (hits.All(hit => hit.Key != ActiveKey))
        {
            ActiveKey = hits.Count > 0 ? hits[0].Key : null;
        }

        Changed?.Invoke();
    }

    public void Move(int step)
    {
        if (_hits.Count == 0)
        {
            return;
        }

        var current = Math.Max(0, IndexOf(ActiveKey));
        ActiveKey = _hits[Math.Clamp(current + step, 0, _hits.Count - 1)].Key;
        Changed?.Invoke();
    }

    public void RequestOpen() => _openRequested = true;

    public bool TakeOpenRequest()
    {
        var requested = _openRequested;
        _openRequested = false;
        return requested;
    }

    int IndexOf(string? key)
    {
        for (var index = 0; index < _hits.Count; index++)
        {
            if (_hits[index].Key == key)
            {
                return index;
            }
        }

        return -1;
    }
}
