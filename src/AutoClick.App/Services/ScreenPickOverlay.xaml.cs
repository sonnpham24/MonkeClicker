using System.Windows;
using System.Windows.Input;
using AutoClick.Core.Abstractions;
using AutoClick.Core.Models;

namespace AutoClick.App.Services;

public partial class ScreenPickOverlay : Window
{
    private readonly IInputSimulator _inputSimulator;

    public ScreenPickOverlay(IInputSimulator inputSimulator)
    {
        _inputSimulator = inputSimulator ?? throw new ArgumentNullException(nameof(inputSimulator));
        InitializeComponent();

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
    }

    public ScreenPoint? PickedPoint { get; private set; }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        var pt = _inputSimulator.GetCursorPosition();
        CoordLabel.Text = $"  •  {pt.X}, {pt.Y}";
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        PickedPoint = _inputSimulator.GetCursorPosition();
        DialogResult = true;
        Close();
    }

    private void OnMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
    }
}

