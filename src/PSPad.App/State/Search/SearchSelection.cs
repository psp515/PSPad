namespace PSPad.App.State.Search;

public sealed class SearchSelection
{
    IReadOnlyList<SearchHit> _hits = [];

    public event Action? Changed;

    public string? ActiveKey { get; private set; }

    public string? Origin { get; set; }

    public SearchHit? Chosen => _hits.FirstOrDefault(hit => hit.Key == ActiveKey) ?? _hits.FirstOrDefault();

    public static string ElementId(string key) => $"search-hit-{key}";

    public void Show(IReadOnlyList<SearchHit> hits)
    {
        _hits = hits;

        if (hits.All(hit => hit.Key != ActiveKey))
        {
            ActiveKey = null;
        }

        Changed?.Invoke();
    }

    public void Move(int step)
    {
        if (_hits.Count == 0)
        {
            return;
        }

        var current = -1;

        for (var index = 0; index < _hits.Count; index++)
        {
            if (_hits[index].Key == ActiveKey)
            {
                current = index;
            }
        }

        var next = current < 0 ? (step > 0 ? 0 : _hits.Count - 1) : Math.Clamp(current + step, 0, _hits.Count - 1);
        ActiveKey = _hits[next].Key;
        Changed?.Invoke();
    }
}
