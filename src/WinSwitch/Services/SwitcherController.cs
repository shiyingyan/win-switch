using WinSwitch.Core.Models;
using WinSwitch.Core.Mru;
using WinSwitch.Core.Switcher;

namespace WinSwitch.Services;

public sealed class SwitcherOpenedEventArgs : EventArgs
{
    public IReadOnlyList<AppEntry> Apps { get; init; } = Array.Empty<AppEntry>();
    public int SelectedIndex { get; init; }
}

public sealed class SwitcherSelectionEventArgs : EventArgs
{
    public int SelectedIndex { get; init; }
}

/// <summary>
/// Orchestrates the app switcher: on open, snapshot & MRU-sort apps and set the
/// initial selection to the previous app; on cycle, move selection with wrap; on
/// dismiss, activate the selected app's window. The overlay (P4) subscribes to
/// <see cref="Opened"/>/<see cref="SelectionChanged"/>/<see cref="Closed"/>.
/// </summary>
public sealed class SwitcherController
{
    private readonly WindowEnumerationService _enumeration;
    private readonly ForegroundActivator _activator;
    private readonly MruStore _mru;
    private readonly SwitcherState _state = new();
    private IReadOnlyList<AppEntry> _apps = Array.Empty<AppEntry>();

    public event EventHandler<SwitcherOpenedEventArgs>? Opened;
    public event EventHandler<SwitcherSelectionEventArgs>? SelectionChanged;
    public event EventHandler? Closed;

    public SwitcherController(WindowEnumerationService enumeration, ForegroundActivator activator, MruStore mru)
    {
        _enumeration = enumeration;
        _activator = activator;
        _mru = mru;
    }

    public IReadOnlyList<AppEntry> CurrentApps => _apps;
    public int SelectedIndex => _state.SelectedIndex;
    public bool IsActive => _state.IsActive;

    public void Show(SwitcherDirection direction)
    {
        var fgName = WindowEnumerationService.GetForegroundProcessName();
        if (fgName != null) _mru.Promote(fgName);

        var enumerated = _enumeration.EnumerateApps();
        foreach (var app in enumerated)
            _mru.EnsureTracked(app.Key);

        _apps = SortByMru(enumerated);
        DebugLog.Log($"Show: apps.Count={_apps.Count}");
        if (_apps.Count == 0) return;

        // macOS: initial selection is the PREVIOUS app (index 1), current app sits at 0.
        int initial = _apps.Count >= 2 ? 1 : 0;
        _state.Open(_apps.Count, initial);
        DebugLog.Log($"Show: Opened idx={initial}");
        Opened?.Invoke(this, new SwitcherOpenedEventArgs { Apps = _apps, SelectedIndex = initial });
    }

    public void Cycle(SwitcherDirection direction)
    {
        if (!_state.IsActive) return;
        _state.Move(direction);
        DebugLog.Log($"Cycle: idx={_state.SelectedIndex}");
        SelectionChanged?.Invoke(this, new SwitcherSelectionEventArgs { SelectedIndex = _state.SelectedIndex });
    }

    /// <summary>Set the selected index to <paramref name="index"/> and immediately dismiss (activate the target).</summary>
    public void SelectAndDismiss(int index)
    {
        if (!_state.IsActive) return;
        _state.SetSelectedIndex(index);
        DebugLog.Log($"SelectAndDismiss: idx={_state.SelectedIndex}");
        Dismiss();
    }

    public void Dismiss()
    {
        if (!_state.IsActive) return;
        int idx = _state.Close();
        DebugLog.Log($"Dismiss: idx={idx}");
        Closed?.Invoke(this, EventArgs.Empty);

        if (_apps.Count >= 2 && idx >= 0 && idx < _apps.Count)
        {
            var hwnd = _apps[idx].Windows[0].Hwnd;
            _activator.Activate(hwnd);
            _mru.Promote(_apps[idx].Key);
        }
        _apps = Array.Empty<AppEntry>();
        ForegroundActivator.ReleaseStuckModifiers();
    }

    private IReadOnlyList<AppEntry> SortByMru(IReadOnlyList<AppEntry> apps)
    {
        return apps
            .OrderBy(a => { int r = _mru.Rank(a.Key); return r < 0 ? int.MaxValue : r; })
            .ThenBy(a => a.Key)
            .ToList();
    }
}
