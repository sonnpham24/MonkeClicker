using System.Runtime.InteropServices;
using System.Windows.Interop;
using AutoClick.Core.Abstractions;
using AutoClick.Core.Models;

namespace AutoClick.App.Interop;

public sealed class Win32HotkeyService : IHotkeyService
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0xAC01;
    private const uint ModNoRepeat = 0x4000;

    private readonly IntPtr _windowHandle;
    private readonly HwndSource? _hwndSource;
    private bool _isRegistered;
    private bool _disposed;

    public Win32HotkeyService(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
        _hwndSource = HwndSource.FromHwnd(windowHandle);
        _hwndSource?.AddHook(WndProc);
    }

    public event EventHandler? HotkeyPressed;

    public bool Register(HotkeyBinding binding)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(binding);

        Unregister();

        if (_windowHandle == IntPtr.Zero)
        {
            return false;
        }

        var mods = (uint)binding.Modifiers | ModNoRepeat;
        _isRegistered = RegisterHotKey(_windowHandle, HotkeyId, mods, (uint)binding.VirtualKeyCode);
        return _isRegistered;
    }

    public void Unregister()
    {
        if (_isRegistered && _windowHandle != IntPtr.Zero)
        {
            UnregisterHotKey(_windowHandle, HotkeyId);
            _isRegistered = false;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Unregister();
        _hwndSource?.RemoveHook(WndProc);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}

