using WinSwitch.Core.Models;
using WinSwitch.Core.Switcher;
using WinSwitch.Interop;

namespace WinSwitch.Services;

public sealed class SwitcherGestureEventArgs : EventArgs
{
    public SwitcherDirection Direction { get; init; }
}

/// <summary>
/// Pure-ish state machine (driven by the low-level hook) that interprets keyboard
/// gestures into switcher actions. Runs its logic on the hook thread — keep it O(1).
/// </summary>
public sealed class KeyboardSequenceDetector
{
    private readonly LowLevelKeyboardHook _hook;

    private bool _altDown;
    private bool _shiftDown;
    private bool _ctrlDown;
    private bool _inAppSwitcher;
    private bool _inSameAppSwitcher;
    private int _tabCount;
    private long _altDownTicks;
    private bool _suppressAltUp;

    public bool InterceptAltTab { get; set; } = true;
    public bool SameAppEnabled { get; set; } = true;
    public uint SameAppVirtualKey { get; set; } = 0xC0; // VK_OEM_3 = `

    /// <summary>Raised on the first Tab while Alt is held (open the overlay).</summary>
    public event EventHandler<SwitcherGestureEventArgs>? AppSwitcherShow;
    /// <summary>Raised on each subsequent Tab while Alt is held (move selection).</summary>
    public event EventHandler<SwitcherGestureEventArgs>? AppSwitcherCycle;
    /// <summary>Raised when Alt is released (dismiss overlay and activate selection).</summary>
    public event EventHandler? AppSwitcherDismiss;
    /// <summary>Raised on Alt+` (cycle windows of the foreground app).</summary>
    public event EventHandler<SwitcherGestureEventArgs>? SameAppSwitcherCycle;
    /// <summary>Raised when Alt is released after same-app cycling (reset state).</summary>
    public event EventHandler? SameAppSwitcherReset;

    /// <summary>True if the current Alt+Tab session had exactly one Tab (quick tap).</summary>
    public bool WasQuickTap => _inAppSwitcher == false && _tabCount == 1;

    public KeyboardSequenceDetector(LowLevelKeyboardHook hook)
    {
        _hook = hook;
        _hook.KeyDown += OnKeyDown;
        _hook.KeyUp += OnKeyUp;
    }

    private SwitcherDirection CurrentDirection => _shiftDown ? SwitcherDirection.Backward : SwitcherDirection.Forward;

    private void OnKeyDown(object? sender, LowLevelKeyEventArgs e)
    {
        if (e.VirtualKey == User32.VK_MENU || e.VirtualKey == User32.VK_LMENU || e.VirtualKey == User32.VK_RMENU)
        {
            _altDown = true;
            _altDownTicks = Environment.TickCount64;
            _tabCount = 0;
            _suppressAltUp = false;
            return;
        }

        if (e.VirtualKey == User32.VK_SHIFT || e.VirtualKey == User32.VK_LSHIFT || e.VirtualKey == User32.VK_RSHIFT)
        {
            _shiftDown = true;
            return;
        }

        if (e.VirtualKey == User32.VK_CONTROL || e.VirtualKey == User32.VK_LCONTROL || e.VirtualKey == User32.VK_RCONTROL)
        {
            _ctrlDown = true;
            return;
        }

        if (e.VirtualKey == User32.VK_TAB && _altDown && InterceptAltTab)
        {
            e.Handled = true; // suppress the system switcher
            _suppressAltUp = true;
            if (!_inAppSwitcher)
            {
                _inAppSwitcher = true;
                _tabCount = 1;
                DebugLog.Log($"AppSwitcherShow dir={CurrentDirection}");
                AppSwitcherShow?.Invoke(this, new SwitcherGestureEventArgs { Direction = CurrentDirection });
            }
            else
            {
                _tabCount++;
                DebugLog.Log($"AppSwitcherCycle dir={CurrentDirection} tab={_tabCount}");
                AppSwitcherCycle?.Invoke(this, new SwitcherGestureEventArgs { Direction = CurrentDirection });
            }
            return;
        }

        // Arrow keys: Left = backward, Right = forward (no Shift needed)
        if (_altDown && !_shiftDown && !_ctrlDown && InterceptAltTab && (e.VirtualKey == User32.VK_LEFT || e.VirtualKey == User32.VK_RIGHT))
        {
            e.Handled = true;
            _suppressAltUp = true;
            var dir = e.VirtualKey == User32.VK_LEFT ? SwitcherDirection.Backward : SwitcherDirection.Forward;
            if (!_inAppSwitcher)
            {
                _inAppSwitcher = true;
                _tabCount = 1;
                DebugLog.Log($"AppSwitcherShow (arrow) dir={dir}");
                AppSwitcherShow?.Invoke(this, new SwitcherGestureEventArgs { Direction = dir });
            }
            else
            {
                _tabCount++;
                DebugLog.Log($"AppSwitcherCycle (arrow) dir={dir} count={_tabCount}");
                AppSwitcherCycle?.Invoke(this, new SwitcherGestureEventArgs { Direction = dir });
            }
            return;
        }

        if (e.VirtualKey == SameAppVirtualKey && _altDown && SameAppEnabled)
        {
            e.Handled = true;
            _suppressAltUp = true;
            _inSameAppSwitcher = true;
            DebugLog.Log($"SameAppSwitcherCycle dir={CurrentDirection}");
            SameAppSwitcherCycle?.Invoke(this, new SwitcherGestureEventArgs { Direction = CurrentDirection });
            return;
        }
    }

    private void OnKeyUp(object? sender, LowLevelKeyEventArgs e)
    {
        if (e.VirtualKey == User32.VK_TAB && _inAppSwitcher)
        {
            e.Handled = true; // swallow stray keyup so it never reaches the foreground app
            return;
        }

        if ((e.VirtualKey == User32.VK_LEFT || e.VirtualKey == User32.VK_RIGHT) && _inAppSwitcher)
        {
            e.Handled = true;
            return;
        }

        if (e.VirtualKey == User32.VK_MENU || e.VirtualKey == User32.VK_LMENU || e.VirtualKey == User32.VK_RMENU)
        {
            // Injected Alt-up from ReleaseStuckModifiers: let it pass through to the
            // OS to clear the global Alt state, but don't update any internal state.
            // This prevents two problems:
            // 1. Race: synthesized Alt-up resets _altDown after the user's next real
            //    Alt-down, causing Alt+Tab to fall through to the Windows switcher.
            // 2. Stale dismiss: synthesized Alt-ups from a previous dismiss arriving
            //    during the next switcher session would prematurely dismiss it.
            if (e.IsInjected)
                return;

            _altDown = false;
            if (_inAppSwitcher)
            {
                _inAppSwitcher = false;
                DebugLog.Log("AppSwitcherDismiss");
                AppSwitcherDismiss?.Invoke(this, EventArgs.Empty);
            }
            if (_inSameAppSwitcher)
            {
                _inSameAppSwitcher = false;
                DebugLog.Log("SameAppSwitcherReset");
                SameAppSwitcherReset?.Invoke(this, EventArgs.Empty);
            }
            if (_suppressAltUp)
            {
                _suppressAltUp = false;
                e.Handled = true; // prevent the foreground app's menu bar from activating
            }
            return;
        }

        if (e.VirtualKey == User32.VK_SHIFT || e.VirtualKey == User32.VK_LSHIFT || e.VirtualKey == User32.VK_RSHIFT)
        {
            if (!e.IsInjected)
                _shiftDown = false;
            return;
        }

        if (e.VirtualKey == User32.VK_CONTROL || e.VirtualKey == User32.VK_LCONTROL || e.VirtualKey == User32.VK_RCONTROL)
        {
            if (!e.IsInjected)
                _ctrlDown = false;
            return;
        }
    }
}
