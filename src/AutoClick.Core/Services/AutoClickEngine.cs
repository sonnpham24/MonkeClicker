using System.Diagnostics;
using AutoClick.Core.Abstractions;
using AutoClick.Core.Models;

namespace AutoClick.Core.Services;

public sealed class AutoClickEngine : IDisposable
{
    private readonly IInputSimulator _inputSimulator;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private readonly SemaphoreSlim _stateGate = new(1, 1);

    private CancellationTokenSource? _cts;
    private Task? _runTask;
    private bool _disposed;

    public AutoClickEngine(
        IInputSimulator inputSimulator,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        _inputSimulator = inputSimulator ?? throw new ArgumentNullException(nameof(inputSimulator));
        _delayAsync = delayAsync ?? ((span, ct) => Task.Delay(span, ct));
    }

    public bool IsRunning { get; private set; }
    public long CompletedClicks { get; private set; }

    public event EventHandler<bool>? RunningChanged;
    public event EventHandler<long>? ClickExecuted;
    public event EventHandler<string>? ErrorOccurred;

    /// <summary>
    /// Starts the autoclick loop with the provided configuration if valid and not already running.
    /// </summary>
    public async Task<bool> StartAsync(ClickConfig config)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var validation = ClickRateConverter.Validate(config);
        if (!validation.IsValid)
        {
            ErrorOccurred?.Invoke(this, validation.ErrorMessage ?? "Invalid configuration.");
            return false;
        }

        await _stateGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (IsRunning)
            {
                return false;
            }

            CompletedClicks = 0;
            _cts = new CancellationTokenSource();
            IsRunning = true;
            RunningChanged?.Invoke(this, true);

            var token = _cts.Token;
            _runTask = Task.Run(() => RunLoopAsync(config, validation.ResolvedIntervalMs, token), CancellationToken.None);
            return true;
        }
        finally
        {
            _stateGate.Release();
        }
    }

    /// <summary>
    /// Stops the autoclick loop immediately and awaits loop termination.
    /// </summary>
    public async Task StopAsync()
    {
        if (_disposed)
        {
            return;
        }

        Task? pendingTask;
        await _stateGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!IsRunning && _runTask is null)
            {
                return;
            }

            _cts?.Cancel();
            pendingTask = _runTask;
        }
        finally
        {
            _stateGate.Release();
        }

        if (pendingTask is not null)
        {
            await pendingTask.ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Toggles between Running and Idle states.
    /// </summary>
    public async Task ToggleAsync(ClickConfig config)
    {
        if (IsRunning)
        {
            await StopAsync().ConfigureAwait(false);
        }
        else
        {
            await StartAsync(config).ConfigureAwait(false);
        }
    }

    private async Task RunLoopAsync(ClickConfig config, int intervalMs, CancellationToken ct)
    {
        var interval = TimeSpan.FromMilliseconds(intervalMs);
        ScreenPoint? targetPosition = config.PositionMode == PositionMode.Fixed ? config.FixedPosition : null;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            long clickCount = 0;
            while (!ct.IsCancellationRequested)
            {
                var iterationStart = stopwatch.Elapsed;

                _inputSimulator.LeftClick(config.ClickType, targetPosition);
                clickCount++;
                CompletedClicks = clickCount;
                ClickExecuted?.Invoke(this, clickCount);

                if (config.RepeatMode == RepeatMode.Count && clickCount >= config.RepeatCount)
                {
                    break;
                }

                var elapsed = stopwatch.Elapsed - iterationStart;
                var remaining = interval - elapsed;
                if (remaining > TimeSpan.Zero)
                {
                    await _delayAsync(remaining, ct).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on StopAsync / Dispose
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, ex.Message);
        }
        finally
        {
            await _stateGate.WaitAsync().ConfigureAwait(false);
            try
            {
                _cts?.Dispose();
                _cts = null;
                _runTask = null;
                if (IsRunning)
                {
                    IsRunning = false;
                    RunningChanged?.Invoke(this, false);
                }
            }
            finally
            {
                _stateGate.Release();
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _cts?.Cancel();
            _runTask?.Wait(TimeSpan.FromSeconds(1));
        }
        catch
        {
            // Ignore shutdown wait errors during dispose
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            _runTask = null;
            _stateGate.Dispose();
        }
    }
}

