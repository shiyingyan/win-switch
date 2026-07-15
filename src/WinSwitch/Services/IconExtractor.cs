using System.Collections.Concurrent;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>Extracts and caches per-process icons as frozen WPF ImageSources.</summary>
public sealed class IconExtractor
{
    private readonly ConcurrentDictionary<string, ImageSource?> _cache = new();
    private const int MaxCacheSize = 128;

    public ImageSource? GetIcon(string? processPath)
    {
        if (string.IsNullOrEmpty(processPath)) return null;
        var result = _cache.GetOrAdd(processPath, Load);

        if (_cache.Count > MaxCacheSize)
        {
            _cache.Clear();
            _cache.TryAdd(processPath, result);
        }
        return result;
    }

    private static ImageSource? Load(string path)
    {
        // 1) SHGetFileInfo large icon — best coverage (incl. many UWP shell icons).
        try
        {
            var shfi = new Shell32.SHFILEINFO();
            var size = (uint)Marshal.SizeOf<Shell32.SHFILEINFO>();
            Shell32.SHGetFileInfo(path, 0, ref shfi, size, Shell32.SHGFI_ICON | Shell32.SHGFI_LARGEICON);
            if (shfi.hIcon != IntPtr.Zero)
            {
                var src = Imaging.CreateBitmapSourceFromHIcon(shfi.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                Shell32.DestroyIcon(shfi.hIcon);
                return src;
            }
        }
        catch { /* fall through */ }

        // 2) Fallback: ExtractAssociatedIcon (works for classic Win32 exes).
        try
        {
            using var icon = Icon.ExtractAssociatedIcon(path);
            if (icon != null)
            {
                var src = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                return src;
            }
        }
        catch { /* give up */ }

        return null;
    }
}
