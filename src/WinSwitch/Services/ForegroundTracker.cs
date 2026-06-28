using WinSwitch.Core.Mru;
using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>
/// Tracks foreground window changes via SetWinEventHook(EVENT_SYSTEM_FOREGROUND)
/// and maintains the MRU order of applications in <see cref="MruStore"/>.
/// Callbacks arrive on the UI thread (WINEVENT_OUTOFCONTEXT + the dispatcher pump).
/// </summary>
public sealed class ForegroundTracker : IDisposable
{
    private readonly MruStore _mru;
    private readonly int _ownPid = Environment.ProcessId;
    private User32.WinEventDelegate? _proc;
    private IntPtr _hook;

    public ForegroundTracker(MruStore mru) => _mru = mru;

    public void Start()
    {
        _proc = OnForegroundChanged;
        _hook = User32.SetWinEventHook(
            User32.EVENT_SYSTEM_FOREGROUND, User32.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero, _proc, 0, 0, User32.WINEVENT_OUTOFCONTEXT);
    }

    private void OnForegroundChanged(IntPtr hWinEventHook, uint eMin, uint eMax, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (hwnd == IntPtr.Zero || idObject != 0 || idChild != 0) return;
        User32.GetWindowThreadProcessId(hwnd, out uint pid);
        if ((int)pid == _ownPid) return; // ignore our overlay / settings window

        var (name, _) = WindowEnumerationService.GetProcessInfo((int)pid);
        if (!string.IsNullOrEmpty(name))
            _mru.Promote(name);
    }

    /// <summary>Seed the MRU with the current foreground app.</summary>
    public void SeedCurrent()
    {
        var fg = User32.GetForegroundWindow();
        if (fg == IntPtr.Zero) return;
        User32.GetWindowThreadProcessId(fg, out uint pid);
        var (name, _) = WindowEnumerationService.GetProcessInfo((int)pid);
        if (!string.IsNullOrEmpty(name)) _mru.Promote(name);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) User32.UnhookWinEvent(_hook);
        _hook = IntPtr.Zero;
        _proc = null;
    }
}
