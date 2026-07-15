using WinSwitch.Core.Models;

namespace WinSwitch.Core.Switcher;

/// <summary>
/// Pure selection state for the switcher overlay: open at an initial index,
/// cycle forward/backward with wrap, close returning the selected index.
/// </summary>
public sealed class SwitcherState
{
    public int Count { get; private set; }
    public int SelectedIndex { get; private set; }
    public bool IsActive { get; private set; }
    public int TabCount { get; private set; }

    public void Open(int count, int initialIndex)
    {
        Count = count;
        SelectedIndex = count > 0 ? Wrap(initialIndex, count) : 0;
        IsActive = count > 0;
        TabCount = 1;
    }

    public void Move(SwitcherDirection direction)
    {
        if (!IsActive || Count == 0) return;
        int delta = direction == SwitcherDirection.Forward ? 1 : -1;
        SelectedIndex = Wrap(SelectedIndex + delta, Count);
        TabCount++;
    }

    /// <summary>Set the selected index directly (used for mouse-click selection).</summary>
    public void SetSelectedIndex(int index)
    {
        if (!IsActive || Count == 0) return;
        SelectedIndex = Wrap(index, Count);
    }

    /// <summary>Close and return the selected index (or -1 if not active).</summary>
    public int Close()
    {
        if (!IsActive) return -1;
        IsActive = false;
        return SelectedIndex;
    }

    public void Reset()
    {
        IsActive = false;
        Count = 0;
        SelectedIndex = 0;
        TabCount = 0;
    }

    private static int Wrap(int value, int count) => ((value % count) + count) % count;
}
