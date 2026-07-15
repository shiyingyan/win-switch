using System.Runtime.InteropServices;
using System.Windows;
using Application = System.Windows.Application;
using WinSwitch.Core.Models;
using WinSwitch.Core.Mru;
using WinSwitch.Services;

namespace WinSwitch;

public partial class App : Application
{
    private SingleInstanceGuard? _singleInstance;
    private TrayService? _tray;
    private LowLevelKeyboardHook? _hook;
    private KeyboardSequenceDetector? _detector;
    private MruStore? _mru;
    private ForegroundTracker? _foreground;
    private SwitcherController? _switcher;
    private IconExtractor? _icons;
    private Views.SwitcherOverlayView? _overlay;
    private SettingsService? _settingsSvc;
    private ThemeService? _themeSvc;
    private AppSettings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        // Register global exception handlers before anything else.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        try
        {
            base.OnStartup(e);
            StartupCore();
        }
        catch (Exception ex)
        {
            HandleStartupFailure(ex);
        }
    }

    private void StartupCore()
    {
        DebugLog.Log($"Starting WinSwitch — process arch: {RuntimeInformation.ProcessArchitecture}, OS arch: {RuntimeInformation.OSArchitecture}");

        _singleInstance = new SingleInstanceGuard();
        if (!_singleInstance.TryAcquire())
        {
            Shutdown(0);
            return;
        }

        // Load settings.
        _settingsSvc = new SettingsService();
        _themeSvc = new ThemeService();
        _settings = _settingsSvc.Load();
        Strings.Current = _settings.Language;

        _tray = new TrayService();
        _tray.ExitRequested += (_, _) => Shutdown(0);
        _tray.SettingsRequested += (_, _) => OpenSettings();

        // MRU + foreground tracking + switcher controller.
        _mru = new MruStore();
        _foreground = new ForegroundTracker(_mru);
        _foreground.Start();
        _foreground.SeedCurrent();

        var enumeration = new WindowEnumerationService(new VirtualDesktopService());
        var activator = new ForegroundActivator();
        _switcher = new SwitcherController(enumeration, activator, _mru);

        _icons = new IconExtractor();
        _overlay = new Views.SwitcherOverlayView(_icons);
        _overlay.Mode = _settings.SwitcherMode;
        _switcher.Opened += (_, ea) => _overlay.ShowOverlay(ea.Apps, ea.SelectedIndex);
        _switcher.SelectionChanged += (_, ea) => _overlay.UpdateSelection(ea.SelectedIndex);
        _switcher.Closed += (_, _) => _overlay.Dismiss();
        _overlay.IconClicked += (_, idx) => Dispatcher.BeginInvoke(new Action(() => _switcher!.SelectAndDismiss(idx)));

        _hook = new LowLevelKeyboardHook();
        _detector = new KeyboardSequenceDetector(_hook);
        _detector.InterceptAltTab = _settings.InterceptAltTab;
        _detector.SameAppEnabled = _settings.SameAppSwitcherEnabled;
        _detector.AppSwitcherShow += (_, ea) => Dispatcher.BeginInvoke(new Action(() => _switcher!.Show(ea.Direction)));
        _detector.AppSwitcherCycle += (_, ea) => Dispatcher.BeginInvoke(new Action(() => _switcher!.Cycle(ea.Direction)));
        _detector.AppSwitcherDismiss += (_, _) => Dispatcher.BeginInvoke(new Action(() => _switcher!.Dismiss()));

        var sameAppSwitcher = new SameAppSwitcherController(enumeration, activator);
        _detector.SameAppSwitcherCycle += (_, ea) => Dispatcher.BeginInvoke(new Action(() => sameAppSwitcher.Cycle(ea.Direction)));
        _detector.SameAppSwitcherReset += (_, _) => Dispatcher.BeginInvoke(new Action(() => sameAppSwitcher.Reset()));

        _hook.Start();
        DebugLog.Log("App.OnStartup complete — hook started");
        _tray.ShowNotification(Strings.AppName, Strings.TrayStarted);
    }

    private void HandleStartupFailure(Exception ex)
    {
        DebugLog.LogException("Startup", ex);

        string message = string.Format(Strings.StartupFailed, ex.Message);
        System.Windows.MessageBox.Show(message, "WinSwitch — Error", MessageBoxButton.OK, MessageBoxImage.Error);

        Shutdown(1);
    }

    private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        DebugLog.LogException("Dispatcher", e.Exception);

        string message = string.Format(Strings.UnexpectedError, e.Exception.Message);
        System.Windows.MessageBox.Show(message, "WinSwitch — Error", MessageBoxButton.OK, MessageBoxImage.Error);

        e.Handled = true;
        Shutdown(1);
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
            DebugLog.LogException("AppDomain", ex);
        else
            DebugLog.Log($"AppDomain unhandled exception (non-Exception): {e.ExceptionObject}");
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        DebugLog.LogException("UnobservedTask", e.Exception);
        e.SetObserved();
    }

    private void OpenSettings()
    {
        var win = new Views.SettingsWindow(_settingsSvc!, _themeSvc!, _settings);
        if (win.ShowDialog() == true)
        {
            // Apply changed settings at runtime.
            _settings = win.Settings;
            Strings.Current = _settings.Language;
            if (_detector != null)
            {
                _detector.InterceptAltTab = _settings.InterceptAltTab;
                _detector.SameAppEnabled = _settings.SameAppSwitcherEnabled;
            }
            if (_overlay != null)
                _overlay.Mode = _settings.SwitcherMode;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _foreground?.Dispose();
        _hook?.Dispose();
        _tray?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
