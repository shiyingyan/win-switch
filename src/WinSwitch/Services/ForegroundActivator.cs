using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>
/// Brings a target window to the foreground. Uses SetForegroundWindow directly
/// (usually permitted because the user just generated keyboard input), with an
/// AttachThreadInput fallback for the foreground-lock edge cases.
/// </summary>
public sealed class ForegroundActivator
{
    public void Activate(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !User32.IsWindow(hwnd)) return;

        if (User32.IsIconic(hwnd))
            User32.ShowWindow(hwnd, User32.SW_RESTORE);

        // Direct attempt — usually works because the user just generated keyboard input.
        if (User32.SetForegroundWindow(hwnd) && User32.GetForegroundWindow() == hwnd)
            return;

        // Fallback: attach our thread to the current foreground window's thread to
        // inherit its foreground right, then call SetForegroundWindow on the target.
        try
        {
            uint ourThread = User32.GetCurrentThreadId();
            IntPtr fg = User32.GetForegroundWindow();
            uint fgThread = (fg != IntPtr.Zero) ? User32.GetWindowThreadProcessId(fg, out _) : 0;
            uint targetThread = User32.GetWindowThreadProcessId(hwnd, out _);

            bool attachedToFg = false;
            bool attachedToTarget = false;

            if (fgThread != 0 && fgThread != ourThread)
                attachedToFg = User32.AttachThreadInput(ourThread, fgThread, true);

            if (targetThread != 0 && targetThread != ourThread && targetThread != fgThread)
                attachedToTarget = User32.AttachThreadInput(ourThread, targetThread, true);

            try
            {
                User32.BringWindowToTop(hwnd);
                User32.SetForegroundWindow(hwnd);
            }
            finally
            {
                if (attachedToTarget) User32.AttachThreadInput(ourThread, targetThread, false);
                if (attachedToFg) User32.AttachThreadInput(ourThread, fgThread, false);
            }
        }
        catch (Exception ex)
        {
            DebugLog.LogException("ForegroundActivator.Activate", ex);
        }
    }

    /// <summary>
    /// Synthesizes key-up events for modifier keys to clear any stuck global
    /// key state. The low-level hook suppresses the real Alt-up during switcher
    /// dismissal, so the OS never updates the global state — this fixes that.
    /// The hook detects these injected events via LLKHF_INJECTED and skips its
    /// internal state update, preventing the race that caused the intermittent
    /// Alt+Tab fallback to the Windows switcher.
    /// </summary>
    public static void ReleaseStuckModifiers()
    {
        User32.keybd_event((byte)User32.VK_MENU, 0, User32.KEYEVENTF_KEYUP, IntPtr.Zero);
        User32.keybd_event((byte)User32.VK_LMENU, 0, User32.KEYEVENTF_KEYUP, IntPtr.Zero);
        User32.keybd_event((byte)User32.VK_RMENU, 0, User32.KEYEVENTF_KEYUP, IntPtr.Zero);
        User32.keybd_event((byte)User32.VK_SHIFT, 0, User32.KEYEVENTF_KEYUP, IntPtr.Zero);
        User32.keybd_event((byte)User32.VK_LSHIFT, 0, User32.KEYEVENTF_KEYUP, IntPtr.Zero);
        User32.keybd_event((byte)User32.VK_RSHIFT, 0, User32.KEYEVENTF_KEYUP, IntPtr.Zero);
    }
}
