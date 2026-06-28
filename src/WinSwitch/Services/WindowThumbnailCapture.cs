using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>
/// Captures a static thumbnail of a window using PrintWindow (PW_RENDERFULLCONTENT).
/// Works with WPF AllowsTransparency=True (no HwndHost needed).
/// </summary>
public static class WindowThumbnailCapture
{
    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    public static System.Windows.Media.ImageSource? Capture(IntPtr hwnd, int maxWidth = 400, int maxHeight = 260)
    {
        if (hwnd == IntPtr.Zero || !User32.IsWindow(hwnd)) return null;

        User32.GetWindowRect(hwnd, out var rect);
        int w = rect.Right - rect.Left;
        int h = rect.Bottom - rect.Top;
        if (w <= 0 || h <= 0) return null;

        using var native = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(native);
        var hdc = g.GetHdc();
        try
        {
            User32.PrintWindow(hwnd, hdc, User32.PW_RENDERFULLCONTENT);
        }
        finally
        {
            g.ReleaseHdc(hdc);
        }

        double scale = Math.Min(1.0, Math.Min((double)maxWidth / w, (double)maxHeight / h));
        int dw = Math.Max(1, (int)(w * scale));
        int dh = Math.Max(1, (int)(h * scale));

        using var scaled = new Bitmap(dw, dh, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var sg = Graphics.FromImage(scaled);
        sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
        sg.DrawImage(native, 0, 0, dw, dh);

        var hBmp = scaled.GetHbitmap();
        try
        {
            var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                hBmp, IntPtr.Zero, System.Windows.Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromWidthAndHeight(dw, dh));
            source.Freeze();
            return source;
        }
        finally
        {
            DeleteObject(hBmp);
        }
    }
}
