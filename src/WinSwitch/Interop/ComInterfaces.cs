using System.Runtime.InteropServices;

namespace WinSwitch.Interop;

/// <summary>COM wrapper for IVirtualDesktopManager (Windows 10+ virtual desktops).</summary>
[ComImport]
[Guid("a5cd92ff-e291-4be9-9c88-f2c8b6b06a8b")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IVirtualDesktopManager
{
    [PreserveSig]
    int IsWindowOnCurrentVirtualDesktop(IntPtr topLevelWindow);

    Guid GetWindowDesktopId(IntPtr topLevelWindow);

    int MoveWindowToDesktop(IntPtr topLevelWindow, ref Guid desktopId);
}

/// <summary>Activator for the VirtualDesktopManager COM object.</summary>
internal static class VirtualDesktopManagerFactory
{
    // CLSID_VirtualDesktopManager
    private static readonly Guid Clsid = new("AA50BBC7-6D1D-4A6E-8FCE-7CECEA3DE3E7");

    public static IVirtualDesktopManager? Create()
    {
        try
        {
            var type = Type.GetTypeFromCLSID(Clsid);
            return type == null ? null : (IVirtualDesktopManager?)Activator.CreateInstance(type);
        }
        catch
        {
            return null;
        }
    }
}
