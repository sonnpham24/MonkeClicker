using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using AutoClick.App.Interop;
using AutoClick.App.Services;
using AutoClick.App.ViewModels;
using AutoClick.Core.Models;
using AutoClick.Core.Services;

namespace AutoClick.App;

public partial class MainWindow : Window
{
    private readonly Win32InputSimulator _inputSimulator = new();
    private MainViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var hotkeyService = new Win32HotkeyService(handle);
        var engine = new AutoClickEngine(_inputSimulator);

        _viewModel = new MainViewModel(engine, hotkeyService, PickScreenPoint);
        DataContext = _viewModel;
        _viewModel.InitializeHotkey();
    }

    private ScreenPoint? PickScreenPoint()
    {
        var previousTopmost = Topmost;
        Hide();
        try
        {
            var overlay = new ScreenPickOverlay(_inputSimulator);
            var confirmed = overlay.ShowDialog() == true;
            return confirmed ? overlay.PickedPoint : null;
        }
        finally
        {
            Show();
            Topmost = previousTopmost;
            Activate();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_viewModel is null || !_viewModel.IsCapturingHotkey)
        {
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        _viewModel.TryCaptureHotkey(key, Keyboard.Modifiers);
        e.Handled = true;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel?.Dispose();
        _viewModel = null;
    }
}
