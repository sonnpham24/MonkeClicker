using System.Windows.Input;
using AutoClick.App.ViewModels;
using AutoClick.Core.Models;

namespace AutoClick.Tests;

public sealed class HotkeyBindingTests
{
    [Fact]
    public void DefaultBinding_IsF6WithoutModifiers()
    {
        var binding = HotkeyBinding.Default;

        Assert.Equal(0x75, binding.VirtualKeyCode);
        Assert.Equal(HotkeyModifiers.None, binding.Modifiers);
        Assert.Equal("F6", binding.DisplayText);
    }

    [Fact]
    public void DisplayText_FormatsModifiersInConsistentOrder()
    {
        var binding = new HotkeyBinding(0x41, HotkeyModifiers.Shift | HotkeyModifiers.Control | HotkeyModifiers.Alt, "A");

        Assert.Equal("Ctrl + Alt + Shift + A", binding.DisplayText);
    }

    [Theory]
    [InlineData(0x10, HotkeyModifiers.None, false)] // Shift
    [InlineData(0x11, HotkeyModifiers.None, false)] // Ctrl
    [InlineData(0x12, HotkeyModifiers.None, false)] // Alt
    [InlineData(0x1B, HotkeyModifiers.None, false)] // Escape
    [InlineData(0x1B, HotkeyModifiers.Control, false)] // Ctrl+Escape
    [InlineData(0x20, HotkeyModifiers.None, false)] // Bare Space
    [InlineData(0x0D, HotkeyModifiers.None, false)] // Bare Enter
    [InlineData(0x20, HotkeyModifiers.Control, true)] // Ctrl+Space
    [InlineData(0x75, HotkeyModifiers.None, true)] // F6
    [InlineData(0x41, HotkeyModifiers.Alt, true)] // Alt+A
    public void IsSupportedVirtualKey_EnforcesSafetyRules(int vk, HotkeyModifiers mods, bool expected)
    {
        Assert.Equal(expected, HotkeyBinding.IsSupportedVirtualKey(vk, mods));
    }

    [Fact]
    public void TryFromWpfKey_MapsFunctionDigitNumpadAndModifiers()
    {
        Assert.True(HotkeyKeyMapper.TryFromWpfKey(Key.F8, ModifierKeys.Control | ModifierKeys.Shift, out var f8));
        Assert.Equal("Ctrl + Shift + F8", f8!.DisplayText);

        Assert.True(HotkeyKeyMapper.TryFromWpfKey(Key.D5, ModifierKeys.Alt, out var d5));
        Assert.Equal("Alt + 5", d5!.DisplayText);

        Assert.True(HotkeyKeyMapper.TryFromWpfKey(Key.NumPad3, ModifierKeys.None, out var num3));
        Assert.Equal("Num3", num3!.DisplayText);

        Assert.False(HotkeyKeyMapper.TryFromWpfKey(Key.LeftCtrl, ModifierKeys.Control, out _));
        Assert.False(HotkeyKeyMapper.TryFromWpfKey(Key.Escape, ModifierKeys.None, out _));
        Assert.False(HotkeyKeyMapper.TryFromWpfKey(Key.Space, ModifierKeys.None, out _));
    }
}

