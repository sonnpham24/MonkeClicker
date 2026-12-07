using System.ComponentModel;
using System.Runtime.InteropServices;
using AutoClick.Core.Abstractions;
using AutoClick.Core.Models;

namespace AutoClick.App.Interop;

public sealed class Win32InputSimulator : IInputSimulator
{
    private const uint InputMouse = 0;
    private const uint MouseEventLeftDown = 0x0002;
    private const uint MouseEventLeftUp = 0x0004;

    public void LeftClick(ClickType clickType, ScreenPoint? fixedPosition)
    {
        if (fixedPosition is { } pos)
        {
            if (!SetCursorPos(pos.X, pos.Y))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to move cursor to target coordinates.");
            }
        }

        var count = clickType == ClickType.Double ? 2 : 1;
        var inputs = new INPUT[count * 2];
        for (var i = 0; i < count; i++)
        {
            inputs[i * 2] = CreateLeftButtonInput(MouseEventLeftDown);
            inputs[i * 2 + 1] = CreateLeftButtonInput(MouseEventLeftUp);
        }

        var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        if (sent != inputs.Length)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "SendInput did not send all click events.");
        }
    }

    public ScreenPoint GetCursorPosition()
    {
        if (!GetCursorPos(out var pt))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to read cursor position.");
        }

        return new ScreenPoint(pt.X, pt.Y);
    }

    private static INPUT CreateLeftButtonInput(uint flags) => new()
    {
        type = InputMouse,
        U = new InputUnion
        {
            mi = new MOUSEINPUT
            {
                dwFlags = flags
            }
        }
    };

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }
}

