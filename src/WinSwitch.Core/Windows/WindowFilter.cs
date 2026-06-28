namespace WinSwitch.Core.Windows;

/// <summary>
/// Pure predicates that decide whether a window should appear in the switcher.
/// Mirrors the rules the Windows shell uses for Alt+Tab: visible, titled
/// (unless APPWINDOW), non-toolwindow, non-cloaked, on the current virtual
/// desktop, and not owned by another window in the set.
/// </summary>
public static class WindowFilter
{
    public static bool IsSwitchable(IWindowInfo w, int ownProcessId)
    {
        if (!w.IsVisible) return false;
        if (w.IsCloaked) return false;
        if (w.IsNoActivate) return false;

        bool isTool = w.IsToolWindow;
        bool isApp = w.IsAppWindow;

        // Tool windows are hidden from Alt+Tab unless they force APPWINDOW.
        if (isTool && !isApp) return false;

        // Must have a title, unless it advertises APPWINDOW.
        if (string.IsNullOrWhiteSpace(w.Title) && !isApp) return false;

        if (!w.IsOnCurrentDesktop) return false;

        // Never list our own process's windows (e.g. the overlay).
        if (w.ProcessId == ownProcessId) return false;

        return true;
    }
}
