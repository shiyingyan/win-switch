namespace WinSwitch.Core.Models;

public enum SwitcherMode
{
    /// <summary>macOS-style horizontal app-icon row only. Lowest resource use.</summary>
    IconRow,

    /// <summary>App-icon row plus a live DWM thumbnail of the selected app's window.</summary>
    IconRowWithThumbnails
}
