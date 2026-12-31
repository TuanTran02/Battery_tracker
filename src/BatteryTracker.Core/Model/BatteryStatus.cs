namespace BatteryTracker.Core.Model;

/// <summary>Decides the <see cref="BatteryState"/> for a percent and threshold.</summary>
public static class BatteryStatus
{
    /// <summary>Low when <paramref name="percent"/> is strictly below
    /// <paramref name="thresholdPercent"/>, otherwise Normal.</summary>
    public static BatteryState Evaluate(int percent, int thresholdPercent)
        => percent < thresholdPercent ? BatteryState.Low : BatteryState.Normal;
}
