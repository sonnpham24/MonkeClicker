using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using AutoClick.Core.Abstractions;
using AutoClick.Core.Models;
using AutoClick.Core.Services;

namespace AutoClick.App.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly AutoClickEngine _engine;
    private readonly IHotkeyService _hotkeyService;
    private readonly Func<ScreenPoint?>? _pickScreenPosition;
    private readonly Action<Action> _dispatchToUi;

    private RateMode _rateMode = RateMode.Cps;
    private string _cpsText = "10";
    private string _intervalMsText = "100";
    private ClickType _clickType = ClickType.Single;
    private RepeatMode _repeatMode = RepeatMode.Infinite;
    private string _repeatCountText = "100";
    private PositionMode _positionMode = PositionMode.CurrentCursor;
    private string _fixedXText = "0";
    private string _fixedYText = "0";
    private bool _alwaysOnTop;
    private HotkeyBinding _currentHotkey = HotkeyBinding.Default;
    private bool _isCapturingHotkey;
    private string? _hotkeyErrorMessage;
    private bool _isRunning;
    private long _completedClicks;
    private string? _validationMessage;
    private bool _disposed;

    public MainViewModel(
        AutoClickEngine engine,
        IHotkeyService hotkeyService,
        Func<ScreenPoint?>? pickScreenPosition = null,
        Action<Action>? dispatchToUi = null)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _hotkeyService = hotkeyService ?? throw new ArgumentNullException(nameof(hotkeyService));
        _pickScreenPosition = pickScreenPosition;
        _dispatchToUi = dispatchToUi ?? DefaultDispatchToUi;

        StartStopCommand = new AsyncRelayCommand(StartStopAsync, () => !IsCapturingHotkey);
        PickLocationCommand = new RelayCommand(PickLocation, () => CanEditSettings);
        BeginHotkeyCaptureCommand = new RelayCommand(BeginHotkeyCapture, () => !IsRunning);

        _engine.RunningChanged += OnEngineRunningChanged;
        _engine.ClickExecuted += OnEngineClickExecuted;
        _engine.ErrorOccurred += OnEngineErrorOccurred;
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public AsyncRelayCommand StartStopCommand { get; }
    public RelayCommand PickLocationCommand { get; }
    public RelayCommand BeginHotkeyCaptureCommand { get; }

    public RateMode RateMode
    {
        get => _rateMode;
        set
        {
            if (_rateMode == value) return;
            SyncRateBeforeSwitch(value);
            _rateMode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCpsMode));
            OnPropertyChanged(nameof(IsIntervalMode));
            OnPropertyChanged(nameof(RateSummaryText));
            ClearValidation();
        }
    }

    public bool IsCpsMode
    {
        get => _rateMode == RateMode.Cps;
        set { if (value) RateMode = RateMode.Cps; }
    }

    public bool IsIntervalMode
    {
        get => _rateMode == RateMode.IntervalMs;
        set { if (value) RateMode = RateMode.IntervalMs; }
    }

    public string CpsText
    {
        get => _cpsText;
        set
        {
            if (_cpsText == value) return;
            _cpsText = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RateSummaryText));
            ClearValidation();
        }
    }

    public string IntervalMsText
    {
        get => _intervalMsText;
        set
        {
            if (_intervalMsText == value) return;
            _intervalMsText = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RateSummaryText));
            ClearValidation();
        }
    }

    public string RateSummaryText
    {
        get
        {
            if (_rateMode == RateMode.Cps)
            {
                return TryParseDouble(_cpsText, out var cps) && ClickRateConverter.TryCpsToIntervalMs(cps, out var ms)
                    ? $"≈ {ms} ms between clicks"
                    : $"Valid range: {ClickRateConverter.MinCps:0.##}–{ClickRateConverter.MaxCps:0.##} CPS";
            }

            return int.TryParse(_intervalMsText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var interval)
                && interval >= ClickRateConverter.MinIntervalMs
                && interval <= ClickRateConverter.MaxIntervalMs
                ? $"≈ {ClickRateConverter.IntervalMsToCps(interval):0.##} clicks/sec"
                : $"Valid range: {ClickRateConverter.MinIntervalMs}–{ClickRateConverter.MaxIntervalMs:N0} ms";
        }
    }

    public ClickType ClickType
    {
        get => _clickType;
        set
        {
            if (_clickType == value) return;
            _clickType = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSingleClick));
            OnPropertyChanged(nameof(IsDoubleClick));
        }
    }

    public bool IsSingleClick
    {
        get => _clickType == ClickType.Single;
        set { if (value) ClickType = ClickType.Single; }
    }

    public bool IsDoubleClick
    {
        get => _clickType == ClickType.Double;
        set { if (value) ClickType = ClickType.Double; }
    }

    public RepeatMode RepeatMode
    {
        get => _repeatMode;
        set
        {
            if (_repeatMode == value) return;
            _repeatMode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsInfiniteRepeat));
            OnPropertyChanged(nameof(IsCountRepeat));
            ClearValidation();
        }
    }

    public bool IsInfiniteRepeat
    {
        get => _repeatMode == RepeatMode.Infinite;
        set { if (value) RepeatMode = RepeatMode.Infinite; }
    }

    public bool IsCountRepeat
    {
        get => _repeatMode == RepeatMode.Count;
        set { if (value) RepeatMode = RepeatMode.Count; }
    }

    public string RepeatCountText
    {
        get => _repeatCountText;
        set
        {
            if (_repeatCountText == value) return;
            _repeatCountText = value;
            OnPropertyChanged();
            ClearValidation();
        }
    }

    public PositionMode PositionMode
    {
        get => _positionMode;
        set
        {
            if (_positionMode == value) return;
            _positionMode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCurrentCursor));
            OnPropertyChanged(nameof(IsFixedPosition));
            ClearValidation();
        }
    }

    public bool IsCurrentCursor
    {
        get => _positionMode == PositionMode.CurrentCursor;
        set { if (value) PositionMode = PositionMode.CurrentCursor; }
    }

    public bool IsFixedPosition
    {
        get => _positionMode == PositionMode.Fixed;
        set { if (value) PositionMode = PositionMode.Fixed; }
    }

    public string FixedXText
    {
        get => _fixedXText;
        set
        {
            if (_fixedXText == value) return;
            _fixedXText = value;
            OnPropertyChanged();
            ClearValidation();
        }
    }

    public string FixedYText
    {
        get => _fixedYText;
        set
        {
            if (_fixedYText == value) return;
            _fixedYText = value;
            OnPropertyChanged();
            ClearValidation();
        }
    }

    public bool AlwaysOnTop
    {
        get => _alwaysOnTop;
        set
        {
            if (_alwaysOnTop == value) return;
            _alwaysOnTop = value;
            OnPropertyChanged();
        }
    }

    public HotkeyBinding CurrentHotkey => _currentHotkey;

    public string HotkeyDisplay => _isCapturingHotkey ? "Press key… (Esc)" : _currentHotkey.DisplayText;

    public bool IsCapturingHotkey
    {
        get => _isCapturingHotkey;
        private set
        {
            if (_isCapturingHotkey == value) return;
            _isCapturingHotkey = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HotkeyDisplay));
            OnPropertyChanged(nameof(CanEditSettings));
            StartStopCommand.RaiseCanExecuteChanged();
            PickLocationCommand.RaiseCanExecuteChanged();
        }
    }

    public string? HotkeyErrorMessage
    {
        get => _hotkeyErrorMessage;
        private set
        {
            if (_hotkeyErrorMessage == value) return;
            _hotkeyErrorMessage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasHotkeyError));
        }
    }

    public bool HasHotkeyError => !string.IsNullOrEmpty(_hotkeyErrorMessage);

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (_isRunning == value) return;
            _isRunning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanEditSettings));
            OnPropertyChanged(nameof(StatusLabel));
            OnPropertyChanged(nameof(StartStopButtonText));
            PickLocationCommand.RaiseCanExecuteChanged();
            BeginHotkeyCaptureCommand.RaiseCanExecuteChanged();
        }
    }

    public bool CanEditSettings => !IsRunning && !IsCapturingHotkey;

    public string StatusLabel => IsRunning ? "RUNNING" : "IDLE";

    public string StartStopButtonText => IsRunning
        ? $"Stop ({_currentHotkey.DisplayText})"
        : $"Start ({_currentHotkey.DisplayText})";

    public long CompletedClicks
    {
        get => _completedClicks;
        private set
        {
            if (_completedClicks == value) return;
            _completedClicks = value;
            OnPropertyChanged();
        }
    }

    public string? ValidationMessage
    {
        get => _validationMessage;
        private set
        {
            if (_validationMessage == value) return;
            _validationMessage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasValidationError));
        }
    }

    public bool HasValidationError => !string.IsNullOrEmpty(_validationMessage);

    public void InitializeHotkey()
    {
        RegisterHotkeyWithFallback(_currentHotkey);
    }

    public void BeginHotkeyCapture()
    {
        if (IsRunning || IsCapturingHotkey)
        {
            return;
        }

        HotkeyErrorMessage = null;
        _hotkeyService.Unregister();
        IsCapturingHotkey = true;
    }

    public void CancelHotkeyCapture()
    {
        if (!IsCapturingHotkey)
        {
            return;
        }

        IsCapturingHotkey = false;
        RegisterHotkeyWithFallback(_currentHotkey);
    }

    /// <summary>
    /// Processes a pressed key while capturing a new global hotkey.
    /// Returns true when capture completes (confirmed, cancelled, or rejected).
    /// </summary>
    public bool TryCaptureHotkey(Key key, ModifierKeys modifiers)
    {
        if (!IsCapturingHotkey)
        {
            return false;
        }

        if (key == Key.Escape)
        {
            CancelHotkeyCapture();
            return true;
        }

        if (!HotkeyKeyMapper.TryFromWpfKey(key, modifiers, out var candidate) || candidate is null)
        {
            // Ignore bare modifier press while user is holding Ctrl/Alt/Shift before pressing the main key
            return false;
        }

        IsCapturingHotkey = false;
        if (_hotkeyService.Register(candidate))
        {
            _currentHotkey = candidate;
            HotkeyErrorMessage = null;
            OnPropertyChanged(nameof(CurrentHotkey));
            OnPropertyChanged(nameof(HotkeyDisplay));
            OnPropertyChanged(nameof(StartStopButtonText));
        }
        else
        {
            RegisterHotkeyWithFallback(_currentHotkey);
            HotkeyErrorMessage = $"Hotkey '{candidate.DisplayText}' is unavailable or already in use.";
        }

        return true;
    }

    public void PickLocation()
    {
        if (!CanEditSettings || _pickScreenPosition is null)
        {
            return;
        }

        var point = _pickScreenPosition();
        if (point is { } picked)
        {
            PositionMode = PositionMode.Fixed;
            FixedXText = picked.X.ToString(CultureInfo.InvariantCulture);
            FixedYText = picked.Y.ToString(CultureInfo.InvariantCulture);
            ClearValidation();
        }
    }

    public async Task StartStopAsync()
    {
        if (IsCapturingHotkey)
        {
            return;
        }

        if (IsRunning)
        {
            await _engine.StopAsync().ConfigureAwait(false);
            return;
        }

        if (!TryBuildConfig(out var config, out var error) || config is null)
        {
            ValidationMessage = error;
            return;
        }

        ValidationMessage = null;
        CompletedClicks = 0;
        await _engine.StartAsync(config).ConfigureAwait(false);
    }

    public bool TryBuildConfig(out ClickConfig? config, out string? errorMessage)
    {
        double cps = 10.0;
        int intervalMs = 100;

        if (_rateMode == RateMode.Cps)
        {
            if (!TryParseDouble(_cpsText, out cps))
            {
                config = null;
                errorMessage = "Enter a valid number for CPS.";
                return false;
            }
        }
        else
        {
            if (!int.TryParse(_intervalMsText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out intervalMs))
            {
                config = null;
                errorMessage = "Enter a whole number for Interval (ms).";
                return false;
            }
        }

        int repeatCount = 100;
        if (_repeatMode == RepeatMode.Count &&
            !int.TryParse(_repeatCountText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out repeatCount))
        {
            config = null;
            errorMessage = "Enter a whole number for repeat count.";
            return false;
        }

        int x = 0, y = 0;
        if (_positionMode == PositionMode.Fixed)
        {
            if (!int.TryParse(_fixedXText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out x) ||
                !int.TryParse(_fixedYText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
            {
                config = null;
                errorMessage = "Enter valid integer coordinates for X and Y.";
                return false;
            }
        }

        var candidate = new ClickConfig
        {
            RateMode = _rateMode,
            Cps = cps,
            IntervalMs = intervalMs,
            ClickType = _clickType,
            RepeatMode = _repeatMode,
            RepeatCount = repeatCount,
            PositionMode = _positionMode,
            FixedPosition = new ScreenPoint(x, y)
        };

        var validation = ClickRateConverter.Validate(candidate);
        if (!validation.IsValid)
        {
            config = null;
            errorMessage = validation.ErrorMessage;
            return false;
        }

        config = candidate;
        errorMessage = null;
        return true;
    }

    private void SyncRateBeforeSwitch(RateMode nextMode)
    {
        if (nextMode == RateMode.IntervalMs && _rateMode == RateMode.Cps)
        {
            if (TryParseDouble(_cpsText, out var cps) && ClickRateConverter.TryCpsToIntervalMs(cps, out var ms))
            {
                _intervalMsText = ms.ToString(CultureInfo.InvariantCulture);
                OnPropertyChanged(nameof(IntervalMsText));
            }
        }
        else if (nextMode == RateMode.Cps && _rateMode == RateMode.IntervalMs)
        {
            if (int.TryParse(_intervalMsText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ms) &&
                ms >= ClickRateConverter.MinIntervalMs && ms <= ClickRateConverter.MaxIntervalMs)
            {
                _cpsText = ClickRateConverter.IntervalMsToCps(ms).ToString("0.##", CultureInfo.InvariantCulture);
                OnPropertyChanged(nameof(CpsText));
            }
        }
    }

    private void RegisterHotkeyWithFallback(HotkeyBinding binding)
    {
        if (_hotkeyService.Register(binding))
        {
            HotkeyErrorMessage = null;
        }
        else
        {
            HotkeyErrorMessage = $"Could not register global hotkey '{binding.DisplayText}'.";
        }
    }

    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        _dispatchToUi(async () => await StartStopAsync());
    }

    private void OnEngineRunningChanged(object? sender, bool running)
    {
        _dispatchToUi(() => IsRunning = running);
    }

    private void OnEngineClickExecuted(object? sender, long count)
    {
        _dispatchToUi(() => CompletedClicks = count);
    }

    private void OnEngineErrorOccurred(object? sender, string message)
    {
        _dispatchToUi(() => ValidationMessage = message);
    }

    private void ClearValidation()
    {
        if (!string.IsNullOrEmpty(_validationMessage))
        {
            ValidationMessage = null;
        }
    }

    private static bool TryParseDouble(string text, out double value)
    {
        var normalized = (text ?? string.Empty).Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static void DefaultDispatchToUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            dispatcher.BeginInvoke(action);
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _engine.RunningChanged -= OnEngineRunningChanged;
        _engine.ClickExecuted -= OnEngineClickExecuted;
        _engine.ErrorOccurred -= OnEngineErrorOccurred;
        _hotkeyService.HotkeyPressed -= OnHotkeyPressed;
        _hotkeyService.Dispose();
        _engine.Dispose();
    }
}

