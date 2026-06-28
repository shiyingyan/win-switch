namespace WinSwitch.Core.Models;

/// <summary>An application group: one icon entry in the macOS-style switcher, owning N windows.</summary>
public sealed class AppEntry
{
    /// <summary>Stable grouping key (process name).</summary>
    public string Key { get; init; } = "";

    /// <summary>Human-readable name shown under the icon.</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>Full path to the process image (for icon extraction). May be null (e.g. UWP).</summary>
    public string? ProcessPath { get; init; }

    public int ProcessId { get; init; }

    public List<WindowEntry> Windows { get; } = new();

    public AppEntry(string key, int processId, string? processPath)
    {
        Key = key;
        ProcessId = processId;
        ProcessPath = processPath;
    }
}
