using System.Windows.Input;
using AutoClick.Core.Models;

namespace AutoClick.App.ViewModels;

public static class HotkeyKeyMapper
{
    /// <summary>
    /// Converts a WPF <see cref="Key"/> and <see cref="ModifierKeys"/> to a <see cref="HotkeyBinding"/>.
    /// Returns false if the key is reserved (e.g. Escape), modifier-only, or unsafe without modifiers.
    /// </summary>
    public static bool TryFromWpfKey(Key key, ModifierKeys wpfModifiers, out HotkeyBinding? binding)
    {
        var actualKey = key == Key.System ? Key.None : key;
        if (actualKey == Key.None)
        {
            binding = null;
            return false;
        }

        var virtualKey = KeyInterop.VirtualKeyFromKey(actualKey);
        var modifiers = HotkeyModifiers.None;
        if (wpfModifiers.HasFlag(ModifierKeys.Control)) modifiers |= HotkeyModifiers.Control;
        if (wpfModifiers.HasFlag(ModifierKeys.Alt)) modifiers |= HotkeyModifiers.Alt;
        if (wpfModifiers.HasFlag(ModifierKeys.Shift)) modifiers |= HotkeyModifiers.Shift;

        if (!HotkeyBinding.IsSupportedVirtualKey(virtualKey, modifiers))
        {
            binding = null;
            return false;
        }

        var label = FormatKeyLabel(actualKey);
        binding = new HotkeyBinding(virtualKey, modifiers, label);
        return true;
    }

    private static string FormatKeyLabel(Key key)
    {
        if (key is >= Key.D0 and <= Key.D9)
        {
            return ((char)('0' + (key - Key.D0))).ToString();
        }

        if (key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return $"Num{(int)(key - Key.NumPad0)}";
        }

        return key.ToString();
    }
}

