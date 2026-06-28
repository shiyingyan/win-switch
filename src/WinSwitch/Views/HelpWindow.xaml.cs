using System.Windows;
using WinSwitch.Core.Models;
using WinSwitch.Services;

namespace WinSwitch.Views;

public partial class HelpWindow : Window
{
    private readonly AppTheme _theme;
    private readonly ThemeService _themeService;

    public HelpWindow(AppTheme theme, ThemeService themeService)
    {
        InitializeComponent();
        _theme = theme;
        _themeService = themeService;

        PopulateContent();

        Loaded += (_, _) => _themeService.ApplyToWindow(
            new System.Windows.Interop.WindowInteropHelper(this).Handle, _theme);
    }

    private void PopulateContent()
    {
        BtnClose.Content = Strings.OK;

        if (Strings.Current == AppLanguage.zhCN)
            PopulateChinese();
        else
            PopulateEnglish();
    }

    private void PopulateEnglish()
    {
        LblTitle.Text = "WinSwitch — Usage Guide";

        LblIntro.Text =
            "WinSwitch brings the macOS-style app switching experience to Windows 10/11. " +
            "It intercepts Alt+Tab to show a clean icon-row overlay (like Cmd+Tab on Mac), " +
            "and provides Alt+` to cycle through windows of the same application.";

        LblSection1.Text = "1. App Switcher (Alt+Tab)";
        LblSection1Body.Text =
            "Purpose: Switch between different applications.\n\n" +
            "How to use:\n" +
            "  • Hold Alt and press Tab to open the switcher overlay.\n" +
            "  • The overlay shows app icons in a horizontal row, ordered by most recently used.\n" +
            "  • Press Tab repeatedly (while holding Alt) to cycle forward through apps.\n" +
            "  • Press Shift+Tab to cycle backward.\n" +
            "  • Release Alt to switch to the highlighted app.\n\n" +
            "macOS behavior: The first Tab press selects the PREVIOUS app (not the current one), " +
            "just like Cmd+Tab on macOS. The list wraps around when you reach the end.\n\n" +
            "Setting 'Intercept Alt+Tab':\n" +
            "  ON (default): WinSwitch replaces the Windows Alt+Tab switcher with its own overlay.\n" +
            "  OFF: The native Windows switcher is used. WinSwitch does not interfere.";

        LblSection2.Text = "2. Same-App Window Switcher (Alt+`)";
        LblSection2Body.Text =
            "Purpose: Cycle through windows of the foreground application (like Cmd+` on macOS).\n\n" +
            "How to use:\n" +
            "  • Hold Alt and press ` (backtick, usually above Tab) to switch to the next window.\n" +
            "  • Press ` repeatedly (while holding Alt) to keep cycling.\n" +
            "  • Release Alt to stop.\n\n" +
            "This works only when the foreground app has 2+ windows. If it has only one window, nothing happens.\n\n" +
            "Setting 'Same-app window switcher':\n" +
            "  ON (default): Alt+` cycles same-app windows.\n" +
            "  OFF: Alt+` is passed through to the active application.";

        LblSection3.Text = "3. Switcher Style";
        LblSection3Body.Text =
            "Purpose: Choose the visual style of the Alt+Tab overlay.\n\n" +
            "Icon Row (default):\n" +
            "  Shows app icons in a horizontal bar with the selected app name below.\n" +
            "  Lightweight — uses minimal CPU and memory (~20MB idle).\n" +
            "  Best for: users who want the fastest, most macOS-like experience.\n\n" +
            "Icon Row + Thumbnails:\n" +
            "  Same icon row, plus a live thumbnail preview of the selected app's window.\n" +
            "  Slightly higher CPU/memory usage due to window capture.\n" +
            "  Best for: users who want visual confirmation of which window they're switching to.";

        LblSection4.Text = "4. Run at Windows Startup";
        LblSection4Body.Text =
            "Purpose: Automatically start WinSwitch when you log in.\n\n" +
            "  ON: WinSwitch launches on every login. Alt+Tab is always intercepted.\n" +
            "  OFF (default): You must launch WinSwitch manually. When not running, Alt+Tab uses the native Windows switcher.";

        LblSection5.Text = "5. Display Language";
        LblSection5Body.Text =
            "Purpose: Choose the UI language for the settings window and tray notifications.\n\n" +
            "  English: All UI text in English.\n" +
            "  中文 (简体): All UI text in Simplified Chinese.\n\n" +
            "Changes take effect immediately after clicking OK.";

        LblSection6.Text = "6. Theme";
        LblSection6Body.Text =
            "Purpose: Choose the visual theme for the settings and help windows.\n\n" +
            "  Follow System (default): Matches your Windows light/dark mode setting automatically.\n" +
            "  Light: Forces light theme regardless of system setting.\n" +
            "  Dark: Forces dark theme regardless of system setting.\n\n" +
            "Note: The Alt+Tab overlay always uses a dark semi-transparent background for readability.";
    }

    private void PopulateChinese()
    {
        LblTitle.Text = "WinSwitch — 使用指南";

        LblIntro.Text =
            "WinSwitch 将 macOS 风格的应用切换体验带到 Windows 10/11。" +
            "它接管 Alt+Tab，显示简洁的图标行切换器（类似 Mac 的 Cmd+Tab），" +
            "并提供 Alt+` 在同一应用的窗口间循环切换。";

        LblSection1.Text = "1. 应用切换器 (Alt+Tab)";
        LblSection1Body.Text =
            "作用：在不同应用之间切换。\n\n" +
            "使用方法：\n" +
            "  • 按住 Alt 键再按 Tab，打开切换器浮层。\n" +
            "  • 浮层以水平图标行显示应用，按最近使用顺序排列。\n" +
            "  • 持续按住 Alt，重复按 Tab 向前循环切换应用。\n" +
            "  • 按 Shift+Tab 向后循环。\n" +
            "  • 松开 Alt 键，切换到高亮的应用。\n\n" +
            "macOS 行为：第一次按 Tab 选中上一个应用（而非当前应用），与 macOS 的 Cmd+Tab 完全一致。" +
            "列表到达末尾时会自动循环。\n\n" +
            "设置项「接管 Alt+Tab」：\n" +
            "  开启（默认）：WinSwitch 用自己的浮层替换 Windows 原生 Alt+Tab。\n" +
            "  关闭：使用 Windows 原生切换器，WinSwitch 不做任何干涉。";

        LblSection2.Text = "2. 同应用窗口切换 (Alt+`)";
        LblSection2Body.Text =
            "作用：在前台应用的多个窗口间循环切换（类似 macOS 的 Cmd+`）。\n\n" +
            "使用方法：\n" +
            "  • 按住 Alt 再按 `（反引号，通常在 Tab 键上方）切换到下一个窗口。\n" +
            "  • 持续按住 Alt，重复按 ` 继续循环。\n" +
            "  • 松开 Alt 停止切换。\n\n" +
            "仅当前台应用有 2 个以上窗口时生效。如果只有一个窗口，不会有任何反应。\n\n" +
            "设置项「同应用窗口切换」：\n" +
            "  开启（默认）：Alt+` 在同应用窗口间循环切换。\n" +
            "  关闭：Alt+` 传递给当前应用，不进行拦截。";

        LblSection3.Text = "3. 切换器样式";
        LblSection3Body.Text =
            "作用：选择 Alt+Tab 浮层的视觉样式。\n\n" +
            "图标行（默认）：\n" +
            "  以水平图标行显示应用，下方显示选中应用名称。\n" +
            "  轻量级 — CPU 和内存占用极低（空闲约 20MB）。\n" +
            "  适合：追求最快、最接近 macOS 体验的用户。\n\n" +
            "图标行 + 缩略图：\n" +
            "  在图标行基础上，额外显示选中应用窗口的实时缩略图预览。\n" +
            "  CPU/内存占用略高（因为需要捕获窗口内容）。\n" +
            "  适合：需要视觉确认目标窗口的用户。";

        LblSection4.Text = "4. 开机自启动";
        LblSection4Body.Text =
            "作用：登录 Windows 时自动启动 WinSwitch。\n\n" +
            "  开启：每次登录自动启动，Alt+Tab 始终被接管。\n" +
            "  关闭（默认）：需手动启动 WinSwitch。未运行时，Alt+Tab 使用 Windows 原生切换器。";

        LblSection5.Text = "5. 显示语言";
        LblSection5Body.Text =
            "作用：选择设置窗口和托盘通知的界面语言。\n\n" +
            "  English：所有界面文字为英文。\n" +
            "  中文 (简体)：所有界面文字为简体中文。\n\n" +
            "点击确定后立即生效。";

        LblSection6.Text = "6. 主题";
        LblSection6Body.Text =
            "作用：选择设置窗口和帮助窗口的视觉主题。\n\n" +
            "  跟随系统（默认）：自动匹配 Windows 的浅色/深色模式设置。\n" +
            "  浅色：强制使用浅色主题。\n" +
            "  深色：强制使用深色主题。\n\n" +
            "注意：Alt+Tab 浮层始终使用深色半透明背景，以确保可读性。";
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
}
