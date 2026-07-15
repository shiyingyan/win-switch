namespace WinSwitch.Core.Mru;

/// <summary>
/// Most-recently-used ordering of application keys (by process name).
/// Position 0 is the current foreground app; position 1 is the "previous" app
/// used for the macOS-style quick Cmd+Tab tap.
/// </summary>
public sealed class MruStore
{
    private readonly List<string> _keys = new();
    private readonly int _maxItems;

    public MruStore(int maxItems = 64)
    {
        _maxItems = maxItems;
    }

    /// <summary>Move <paramref name="key"/> to the front (most recent), adding it if new.</summary>
    public void Promote(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        _keys.Remove(key);
        _keys.Insert(0, key);
        if (_keys.Count > _maxItems) _keys.RemoveRange(_maxItems, _keys.Count - _maxItems);
    }

    /// <summary>
    /// Add <paramref name="key"/> at the end of the MRU if not already tracked,
    /// without promoting it to the front. Ensures all enumerated apps have a rank
    /// so they sort by Z-order fallback rather than int.MaxValue.
    /// </summary>
    public void EnsureTracked(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (!_keys.Contains(key))
        {
            _keys.Add(key);
            if (_keys.Count > _maxItems) _keys.RemoveRange(_maxItems, _keys.Count - _maxItems);
        }
    }

    /// <summary>The previous (second-most-recent) app key, or null if fewer than 2 are tracked.</summary>
    public string? Previous() => _keys.Count >= 2 ? _keys[1] : null;

    /// <summary>MRU rank of a key (0 = most recent); -1 if not tracked.</summary>
    public int Rank(string key) => _keys.IndexOf(key);

    public IReadOnlyList<string> Order => _keys;

    public void Clear() => _keys.Clear();
}
