using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using WinSwitch.Interop;

namespace WinSwitch.Services;

public sealed class LowLevelKeyEventArgs : EventArgs
{
    public uint VirtualKey { get; }
    public bool IsExtended { get; }
    public bool IsInjected { get; }
    public bool Handled { get; set; }

    public LowLevelKeyEventArgs(uint virtualKey, bool isExtended, bool isInjected)
    {
        VirtualKey = virtualKey;
        IsExtended = isExtended;
        IsInjected = isInjected;
    }
}

/// <summary>
/// Owns a global WH_KEYBOARD_LL hook on a dedicated STA thread with its own message pump.
/// The callback does only O(1) work (raise events); handlers must stay fast to avoid
/// exceeding LowLevelHooksTimeout (which would silently unhook us).
/// </summary>
public sealed class LowLevelKeyboardHook : IDisposable
{
    public event EventHandler<LowLevelKeyEventArgs>? KeyDown;
    public event EventHandler<LowLevelKeyEventArgs>? KeyUp;

    private User32.LowLevelKeyboardProc? _proc;
    private IntPtr _hookId = IntPtr.Zero;
    private Thread? _thread;
    private uint _threadId;
    private volatile bool _running;
    private System.Threading.Timer? _watchdog;
    private const int WatchdogIntervalMs = 2000;

    public bool IsRunning => _running && _hookId != IntPtr.Zero;

    public void Start()
    {
        if (_running) return;
        _running = true;
        _proc = HookProc; // keep delegate alive
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "WinSwitch.Hook"
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    private void Run()
    {
        try
        {
            _threadId = User32.GetCurrentThreadId();
            DebugLog.Log($"Hook thread started, tid={_threadId}");
            var hMod = Kernel32.GetModuleHandle(null);
            _hookId = User32.SetWindowsHookEx(User32.WH_KEYBOARD_LL, _proc!, hMod, 0);

            if (_hookId == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                DebugLog.Log($"SetWindowsHookEx FAILED, err={err}");
                _running = false;
                return;
            }
            DebugLog.Log($"Hook installed, hookId={_hookId}");

            _watchdog = new System.Threading.Timer(_ =>
                User32.PostThreadMessage(_threadId, User32.WM_USER, IntPtr.Zero, IntPtr.Zero),
                null, WatchdogIntervalMs, WatchdogIntervalMs);

            // Message pump — low-level hook callbacks are delivered here.
            while (_running)
            {
                var ret = User32.GetMessage(out var msg, IntPtr.Zero, 0, 0);
                if (ret <= 0) { DebugLog.Log($"GetMessage returned {ret}, exiting pump"); break; }
                if (msg.message == User32.WM_USER)
                {
                    ReinstallHook();
                    continue;
                }
                User32.TranslateMessage(ref msg);
                User32.DispatchMessage(ref msg);
            }
        }
        catch (Exception ex)
        {
            DebugLog.LogException("HookThread", ex);
        }
        finally
        {
            _watchdog?.Dispose();
            _watchdog = null;
            if (_hookId != IntPtr.Zero)
            {
                User32.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
                DebugLog.Log("Hook uninstalled");
            }
            _running = false;
            DebugLog.Log("Hook thread exited");
        }
    }

    private void ReinstallHook()
    {
        if (_hookId != IntPtr.Zero)
            User32.UnhookWindowsHookEx(_hookId);
        var hMod = Kernel32.GetModuleHandle(null);
        _hookId = User32.SetWindowsHookEx(User32.WH_KEYBOARD_LL, _proc!, hMod, 0);
        DebugLog.Log($"Hook reinstalled, hookId={_hookId}");
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode == User32.HC_ACTION && _running)
        {
            var kbd = Marshal.PtrToStructure<User32.KBDLLHOOKSTRUCT>(lParam);
            var vk = kbd.vkCode;
            bool isExtended = (kbd.flags & User32.LLKHF_EXTENDED) != 0;
            bool up = (kbd.flags & User32.LLKHF_UP) != 0;
            bool isInjected = (kbd.flags & User32.LLKHF_INJECTED) != 0;
            bool suppress = false;

            int msg = (int)wParam;
            if (!up && (msg == User32.WM_KEYDOWN || msg == User32.WM_SYSKEYDOWN))
            {
                if (vk == User32.VK_MENU || vk == User32.VK_TAB || vk == User32.VK_LMENU || vk == User32.VK_RMENU)
                    DebugLog.Log($"KeyDown vk=0x{vk:X2} msg=0x{msg:X4} ext={isExtended} inj={isInjected}");
                var args = new LowLevelKeyEventArgs(vk, isExtended, isInjected);
                KeyDown?.Invoke(this, args);
                suppress = args.Handled;
            }
            else if (up && (msg == User32.WM_KEYUP || msg == User32.WM_SYSKEYUP))
            {
                if (vk == User32.VK_MENU || vk == User32.VK_TAB || vk == User32.VK_LMENU || vk == User32.VK_RMENU)
                    DebugLog.Log($"KeyUp vk=0x{vk:X2} msg=0x{msg:X4} ext={isExtended} inj={isInjected}");
                var args = new LowLevelKeyEventArgs(vk, isExtended, isInjected);
                KeyUp?.Invoke(this, args);
                suppress = args.Handled;
            }

            if (suppress) return (IntPtr)1;
        }
        return User32.CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        if (_threadId != 0)
            User32.PostThreadMessage(_threadId, User32.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
    }

    public void Dispose()
    {
        Stop();
        _thread?.Join(2000);
        _proc = null;
    }
}
