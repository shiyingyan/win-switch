using System.Text.Json.Serialization;

namespace WinSwitch.Core.Models;

[Flags]
public enum ModifierKeys : byte
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8
}

/// <summary>A global hotkey definition: modifier combination plus a Windows virtual-key code.</summary>
public sealed class HotkeyDefinition
{
    public ModifierKeys Modifiers { get; set; }

    /// <summary>Windows virtual-key code (e.g. VK_TAB = 0x09, VK_OEM_3 = 0xC0 for `).</summary>
    public uint VirtualKey { get; set; }

    public HotkeyDefinition() { }

    public HotkeyDefinition(ModifierKeys modifiers, uint virtualKey)
    {
        Modifiers = modifiers;
        VirtualKey = virtualKey;
    }

    [JsonIgnore]
    public bool IsValid => VirtualKey != 0 && Modifiers != ModifierKeys.None;

    public override string ToString() => Format(Modifiers, VirtualKey);

    public static string Format(ModifierKeys mods, uint vk)
    {
        var parts = new List<string>(4);
        if ((mods & ModifierKeys.Win) != 0) parts.Add("Win");
        if ((mods & ModifierKeys.Control) != 0) parts.Add("Ctrl");
        if ((mods & ModifierKeys.Alt) != 0) parts.Add("Alt");
        if ((mods & ModifierKeys.Shift) != 0) parts.Add("Shift");
        parts.Add(VkName(vk));
        return string.Join('+', parts);
    }

    private static string VkName(uint vk) => vk switch
    {
        0x09 => "Tab",
        0xC0 => "`",
        0xBD => "-",
        0xBB => "=",
        0x08 => "Backspace",
        0x0D => "Enter",
        0x20 => "Space",
        0x1B => "Esc",
        _ when vk >= 0x30 && vk <= 0x39 => ((char)vk).ToString(),      // 0-9
        _ when vk >= 0x41 && vk <= 0x5A => ((char)vk).ToString(),      // A-Z
        _ when vk >= 0x70 && vk <= 0x7B => "F" + (vk - 0x6F),          // F1-F12
        _ => "VK_" + vk
    };
}
