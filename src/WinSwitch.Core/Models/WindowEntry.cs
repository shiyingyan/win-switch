namespace WinSwitch.Core.Models;

/// <summary>One top-level window belonging to an application.</summary>
public sealed class WindowEntry
{
    public IntPtr Hwnd { get; init; }
    public string Title { get; init; } = "";
    public int ProcessId { get; init; }

    public WindowEntry(IntPtr hwnd, string title, int processId)
    {
        Hwnd = hwnd;
        Title = title;
        ProcessId = processId;
    }
}
