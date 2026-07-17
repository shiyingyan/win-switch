using System.Windows.Threading;
using WinSwitch.Core.Mru;
using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>
/// Tracks foreground window changes by polling GetForegroundWindow on a dispatcher
/// timer and maintains the MRU order of applications in <see cref="MruStore"/>.
/// </summary>
public sealed class ForegroundTracker : IDisposable
{
    private readonly MruStore _mru;
    private readonly int _ownPid = Environment.ProcessId;
    private string? _lastForegroundName;
    private DispatcherTimer? _timer;

    public ForegroundTracker(MruStore mru) => _mru = mru;

    public void Start()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _timer.Tick += OnTimerTick;
        _timer.Start();
        DebugLog.Log("ForegroundTracker.Start: polling timer started (400ms)");
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var fg = User32.GetForegroundWindow();
        if (fg == IntPtr.Zero) return;
        User32.GetWindowThreadProcessId(fg, out uint pid);
        if ((int)pid == _ownPid) return;

        var (name, _) = WindowEnumerationService.GetProcessInfo((int)pid);
        if (string.IsNullOrEmpty(name) || name == _lastForegroundName) return;

        _lastForegroundName = name;
        _mru.Promote(name);
        DebugLog.Log($"ForegroundTracker: promoted '{name}' (pid={pid})");
    }

    /// <summary>Seed the MRU with the current foreground app.</summary>
    public void SeedCurrent()
    {
        var fg = User32.GetForegroundWindow();
        if (fg == IntPtr.Zero) return;
        User32.GetWindowThreadProcessId(fg, out uint pid);
        if ((int)pid == _ownPid) return;
        var (name, _) = WindowEnumerationService.GetProcessInfo((int)pid);
        if (!string.IsNullOrEmpty(name))
        {
            _lastForegroundName = name;
            _mru.Promote(name);
            DebugLog.Log($"ForegroundTracker.SeedCurrent: '{name}' (pid={pid})");
        }
    }

    public void Dispose()
    {
        if (_timer != null)
        {
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
            _timer = null;
        }
    }
}
