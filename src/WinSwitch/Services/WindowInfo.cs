using WinSwitch.Core.Windows;

namespace WinSwitch.Services;

internal sealed class WindowInfo : IWindowInfo
{
    public IntPtr Hwnd { get; init; }
    public string Title { get; init; } = "";
    public string ClassName { get; init; } = "";
    public int ProcessId { get; init; }
    public string ProcessName { get; init; } = "";
    public string? ProcessPath { get; init; }
    public bool IsVisible { get; init; }
    public bool IsToolWindow { get; init; }
    public bool IsAppWindow { get; init; }
    public bool IsNoActivate { get; init; }
    public bool IsCloaked { get; init; }
    public bool IsOnCurrentDesktop { get; init; }
    public bool HasOwner { get; init; }
}
