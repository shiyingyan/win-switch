namespace WinSwitch.Core.Models;

public sealed class AppSettings
{
    public int Version { get; set; } = 1;

    /// <summary>Whether WinSwitch intercepts Alt+Tab and shows the macOS-style switcher.</summary>
    public bool InterceptAltTab { get; set; } = true;

    /// <summary>Custom hotkey for the app switcher. When set to Alt+Tab it intercepts the system switcher;
    /// when set to another combo it acts as an independent global hotkey (system Alt+Tab untouched).</summary>
    public HotkeyDefinition AppSwitcherHotkey { get; set; } = new(ModifierKeys.Alt, 0x09); // Alt+Tab

    /// <summary>Whether the same-app window switcher is enabled.</summary>
    public bool SameAppSwitcherEnabled { get; set; } = true;

    /// <summary>Hotkey to cycle windows of the foreground application (macOS Cmd+~ equivalent).</summary>
    public HotkeyDefinition SameAppSwitcherHotkey { get; set; } = new(ModifierKeys.Alt, 0xC0); // Alt+`

    public SwitcherMode SwitcherMode { get; set; } = SwitcherMode.IconRow;

    public bool AutoStart { get; set; } = false;

    public AppLanguage Language { get; set; } = AppLanguage.zhCN;

    public AppTheme Theme { get; set; } = AppTheme.System;
}
