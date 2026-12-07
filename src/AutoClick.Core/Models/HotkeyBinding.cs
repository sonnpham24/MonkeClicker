namespace AutoClick.Core.Models;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4
}

public sealed record HotkeyBinding(int VirtualKeyCode, HotkeyModifiers Modifiers, string KeyLabel)
{
    public const int DefaultVirtualKey = 0x75; // VK_F6

    public static HotkeyBinding Default => new(DefaultVirtualKey, HotkeyModifiers.None, "F6");

    public string DisplayText
    {
        get
        {
            var parts = new List<string>(4);
            if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
            if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
            if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
            parts.Add(string.IsNullOrWhiteSpace(KeyLabel) ? $"0x{VirtualKeyCode:X2}" : KeyLabel);
            return string.Join(" + ", parts);
        }
    }

    /// <summary>
    /// Checks whether a Win32 virtual key and modifier combination is safe and valid as a global hotkey.
    /// </summary>
    public static bool IsSupportedVirtualKey(int virtualKeyCode, HotkeyModifiers modifiers)
    {
        if (virtualKeyCode <= 0 || virtualKeyCode > 0xFF)
        {
            return false;
        }

        // Reject modifier-only keys (Shift, Ctrl, Alt, Win)
        if (virtualKeyCode is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or >= 0xA0 and <= 0xA5)
        {
            return false;
        }

        // Escape is always reserved to cancel key capture; bare Enter/Tab/Space break UI navigation
        if (virtualKeyCode == 0x1B)
        {
            return false;
        }

        if (modifiers == HotkeyModifiers.None && virtualKeyCode is 0x09 or 0x0D or 0x20)
        {
            return false;
        }

        return true;
    }
}

