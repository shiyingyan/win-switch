using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WinSwitch.Core.Models;
using WinSwitch.Interop;
using WinSwitch.Services;
using WinSwitch.ViewModels;

namespace WinSwitch.Views;

public partial class SwitcherOverlayView : Window
{
    private readonly SwitcherViewModel _vm;
    private IReadOnlyList<AppEntry> _apps = Array.Empty<AppEntry>();
    private SwitcherMode _mode = SwitcherMode.IconRow;
    private bool _dismissing;

    /// <summary>Raised when the user clicks an app icon. The argument is the app index.</summary>
    public event EventHandler<int>? IconClicked;

    public SwitcherMode Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            ThumbnailArea.Visibility = value == SwitcherMode.IconRowWithThumbnails
                ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public SwitcherOverlayView(IconExtractor icons)
    {
        InitializeComponent();
        _vm = new SwitcherViewModel(icons);
        DataContext = _vm;
    }

    public void ShowOverlay(IReadOnlyList<AppEntry> apps, int selectedIndex)
    {
        _dismissing = false;
        DebugLog.Log($"ShowOverlay: apps={apps.Count} idx={selectedIndex} mode={_mode}");
        _apps = apps;
        _vm.Open(apps, selectedIndex);
        if (!IsVisible) Show();
        DebugLog.Log($"ShowOverlay: IsVisible={IsVisible} IsActive={IsActive}");

        if (_mode == SwitcherMode.IconRowWithThumbnails)
            UpdateThumbnail(selectedIndex);

        PositionOnForegroundMonitor();

        var ease = new QuarticEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease };
        var slide = new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease };
        Root.BeginAnimation(OpacityProperty, fade);
        RootTranslate.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    public void UpdateSelection(int index)
    {
        _vm.Select(index);
        if (_mode == SwitcherMode.IconRowWithThumbnails)
            UpdateThumbnail(index);
    }

    private void UpdateThumbnail(int index)
    {
        if (index < 0 || index >= _apps.Count) { ThumbnailImage.Source = null; return; }
        var app = _apps[index];
        if (app.Windows.Count == 0) { ThumbnailImage.Source = null; return; }
        var hwnd = app.Windows[0].Hwnd;
        DebugLog.Log($"UpdateThumbnail: idx={index} hwnd={hwnd}");
        ThumbnailImage.Source = WindowThumbnailCapture.Capture(hwnd);
    }

    /// <summary>Centers the overlay on the monitor that contains the foreground window.</summary>
    private void PositionOnForegroundMonitor()
    {
        var fg = User32.GetForegroundWindow();
        var hMon = User32.MonitorFromWindow(fg, User32.MONITOR_DEFAULTTONEAREST);
        var mi = new User32.MONITORINFO();
        mi.cbSize = System.Runtime.InteropServices.Marshal.SizeOf<User32.MONITORINFO>();
        if (!User32.GetMonitorInfoW(hMon, ref mi)) return;

        var dpi = VisualTreeHelper.GetDpi(this);
        double sx = dpi.DpiScaleX;
        double sy = dpi.DpiScaleY;

        double workW = (mi.rcWork.Right - mi.rcWork.Left) / sx;
        double workH = (mi.rcWork.Bottom - mi.rcWork.Top) / sy;
        double workLeft = mi.rcWork.Left / sx;
        double workTop = mi.rcWork.Top / sy;

        Left = workLeft + (workW - ActualWidth) / 2;
        Top = workTop + (workH - ActualHeight) / 2;
    }

    public void Dismiss()
    {
        _dismissing = true;
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(90));
        fade.Completed += (_, _) => { if (_dismissing) { Hide(); ThumbnailImage.Source = null; } };
        Root.BeginAnimation(OpacityProperty, fade);
    }

    private void ItemBorder_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is AppItem item)
        {
            int index = _vm.Apps.IndexOf(item);
            if (index >= 0)
            {
                DebugLog.Log($"Overlay: icon clicked idx={index}");
                IconClicked?.Invoke(this, index);
            }
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        MakeToolWindow();
    }

    // Keep the overlay out of Alt+Tab and stop it stealing focus from the current app.
    private void MakeToolWindow()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        long ex = User32.GetWindowLongPtrW(hwnd, User32.GWL_EXSTYLE).ToInt64();
        ex |= User32.WS_EX_TOOLWINDOW | User32.WS_EX_NOACTIVATE;
        User32.SetWindowLongPtrW(hwnd, User32.GWL_EXSTYLE, new IntPtr(ex));
    }
}
