using System;

namespace BatteryTracker.Core.Model;

/// <summary>A single battery reading for one connected device.</summary>
public record BatterySample(
    string DeviceId,
    string Name,
    DeviceCategory Category,
    int Percent,
    bool? Charging,
    DateTimeOffset LastUpdated,
    string Source);
