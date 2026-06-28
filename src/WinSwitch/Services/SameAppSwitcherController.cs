using WinSwitch.Core.Switcher;
using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>
/// Cycles through windows of the foreground application (macOS Cmd+` equivalent).
/// On the first Alt+`, snapshots the foreground app's windows (Z-order) and
/// activates the next one. Subsequent presses continue cycling. Alt release resets.
/// </summary>
public sealed class SameAppSwitcherController
{
    private readonly WindowEnumerationService _enumeration;
    private readonly ForegroundActivator _activator;

    private IReadOnlyList<IntPtr> _hwnds = Array.Empty<IntPtr>();
    private int _index = -1;
    private bool _active;

    public SameAppSwitcherController(WindowEnumerationService enumeration, ForegroundActivator activator)
    {
        _enumeration = enumeration;
        _activator = activator;
    }

    public bool IsActive => _active;

    public void Cycle(SwitcherDirection direction)
    {
        if (!_active)
        {
            StartCycle(direction);
            return;
        }
        Move(direction);
    }

    public void Reset()
    {
        _active = false;
        _hwnds = Array.Empty<IntPtr>();
        _index = -1;
        ForegroundActivator.ReleaseStuckModifiers();
    }

    private void StartCycle(SwitcherDirection direction)
    {
        var fg = User32.GetForegroundWindow();
        if (fg == IntPtr.Zero) return;

        User32.GetWindowThreadProcessId(fg, out uint pid);
        if (pid == 0) return;

        // Enumerate by process NAME, not PID: some apps (e.g. PowerShell) run
        // each top-level window in a separate process, so a PID query would
        // only find one window.
        var (name, _) = WindowEnumerationService.GetProcessInfo((int)pid);
        if (string.IsNullOrEmpty(name)) return;

        _hwnds = _enumeration.EnumerateWindowsForProcessName(name);
        if (_hwnds.Count < 2) return;

        _index = -1;
        for (int i = 0; i < _hwnds.Count; i++)
        {
            if (_hwnds[i] == fg) { _index = i; break; }
        }
        if (_index < 0) _index = 0;

        _active = true;
        DebugLog.Log($"SameAppSwitcher: start, { _hwnds.Count} windows, starting at idx={_index}");
        Move(direction);
    }

    private void Move(SwitcherDirection direction)
    {
        if (_hwnds.Count < 2) return;

        _index += direction == SwitcherDirection.Forward ? 1 : -1;
        if (_index >= _hwnds.Count) _index = 0;
        if (_index < 0) _index = _hwnds.Count - 1;

        DebugLog.Log($"SameAppSwitcher: activate idx={_index}");
        _activator.Activate(_hwnds[_index]);
    }
}
