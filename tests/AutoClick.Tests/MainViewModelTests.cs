using System.Windows.Input;
using AutoClick.App.ViewModels;
using AutoClick.Core.Abstractions;
using AutoClick.Core.Models;
using AutoClick.Core.Services;

namespace AutoClick.Tests;

public sealed class MainViewModelTests
{
    private sealed class FakeInputSimulator : IInputSimulator
    {
        public int ClickCount { get; private set; }
        public void LeftClick(ClickType clickType, ScreenPoint? fixedPosition) => ClickCount++;
        public ScreenPoint GetCursorPosition() => new(0, 0);
    }

    private sealed class FakeHotkeyService : IHotkeyService
    {
        public event EventHandler? HotkeyPressed;
        public HotkeyBinding? RegisteredBinding { get; private set; }
        public bool ShouldFailRegister { get; set; }
        public int UnregisterCalls { get; private set; }

        public bool Register(HotkeyBinding binding)
        {
            if (ShouldFailRegister) return false;
            RegisteredBinding = binding;
            return true;
        }

        public void Unregister()
        {
            UnregisterCalls++;
            RegisteredBinding = null;
        }

        public void SimulatePress() => HotkeyPressed?.Invoke(this, EventArgs.Empty);
        public void Dispose() { }
    }

    [Fact]
    public void SwitchingRateMode_SyncsCpsAndIntervalValues()
    {
        var sim = new FakeInputSimulator();
        using var engine = new AutoClickEngine(sim);
        using var hotkeys = new FakeHotkeyService();
        using var vm = new MainViewModel(engine, hotkeys, dispatchToUi: a => a());

        vm.CpsText = "20";
        vm.RateMode = RateMode.IntervalMs;
        Assert.Equal("50", vm.IntervalMsText);
        Assert.Contains("20", vm.RateSummaryText);

        vm.IntervalMsText = "250";
        vm.RateMode = RateMode.Cps;
        Assert.Equal("4", vm.CpsText);
        Assert.Contains("250 ms", vm.RateSummaryText);
    }

    [Theory]
    [InlineData(RateMode.Cps, "0", "100", RepeatMode.Infinite, "100", PositionMode.CurrentCursor, "0", "0")]
    [InlineData(RateMode.Cps, "abc", "100", RepeatMode.Infinite, "100", PositionMode.CurrentCursor, "0", "0")]
    [InlineData(RateMode.Cps, "150", "100", RepeatMode.Infinite, "100", PositionMode.CurrentCursor, "0", "0")]
    [InlineData(RateMode.IntervalMs, "10", "5", RepeatMode.Infinite, "100", PositionMode.CurrentCursor, "0", "0")]
    [InlineData(RateMode.IntervalMs, "10", "100", RepeatMode.Count, "0", PositionMode.CurrentCursor, "0", "0")]
    [InlineData(RateMode.IntervalMs, "10", "100", RepeatMode.Infinite, "100", PositionMode.Fixed, "abc", "10")]
    public async Task StartStopAsync_InvalidInputs_ShowsValidationAndDoesNotStart(
        RateMode rateMode,
        string cps,
        string interval,
        RepeatMode repeatMode,
        string repeatCount,
        PositionMode positionMode,
        string x,
        string y)
    {
        var sim = new FakeInputSimulator();
        using var engine = new AutoClickEngine(sim);
        using var hotkeys = new FakeHotkeyService();
        using var vm = new MainViewModel(engine, hotkeys, dispatchToUi: a => a());

        vm.RateMode = rateMode;
        vm.CpsText = cps;
        vm.IntervalMsText = interval;
        vm.RepeatMode = repeatMode;
        vm.RepeatCountText = repeatCount;
        vm.PositionMode = positionMode;
        vm.FixedXText = x;
        vm.FixedYText = y;

        await vm.StartStopAsync();

        Assert.False(vm.IsRunning);
        Assert.True(vm.HasValidationError);
        Assert.Equal(0, sim.ClickCount);
    }

    [Fact]
    public void TryBuildConfig_AcceptsDecimalCommaInCps()
    {
        var sim = new FakeInputSimulator();
        using var engine = new AutoClickEngine(sim);
        using var hotkeys = new FakeHotkeyService();
        using var vm = new MainViewModel(engine, hotkeys, dispatchToUi: a => a());

        vm.RateMode = RateMode.Cps;
        vm.CpsText = "2,5";

        var ok = vm.TryBuildConfig(out var config, out var error);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(2.5, config!.Cps);
    }

    [Fact]
    public async Task StartStopAsync_LocksSettingsWhileRunningAndTracksClicks()
    {
        var sim = new FakeInputSimulator();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var engine = new AutoClickEngine(sim, (_, _) => Task.CompletedTask);
        using var hotkeys = new FakeHotkeyService();
        using var vm = new MainViewModel(engine, hotkeys, dispatchToUi: a => a());

        bool? canEditDuringRun = null;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.IsRunning))
            {
                if (vm.IsRunning) canEditDuringRun = vm.CanEditSettings;
                else done.TrySetResult();
            }
        };

        vm.RepeatMode = RepeatMode.Count;
        vm.RepeatCountText = "3";

        await vm.StartStopAsync();
        await done.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.False(canEditDuringRun);
        Assert.True(vm.CanEditSettings);
        Assert.False(vm.IsRunning);
        Assert.Equal(3, vm.CompletedClicks);
    }

    [Fact]
    public void PickLocation_UpdatesFixedPositionWhenConfirmedAndIgnoresCancel()
    {
        ScreenPoint? result = new ScreenPoint(640, 480);
        var sim = new FakeInputSimulator();
        using var engine = new AutoClickEngine(sim);
        using var hotkeys = new FakeHotkeyService();
        using var vm = new MainViewModel(engine, hotkeys, () => result, a => a());

        vm.PickLocation();
        Assert.Equal(PositionMode.Fixed, vm.PositionMode);
        Assert.Equal("640", vm.FixedXText);
        Assert.Equal("480", vm.FixedYText);

        result = null;
        vm.PickLocation();
        Assert.Equal("640", vm.FixedXText);
        Assert.Equal("480", vm.FixedYText);
    }

    [Fact]
    public async Task HotkeyCapture_RebindsCancelsAndHandlesRegisterFailure()
    {
        var sim = new FakeInputSimulator();
        using var engine = new AutoClickEngine(sim);
        using var hotkeys = new FakeHotkeyService();
        using var vm = new MainViewModel(engine, hotkeys, dispatchToUi: a => a());

        vm.InitializeHotkey();
        Assert.Equal("F6", hotkeys.RegisteredBinding!.DisplayText);

        // Rebind to Ctrl + F8
        vm.BeginHotkeyCapture();
        Assert.True(vm.IsCapturingHotkey);
        Assert.Null(hotkeys.RegisteredBinding);

        var handled = vm.TryCaptureHotkey(Key.F8, ModifierKeys.Control);
        Assert.True(handled);
        Assert.False(vm.IsCapturingHotkey);
        Assert.Equal("Ctrl + F8", vm.HotkeyDisplay);
        Assert.Contains("Ctrl + F8", vm.StartStopButtonText);
        Assert.Equal("Ctrl + F8", hotkeys.RegisteredBinding!.DisplayText);

        // Cancel with Escape preserves Ctrl + F8
        vm.BeginHotkeyCapture();
        Assert.True(vm.TryCaptureHotkey(Key.Escape, ModifierKeys.None));
        Assert.False(vm.IsCapturingHotkey);
        Assert.Equal("Ctrl + F8", vm.HotkeyDisplay);
        Assert.Equal("Ctrl + F8", hotkeys.RegisteredBinding!.DisplayText);

        // Registration failure restores previous hotkey and sets HotkeyErrorMessage
        vm.BeginHotkeyCapture();
        hotkeys.ShouldFailRegister = true;
        Assert.True(vm.TryCaptureHotkey(Key.F9, ModifierKeys.None));
        Assert.True(vm.HasHotkeyError);
        Assert.Equal("Ctrl + F8", vm.HotkeyDisplay);

        // Always on top toggle
        vm.AlwaysOnTop = true;
        Assert.True(vm.AlwaysOnTop);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task HotkeyPressed_TogglesRunningState()
    {
        var sim = new FakeInputSimulator();
        var clicked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var engine = new AutoClickEngine(sim);
        engine.ClickExecuted += (_, _) => clicked.TrySetResult();

        using var hotkeys = new FakeHotkeyService();
        using var vm = new MainViewModel(engine, hotkeys, dispatchToUi: a => a());
        vm.RateMode = RateMode.IntervalMs;
        vm.IntervalMsText = "5000";

        hotkeys.SimulatePress();
        await clicked.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(vm.IsRunning);

        hotkeys.SimulatePress();
        await Task.Delay(50);
        Assert.False(vm.IsRunning);
    }
}

