using AutoClick.Core.Models;

namespace AutoClick.Tests;

public sealed class ClickRateConverterTests
{
    [Theory]
    [InlineData(10.0, 100)]
    [InlineData(1.0, 1000)]
    [InlineData(100.0, 10)]
    [InlineData(0.5, 2000)]
    [InlineData(0.01, 100000)]
    [InlineData(3.0, 333)]
    public void TryCpsToIntervalMs_ValidValues_ReturnsExpectedMilliseconds(double cps, int expectedMs)
    {
        var ok = ClickRateConverter.TryCpsToIntervalMs(cps, out var intervalMs);

        Assert.True(ok);
        Assert.Equal(expectedMs, intervalMs);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(0.009)]
    [InlineData(100.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void TryCpsToIntervalMs_InvalidValues_ReturnsFalse(double cps)
    {
        var ok = ClickRateConverter.TryCpsToIntervalMs(cps, out _);

        Assert.False(ok);
    }

    [Theory]
    [InlineData(10, 100.0)]
    [InlineData(100, 10.0)]
    [InlineData(250, 4.0)]
    [InlineData(1000, 1.0)]
    public void IntervalMsToCps_ConvertsCleanly(int intervalMs, double expectedCps)
    {
        Assert.Equal(expectedCps, ClickRateConverter.IntervalMsToCps(intervalMs));
    }

    [Fact]
    public void Validate_CpsMode_ValidAndInvalid()
    {
        var valid = ClickRateConverter.Validate(new ClickConfig { RateMode = RateMode.Cps, Cps = 25 });
        Assert.True(valid.IsValid);
        Assert.Equal(40, valid.ResolvedIntervalMs);

        var invalid = ClickRateConverter.Validate(new ClickConfig { RateMode = RateMode.Cps, Cps = 150 });
        Assert.False(invalid.IsValid);
        Assert.NotNull(invalid.ErrorMessage);
    }

    [Fact]
    public void Validate_IntervalMode_EnforcesSafetyBounds()
    {
        Assert.False(ClickRateConverter.Validate(new ClickConfig { RateMode = RateMode.IntervalMs, IntervalMs = 9 }).IsValid);
        Assert.True(ClickRateConverter.Validate(new ClickConfig { RateMode = RateMode.IntervalMs, IntervalMs = 10 }).IsValid);
        Assert.True(ClickRateConverter.Validate(new ClickConfig { RateMode = RateMode.IntervalMs, IntervalMs = 3_600_000 }).IsValid);
        Assert.False(ClickRateConverter.Validate(new ClickConfig { RateMode = RateMode.IntervalMs, IntervalMs = 3_600_001 }).IsValid);
    }

    [Fact]
    public void Validate_RepeatMode_OnlyChecksCountWhenRepeatModeIsCount()
    {
        var infinite = ClickRateConverter.Validate(new ClickConfig
        {
            RepeatMode = RepeatMode.Infinite,
            RepeatCount = 0
        });
        Assert.True(infinite.IsValid);

        var zeroCount = ClickRateConverter.Validate(new ClickConfig
        {
            RepeatMode = RepeatMode.Count,
            RepeatCount = 0
        });
        Assert.False(zeroCount.IsValid);

        var positiveCount = ClickRateConverter.Validate(new ClickConfig
        {
            RepeatMode = RepeatMode.Count,
            RepeatCount = 1
        });
        Assert.True(positiveCount.IsValid);
    }
}

