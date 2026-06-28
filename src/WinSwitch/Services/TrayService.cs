using System.Drawing;
using System.Windows.Forms;

namespace WinSwitch.Services;

/// <summary>System-tray icon with a context menu. Uses WinForms NotifyIcon for
/// direct Icon support (no ImageSource-to-stream conversion needed).</summary>
public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _icon;

    public event EventHandler? ExitRequested;
    public event EventHandler? SettingsRequested;

    public TrayService()
    {
        _icon = new NotifyIcon
        {
            Text = "WinSwitch",
            Icon = LoadIcon(),
            Visible = true,
        };

        var menu = new ContextMenuStrip();
        var miSettings = new ToolStripMenuItem("设置 / Settings");
        miSettings.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        var miExit = new ToolStripMenuItem("退出 / Exit");
        miExit.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(miSettings);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(miExit);
        _icon.ContextMenuStrip = menu;
    }

    private static Icon LoadIcon()
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
            {
                var icon = Icon.ExtractAssociatedIcon(exePath);
                if (icon != null) return icon;
            }
        }
        catch { }
        return SystemIcons.Application;
    }

    public void ShowNotification(string title, string message)
    {
        try { _icon.ShowBalloonTip(3000, title, message, ToolTipIcon.Info); }
        catch { /* notification API not critical */ }
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
