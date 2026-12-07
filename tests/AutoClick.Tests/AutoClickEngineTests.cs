using AutoClick.Core.Abstractions;
using AutoClick.Core.Models;
using AutoClick.Core.Services;

namespace AutoClick.Tests;

public sealed class AutoClickEngineTests
{
    private sealed class FakeInputSimulator : IInputSimulator
    {
        public List<(ClickType Type, ScreenPoint? Position)> Calls { get; } = [];
        public Exception? ExceptionToThrow { get; set; }
        public ScreenPoint CurrentCursor { get; set; } = new(120, 240);

        public void LeftClick(ClickType clickType, ScreenPoint? fixedPosition)
        {
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            lock (Calls)
            {
                Calls.Add((clickType, fixedPosition));
            }
        }

        public ScreenPoint GetCursorPosition() => CurrentCursor;
    }

    [Fact]
    public async Task StartAsync_RepeatCount_ExecutesExactCountAndStops()
    {
        var sim = new FakeInputSimulator();
        using var engine = new AutoClickEngine(sim, (_, _) => Task.CompletedTask);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var states = new List<bool>();
        engine.RunningChanged += (_, running) =>
        {
            states.Add(running);
            if (!running) finished.TrySetResult();
        };

        var started = await engine.StartAsync(new ClickConfig
        {
            RateMode = RateMode.IntervalMs,
            IntervalMs = 20,
            ClickType = ClickType.Double,
            RepeatMode = RepeatMode.Count,
            RepeatCount = 5,
            PositionMode = PositionMode.Fixed,
            FixedPosition = new ScreenPoint(500, 320)
        });

        Assert.True(started);
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.False(engine.IsRunning);
        Assert.Equal(5, engine.CompletedClicks);
        Assert.Equal([true, false], states);
        Assert.Equal(5, sim.Calls.Count);
        Assert.All(sim.Calls, c =>
        {
            Assert.Equal(ClickType.Double, c.Type);
            Assert.Equal(new ScreenPoint(500, 320), c.Position);
        });
    }

    [Fact]
    public async Task StartAsync_CurrentCursorMode_PassesNullPosition()
    {
        var sim = new FakeInputSimulator();
        using var engine = new AutoClickEngine(sim, (_, _) => Task.CompletedTask);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        engine.RunningChanged += (_, running) => { if (!running) finished.TrySetResult(); };

        await engine.StartAsync(new ClickConfig
        {
            RepeatMode = RepeatMode.Count,
            RepeatCount = 2,
            PositionMode = PositionMode.CurrentCursor
        });

        await finished.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(2, sim.Calls.Count);
        Assert.All(sim.Calls, c => Assert.Null(c.Position));
    }

    [Fact]
    public async Task StopAsync_CancelsLongIntervalImmediately()
    {
        var sim = new FakeInputSimulator();
        var firstClickSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var engine = new AutoClickEngine(sim);
        engine.ClickExecuted += (_, _) => firstClickSignal.TrySetResult();

        await engine.StartAsync(new ClickConfig
        {
            RateMode = RateMode.IntervalMs,
            IntervalMs = 60_000,
            RepeatMode = RepeatMode.Infinite
        });

        await firstClickSignal.Task.WaitAsync(TimeSpan.FromSeconds(2));

        var stopTask = engine.StopAsync();
        await stopTask.WaitAsync(TimeSpan.FromMilliseconds(500));

        Assert.False(engine.IsRunning);
        Assert.Single(sim.Calls);
    }

    [Fact]
    public async Task StartAsync_WhenAlreadyRunning_ReturnsFalseWithoutSecondLoop()
    {
        var sim = new FakeInputSimulator();
        var delayGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var engine = new AutoClickEngine(sim, async (_, ct) => await delayGate.Task.WaitAsync(ct));

        var first = await engine.StartAsync(new ClickConfig { RepeatMode = RepeatMode.Infinite });
        var second = await engine.StartAsync(new ClickConfig { RepeatMode = RepeatMode.Infinite });

        Assert.True(first);
        Assert.False(second);

        await engine.StopAsync();
    }

    [Fact]
    public async Task StartAsync_InvalidConfig_ReturnsFalseAndRaisesError()
    {
        var sim = new FakeInputSimulator();
        using var engine = new AutoClickEngine(sim);
        string? error = null;
        engine.ErrorOccurred += (_, msg) => error = msg;

        var started = await engine.StartAsync(new ClickConfig
        {
            RateMode = RateMode.IntervalMs,
            IntervalMs = 2
        });

        Assert.False(started);
        Assert.False(engine.IsRunning);
        Assert.NotNull(error);
        Assert.Empty(sim.Calls);
    }

    [Fact]
    public async Task SimulatorException_StopsEngineAndReportsError()
    {
        var sim = new FakeInputSimulator { ExceptionToThrow = new InvalidOperationException("SendInput failed") };
        using var engine = new AutoClickEngine(sim);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        string? error = null;
        engine.ErrorOccurred += (_, msg) => error = msg;
        engine.RunningChanged += (_, running) => { if (!running) finished.TrySetResult(); };

        await engine.StartAsync(new ClickConfig());
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.False(engine.IsRunning);
        Assert.Equal("SendInput failed", error);
    }

    [Fact]
    public async Task ToggleAsync_StartsThenStops()
    {
        var sim = new FakeInputSimulator();
        var firstClick = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var engine = new AutoClickEngine(sim);
        engine.ClickExecuted += (_, _) => firstClick.TrySetResult();

        var cfg = new ClickConfig { RateMode = RateMode.IntervalMs, IntervalMs = 5000 };
        await engine.ToggleAsync(cfg);
        await firstClick.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(engine.IsRunning);

        await engine.ToggleAsync(cfg);
        Assert.False(engine.IsRunning);
    }
}

