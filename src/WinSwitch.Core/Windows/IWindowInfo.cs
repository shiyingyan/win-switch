namespace WinSwitch.Core.Windows;

/// <summary>
/// Platform-neutral description of a top-level window used by <see cref="WindowFilter"/>.
/// Populated by the app layer (which performs the Win32/DWM/COM calls); Core stays free of P/Invoke.
/// </summary>
public interface IWindowInfo
{
    IntPtr Hwnd { get; }
    string Title { get; }
    string ClassName { get; }
    int ProcessId { get; }
    string ProcessName { get; }
    string? ProcessPath { get; }

    bool IsVisible { get; }
    bool IsToolWindow { get; }     // WS_EX_TOOLWINDOW
    bool IsAppWindow { get; }      // WS_EX_APPWINDOW
    bool IsNoActivate { get; }     // WS_EX_NOACTIVATE
    bool IsCloaked { get; }        // DWMWA_CLOAKED (minimized-to-VirtualDesktop / hidden UWP)
    bool IsOnCurrentDesktop { get; }
    bool HasOwner { get; }         // GetWindow(GW_OWNER) != 0
}
