using Microsoft.Win32;
using WinSwitch.Core.Models;
using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>
/// Manages app theme (Light/Dark/System). Detects the Windows theme from the registry
/// and applies DWMWA_USE_IMMERSIVE_DARK_MODE to window title bars.
/// </summary>
public sealed class ThemeService
{
    public bool IsSystemDark => ReadSystemDark();

    /// <summary>Resolves the effective theme (System → actual Light/Dark).</summary>
    public AppTheme Resolve(AppTheme setting)
    {
        return setting switch
        {
            AppTheme.System => IsSystemDark ? AppTheme.Dark : AppTheme.Light,
            _ => setting
        };
    }

    public bool IsDark(AppTheme setting) => Resolve(setting) == AppTheme.Dark;

    /// <summary>Applies the immersive dark mode attribute to a window's title bar.</summary>
    public void ApplyToWindow(IntPtr hwnd, AppTheme setting)
    {
        if (hwnd == IntPtr.Zero) return;
        int dark = IsDark(setting) ? 1 : 0;
        DwmApi.DwmSetWindowAttribute(hwnd, DwmApi.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
    }

    private static bool ReadSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int val)
                return val == 0;
        }
        catch { }
        return false;
    }
}
