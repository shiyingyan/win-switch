using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using WinSwitch.Core.Models;
using WinSwitch.Core.Windows;
using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>Enumerates top-level switchable windows and groups them into apps (macOS-style).</summary>
public sealed class WindowEnumerationService
{
    private static readonly ConcurrentDictionary<int, (string name, string? path, long ticks)> _processCache = new();
    private const int ProcessCacheTtlMs = 5000;

    private readonly int _ownPid = Environment.ProcessId;
    private readonly VirtualDesktopService _desktop;

    public WindowEnumerationService(VirtualDesktopService desktop)
    {
        _desktop = desktop;
    }

    public IReadOnlyList<AppEntry> EnumerateApps()
    {
        var infos = new List<IWindowInfo>();
        User32.EnumWindows((hwnd, _) =>
        {
            var info = BuildInfo(hwnd);
            if (info != null) infos.Add(info);
            return true;
        }, IntPtr.Zero);

        var filtered = infos.Where(w => WindowFilter.IsSwitchable(w, _ownPid));
        return WindowGrouper.Group(filtered);
    }

    /// <summary>Returns switchable top-level window handles for a specific process, in Z-order (top first).</summary>
    public IReadOnlyList<IntPtr> EnumerateWindowsForProcess(int pid)
    {
        var result = new List<IntPtr>();
        User32.EnumWindows((hwnd, _) =>
        {
            var info = BuildInfo(hwnd);
            if (info != null && info.ProcessId == pid && WindowFilter.IsSwitchable(info, _ownPid))
                result.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        return result;
    }

    /// <summary>Returns switchable top-level window handles for all processes with the
    /// given name, in Z-order (top first). Needed for apps like PowerShell where each
    /// window runs in a separate process.</summary>
    public IReadOnlyList<IntPtr> EnumerateWindowsForProcessName(string processName)
    {
        var result = new List<IntPtr>();
        User32.EnumWindows((hwnd, _) =>
        {
            var info = BuildInfo(hwnd);
            if (info != null && info.ProcessName == processName && WindowFilter.IsSwitchable(info, _ownPid))
                result.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        return result;
    }

    /// <summary>Returns the process name of the current foreground window, or null if unavailable.</summary>
    public static string? GetForegroundProcessName()
    {
        var fg = User32.GetForegroundWindow();
        if (fg == IntPtr.Zero) return null;
        User32.GetWindowThreadProcessId(fg, out uint pid);
        if (pid == 0) return null;
        var (name, _) = GetProcessInfo((int)pid);
        return string.IsNullOrEmpty(name) ? null : name;
    }

    private WindowInfo? BuildInfo(IntPtr hwnd)
    {
        if (!User32.IsWindowVisible(hwnd)) return null;

        long exStyle = User32.GetWindowLongPtrW(hwnd, User32.GWL_EXSTYLE).ToInt64();
        bool isTool = (exStyle & User32.WS_EX_TOOLWINDOW) != 0;
        bool isApp = (exStyle & User32.WS_EX_APPWINDOW) != 0;
        bool isNoActivate = (exStyle & User32.WS_EX_NOACTIVATE) != 0;

        string title = GetWindowText(hwnd);
        // Cheap reject before the expensive process/cloaked/desktop lookups.
        if (string.IsNullOrWhiteSpace(title) && !isApp) return null;

        User32.GetWindowThreadProcessId(hwnd, out uint pid);
        var (name, path) = GetProcessInfo((int)pid);

        return new WindowInfo
        {
            Hwnd = hwnd,
            Title = title,
            ClassName = GetClassName(hwnd),
            ProcessId = (int)pid,
            ProcessName = name,
            ProcessPath = path,
            IsVisible = true,
            IsToolWindow = isTool,
            IsAppWindow = isApp,
            IsNoActivate = isNoActivate,
            IsCloaked = IsCloaked(hwnd),
            IsOnCurrentDesktop = _desktop.IsOnCurrentDesktop(hwnd),
            HasOwner = User32.GetWindow(hwnd, User32.GW_OWNER) != IntPtr.Zero
        };
    }

    private static string GetWindowText(IntPtr hwnd)
    {
        int len = User32.GetWindowTextLength(hwnd);
        if (len <= 0) return "";
        var sb = new StringBuilder(len + 1);
        User32.GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string GetClassName(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        User32.GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static bool IsCloaked(IntPtr hwnd)
    {
        int hr = DwmApi.DwmGetWindowAttribute(hwnd, DwmApi.DWMWA_CLOAKED, out int cloaked, sizeof(int));
        return hr == 0 && cloaked != 0;
    }

    public static (string name, string? path) GetProcessInfo(int pid)
    {
        if (pid <= 0) return ("", null);

        long now = Environment.TickCount64;
        if (_processCache.TryGetValue(pid, out var cached) && (now - cached.ticks) < ProcessCacheTtlMs)
            return (cached.name, cached.path);

        string? path = null;
        string name = "";
        try
        {
            using var p = Process.GetProcessById(pid);
            name = p.ProcessName;
            try { path = p.MainModule?.FileName; }
            catch { path = QueryFullProcessImageName((uint)pid); }
        }
        catch
        {
            path = QueryFullProcessImageName((uint)pid);
        }

        _processCache[pid] = (name, path, now);
        return (name, path);
    }

    private static string? QueryFullProcessImageName(uint pid)
    {
        try
        {
            var h = Kernel32.OpenProcess(Kernel32.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                uint size = (uint)sb.Capacity;
                return Kernel32.QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
            }
            finally { Kernel32.CloseHandle(h); }
        }
        catch { return null; }
    }
}
