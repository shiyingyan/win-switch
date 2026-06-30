using WinSwitch.Core.Models;

namespace WinSwitch.Services;

/// <summary>
/// Provides localized UI strings. Supports en-US and zh-CN.
/// </summary>
public static class Strings
{
    public static AppLanguage Current { get; set; } = AppLanguage.zhCN;

    public static string Get(string en, string zh) => Current == AppLanguage.zhCN ? zh : en;

    // --- App / Tray ---
    public static string AppName => Get("WinSwitch", "WinSwitch");
    public static string TraySettings => Get("Settings...", "设置...");
    public static string TrayExit => Get("Exit", "退出");
    public static string TrayStarted => Get("Started — intercepting Alt+Tab", "已启动 — 接管 Alt+Tab");
    public static string TraySettingsComingSoon => Get("Settings GUI coming soon", "设置界面即将推出");

    // --- Settings Window ---
    public static string SettingsTitle => Get("WinSwitch Settings", "WinSwitch 设置");
    public static string SectionGeneral => Get("General", "常规");
    public static string SectionSwitcher => Get("Switcher", "切换器");
    public static string SectionAppearance => Get("Appearance", "外观");

    public static string InterceptAltTab => Get("Intercept Alt+Tab", "接管 Alt+Tab");
    public static string InterceptAltTabDesc =>
        Get("When ON, WinSwitch replaces the Windows Alt+Tab switcher with the macOS-style overlay. " +
            "When OFF, the native Windows switcher is used unchanged.",
            "开启后，WinSwitch 用 macOS 风格的切换器替换 Windows 原生 Alt+Tab。" +
            "关闭后，使用 Windows 原生切换器，不做任何更改。");

    public static string SameAppSwitcher => Get("Same-app window switcher (Alt+`)", "同应用窗口切换 (Alt+`)");
    public static string SameAppSwitcherDesc =>
        Get("When ON, Alt+` cycles through windows of the foreground application (like Cmd+` on macOS). " +
            "When OFF, Alt+` is passed through to the active app.",
            "开启后，Alt+` 在当前应用的窗口间循环切换（类似 macOS 的 Cmd+`）。" +
            "关闭后，Alt+` 传递给当前应用。");

    public static string SwitcherMode => Get("Switcher style", "切换器样式");
    public static string ModeIconRow => Get("Icon row", "图标行");
    public static string ModeIconRowDesc =>
        Get("Shows app icons in a horizontal bar (like macOS Cmd+Tab). Lightweight and fast.",
            "水平排列应用图标（类似 macOS Cmd+Tab）。轻量、快速。");
    public static string ModeThumbnails => Get("Icon row + thumbnails", "图标行 + 缩略图");
    public static string ModeThumbnailsDesc =>
        Get("Shows app icons plus a live thumbnail preview of the selected app's window. " +
            "More visual but uses slightly more CPU/memory.",
            "显示应用图标，同时展示选中应用的窗口缩略图预览。" +
            "更直观，但 CPU/内存占用略高。");

    public static string RunAtStartup => Get("Run at Windows startup", "开机自启动");
    public static string RunAtStartupDesc =>
        Get("When ON, WinSwitch starts automatically when you log in to Windows.",
            "开启后，登录 Windows 时自动启动 WinSwitch。");

    public static string Language => Get("Display language", "显示语言");
    public static string LanguageEnglish => Get("English", "English");
    public static string LanguageChinese => Get("中文 (简体)", "中文 (简体)");

    public static string Theme => Get("Theme", "主题");
    public static string ThemeSystem => Get("Follow system", "跟随系统");
    public static string ThemeLight => Get("Light", "浅色");
    public static string ThemeDark => Get("Dark", "深色");

    // --- Buttons ---
    public static string OK => Get("OK", "确定");
    public static string Cancel => Get("Cancel", "取消");
    public static string Apply => Get("Apply", "应用");
    public static string Help => Get("Help", "帮助");

    // --- Help ---
    public static string HelpTitle => Get("WinSwitch — Usage Guide", "WinSwitch — 使用指南");

    // --- Error Messages ---
    public static string StartupFailed =>
        Get("WinSwitch failed to start.\n\nError: {0}\n\nDetails saved to debug.log.",
            "WinSwitch 启动失败。\n\n错误：{0}\n\n详情已保存至 debug.log。");

    public static string UnexpectedError =>
        Get("An unexpected error occurred. WinSwitch will close.\n\nError: {0}",
            "发生意外错误，WinSwitch 将关闭。\n\n错误：{0}");
}
