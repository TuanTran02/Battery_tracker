using System.Collections.Generic;

namespace BatteryTracker.Core.Config;

/// <summary>Per-device display overrides keyed by device id.</summary>
public record DeviceOverride(string? Name = null, string? Icon = null, bool Hidden = false);

/// <summary>User-configurable settings, persisted as JSON. Defaults match the spec.</summary>
public class Settings
{
    public int ThresholdPercent { get; set; } = 20;
    public int PollIntervalSeconds { get; set; } = 10;
    public int DonglePollIntervalSeconds { get; set; } = 10;
    public bool AutoStart { get; set; } = true;
    public int OverlayMargin { get; set; } = 6;
    public Dictionary<string, DeviceOverride> Overrides { get; set; } = new();
}
