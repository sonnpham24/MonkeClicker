using AutoClick.Core.Models;

namespace AutoClick.Core.Abstractions;

public interface IHotkeyService : IDisposable
{
    event EventHandler? HotkeyPressed;
    bool Register(HotkeyBinding binding);
    void Unregister();
}

