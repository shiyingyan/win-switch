using WinSwitch.Core.Models;

namespace WinSwitch.Core.Windows;

/// <summary>Groups switchable windows into one <see cref="AppEntry"/> per process (macOS-style collapsing).</summary>
public static class WindowGrouper
{
    /// <param name="windows">Already-filtered switchable windows (most-recent first for stable ordering).</param>
    /// <param name="ownProcessId">The switcher process id (windows already excluded, kept for clarity).</param>
    public static IReadOnlyList<AppEntry> Group(IEnumerable<IWindowInfo> windows)
    {
        var order = new List<string>();
        var byKey = new Dictionary<string, AppEntry>();

        foreach (var w in windows)
        {
            var key = string.IsNullOrEmpty(w.ProcessName) ? w.ProcessId.ToString() : w.ProcessName;
            if (!byKey.TryGetValue(key, out var app))
            {
                app = new AppEntry(key, w.ProcessId, w.ProcessPath)
                {
                    DisplayName = PrettyName(w.ProcessName)
                };
                byKey[key] = app;
                order.Add(key);
            }
            app.Windows.Add(new WindowEntry(w.Hwnd, w.Title, w.ProcessId));
        }

        return order.Select(k => byKey[k]).ToList();
    }

    private static string PrettyName(string processName) =>
        string.IsNullOrEmpty(processName) ? "App" :
        char.ToUpper(processName[0]) + processName[1..];
}
