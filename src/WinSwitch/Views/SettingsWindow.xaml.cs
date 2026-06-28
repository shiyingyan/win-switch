using System.Windows;
using WinSwitch.Core.Models;
using WinSwitch.Services;

namespace WinSwitch.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsService _service;
    private readonly ThemeService _theme;
    private AppSettings _settings;

    public AppSettings Settings => _settings;

    public SettingsWindow(SettingsService service, ThemeService theme, AppSettings settings)
    {
        InitializeComponent();
        _service = service;
        _theme = theme;
        _settings = settings;

        ApplyStrings();
        LoadControls();

        Loaded += (_, _) => _theme.ApplyToWindow(
            new System.Windows.Interop.WindowInteropHelper(this).Handle, _settings.Theme);
    }

    private void ApplyStrings()
    {
        Title = Strings.SettingsTitle;
        LblSwitcher.Text = Strings.SectionSwitcher;
        LblGeneral.Text = Strings.SectionGeneral;
        LblAppearance.Text = Strings.SectionAppearance;

        ChkInterceptAltTab.Content = Strings.InterceptAltTab;
        LblInterceptDesc.Text = Strings.InterceptAltTabDesc;
        ChkSameApp.Content = Strings.SameAppSwitcher;
        LblSameAppDesc.Text = Strings.SameAppSwitcherDesc;
        LblSwitcherMode.Text = Strings.SwitcherMode + ":";
        RbIconRow.Content = Strings.ModeIconRow;
        LblIconRowDesc.Text = Strings.ModeIconRowDesc;
        RbThumbnails.Content = Strings.ModeThumbnails;
        LblThumbnailsDesc.Text = Strings.ModeThumbnailsDesc;
        ChkAutoStart.Content = Strings.RunAtStartup;
        LblAutoStartDesc.Text = Strings.RunAtStartupDesc;
        LblLanguage.Text = Strings.Language + ":";
        LblTheme.Text = Strings.Theme + ":";

        BtnHelp.Content = Strings.Help;
        BtnCancel.Content = Strings.Cancel;
        BtnOK.Content = Strings.OK;
    }

    private void LoadControls()
    {
        ChkInterceptAltTab.IsChecked = _settings.InterceptAltTab;
        ChkSameApp.IsChecked = _settings.SameAppSwitcherEnabled;
        RbIconRow.IsChecked = _settings.SwitcherMode == SwitcherMode.IconRow;
        RbThumbnails.IsChecked = _settings.SwitcherMode == SwitcherMode.IconRowWithThumbnails;
        ChkAutoStart.IsChecked = _settings.AutoStart;

        CbLanguage.Items.Clear();
        CbLanguage.Items.Add(Strings.LanguageEnglish);
        CbLanguage.Items.Add(Strings.LanguageChinese);
        CbLanguage.SelectedIndex = _settings.Language == AppLanguage.zhCN ? 1 : 0;

        CbTheme.Items.Clear();
        CbTheme.Items.Add(Strings.ThemeSystem);
        CbTheme.Items.Add(Strings.ThemeLight);
        CbTheme.Items.Add(Strings.ThemeDark);
        CbTheme.SelectedIndex = (int)_settings.Theme;
    }

    private void ChkIntercept_Checked(object sender, RoutedEventArgs e) { }

    private void RbMode_Changed(object sender, RoutedEventArgs e) { }

    private void BtnOK_Click(object sender, RoutedEventArgs e)
    {
        _settings.InterceptAltTab = ChkInterceptAltTab.IsChecked == true;
        _settings.SameAppSwitcherEnabled = ChkSameApp.IsChecked == true;
        _settings.SwitcherMode = RbThumbnails.IsChecked == true
            ? SwitcherMode.IconRowWithThumbnails : SwitcherMode.IconRow;
        _settings.AutoStart = ChkAutoStart.IsChecked == true;
        _settings.Language = CbLanguage.SelectedIndex == 1 ? AppLanguage.zhCN : AppLanguage.enUS;
        _settings.Theme = (AppTheme)CbTheme.SelectedIndex;

        _service.Save(_settings);
        ApplyAutoStart(_settings.AutoStart);

        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => Close();

    private void BtnHelp_Click(object sender, RoutedEventArgs e)
    {
        var help = new HelpWindow(_settings.Theme, _theme);
        help.ShowDialog();
    }

    private static void ApplyAutoStart(bool enable)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null) return;
            if (enable)
            {
                var exePath = Environment.ProcessPath ?? "";
                string cmd;
                if (exePath.EndsWith("dotnet.exe", StringComparison.OrdinalIgnoreCase))
                {
#pragma warning disable IL3000
                    var dllPath = typeof(App).Assembly.Location;
#pragma warning restore IL3000
                    cmd = $"\"{exePath}\" \"{dllPath}\"";
                }
                else
                {
                    cmd = $"\"{exePath}\"";
                }
                key.SetValue("WinSwitch", cmd);
            }
            else
            {
                key.DeleteValue("WinSwitch", false);
            }
        }
        catch { }
    }
}
