Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
public static class K {
  [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, IntPtr dwExtraInfo);
  [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hwnd);
  [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
  [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int w, int h, IntPtr hdcSrc, int xSrc, int ySrc, int rop);
  [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
  [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int w, int h);
  [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
  [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
  [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
  [DllImport("user32.dll")] public static extern int GetSystemMetrics(int nIndex);

  public static void Capture(string path) {
    int w = GetSystemMetrics(0);
    int h = GetSystemMetrics(1);
    IntPtr hdcScreen = GetDC(IntPtr.Zero);
    IntPtr hdcMem = CreateCompatibleDC(hdcScreen);
    IntPtr hBmp = CreateCompatibleBitmap(hdcScreen, w, h);
    IntPtr hOld = SelectObject(hdcMem, hBmp);
    BitBlt(hdcMem, 0, 0, w, h, hdcScreen, 0, 0, 0x00CC0020);
    SelectObject(hdcMem, hOld);
    Bitmap bmp = Image.FromHbitmap(hBmp);
    bmp.Save(path, ImageFormat.Png);
    bmp.Dispose();
    DeleteObject(hBmp);
    DeleteDC(hdcMem);
    ReleaseDC(IntPtr.Zero, hdcScreen);
  }
}
"@

$VK_MENU = 0x12
$VK_TAB  = 0x09
$KEYUP   = 0x0002

[K]::keybd_event($VK_MENU, 0, 0, 0)        # Alt down
[K]::keybd_event($VK_TAB, 0, 0, 0)         # Tab down -> triggers switcher Show
[K]::keybd_event($VK_TAB, 0, $KEYUP, 0)    # Tab up
Start-Sleep -Milliseconds 2500             # wait for enumeration + Show() + render

$out = "D:\code\tools\win-switch\overlay-shot.png"
[K]::Capture($out)
Write-Host "Screenshot saved: $out"

[K]::keybd_event($VK_MENU, 0, $KEYUP, 0)   # Alt up -> dismiss
