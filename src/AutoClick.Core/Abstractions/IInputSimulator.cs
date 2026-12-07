using AutoClick.Core.Models;

namespace AutoClick.Core.Abstractions;

public interface IInputSimulator
{
    void LeftClick(ClickType clickType, ScreenPoint? fixedPosition);
    ScreenPoint GetCursorPosition();
}

