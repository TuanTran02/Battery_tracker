namespace BatteryTracker.Core.Model;

/// <summary>Display state derived from battery percent vs the low threshold.</summary>
public enum BatteryState
{
    /// <summary>At or above the threshold — shown green.</summary>
    Normal,

    /// <summary>Below the threshold — shown red.</summary>
    Low
}
