namespace AutoClick.Core.Models;

public enum RateMode
{
    Cps,
    IntervalMs
}

public enum ClickType
{
    Single,
    Double
}

public enum RepeatMode
{
    Infinite,
    Count
}

public enum PositionMode
{
    CurrentCursor,
    Fixed
}

public readonly record struct ScreenPoint(int X, int Y);

public sealed record ClickConfig
{
    public RateMode RateMode { get; init; } = RateMode.Cps;
    public double Cps { get; init; } = 10.0;
    public int IntervalMs { get; init; } = 100;
    public ClickType ClickType { get; init; } = ClickType.Single;
    public RepeatMode RepeatMode { get; init; } = RepeatMode.Infinite;
    public int RepeatCount { get; init; } = 100;
    public PositionMode PositionMode { get; init; } = PositionMode.CurrentCursor;
    public ScreenPoint FixedPosition { get; init; } = new(0, 0);
}

public readonly record struct ConfigValidationResult(bool IsValid, string? ErrorMessage, int ResolvedIntervalMs)
{
    public static ConfigValidationResult Success(int intervalMs) => new(true, null, intervalMs);
    public static ConfigValidationResult Failure(string errorMessage) => new(false, errorMessage, 0);
}

public static class ClickRateConverter
{
    public const int MinIntervalMs = 10;
    public const int MaxIntervalMs = 3_600_000;
    public const double MinCps = 0.01;
    public const double MaxCps = 100.0;

    /// <summary>
    /// Converts clicks-per-second to an integer interval in milliseconds within safe OS bounds.
    /// </summary>
    public static bool TryCpsToIntervalMs(double cps, out int intervalMs)
    {
        if (double.IsNaN(cps) || double.IsInfinity(cps) || cps < MinCps || cps > MaxCps)
        {
            intervalMs = 0;
            return false;
        }

        var rawMs = (int)Math.Round(1000.0 / cps, MidpointRounding.AwayFromZero);
        intervalMs = Math.Clamp(rawMs, MinIntervalMs, MaxIntervalMs);
        return true;
    }

    /// <summary>
    /// Converts an interval in milliseconds to clicks-per-second rounded to two decimals.
    /// </summary>
    public static double IntervalMsToCps(int intervalMs)
    {
        var clamped = Math.Clamp(intervalMs, MinIntervalMs, MaxIntervalMs);
        return Math.Round(1000.0 / clamped, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Validates all fields of a <see cref="ClickConfig"/> and resolves the click interval in milliseconds.
    /// </summary>
    public static ConfigValidationResult Validate(ClickConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        int resolvedIntervalMs;
        if (config.RateMode == RateMode.Cps)
        {
            if (!TryCpsToIntervalMs(config.Cps, out resolvedIntervalMs))
            {
                return ConfigValidationResult.Failure($"CPS must be between {MinCps:0.##} and {MaxCps:0.##}.");
            }
        }
        else
        {
            if (config.IntervalMs < MinIntervalMs || config.IntervalMs > MaxIntervalMs)
            {
                return ConfigValidationResult.Failure($"Interval must be between {MinIntervalMs} ms and {MaxIntervalMs:N0} ms.");
            }
            resolvedIntervalMs = config.IntervalMs;
        }

        if (config.RepeatMode == RepeatMode.Count && config.RepeatCount < 1)
        {
            return ConfigValidationResult.Failure("Repeat count must be at least 1.");
        }

        return ConfigValidationResult.Success(resolvedIntervalMs);
    }
}

