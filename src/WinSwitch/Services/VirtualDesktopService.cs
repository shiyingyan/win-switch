using WinSwitch.Interop;

namespace WinSwitch.Services;

/// <summary>Wraps IVirtualDesktopManager to test whether a window is on the active virtual desktop.</summary>
public sealed class VirtualDesktopService
{
    private readonly IVirtualDesktopManager? _manager;

    public VirtualDesktopService()
    {
        _manager = VirtualDesktopManagerFactory.Create();
    }

    public bool IsOnCurrentDesktop(IntPtr hwnd)
    {
        if (_manager == null) return true; // virtual desktops unavailable -> don't filter
        try
        {
            int hr = _manager.IsWindowOnCurrentVirtualDesktop(hwnd);
            return hr == 0; // S_OK = on current desktop; S_FALSE (1) = not
        }
        catch
        {
            return true; // be permissive on unexpected COM errors
        }
    }
}
