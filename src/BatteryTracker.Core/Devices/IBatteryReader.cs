using System.Collections.Generic;
using BatteryTracker.Core.Model;

namespace BatteryTracker.Core.Devices;

/// <summary>A driver that reads battery for one family/transport of devices.</summary>
public interface IBatteryReader
{
    /// <summary>Stable identifier of the reader, e.g. "bluetooth" or "dongle:aula".</summary>
    string Source { get; }

    /// <summary>Returns a sample per currently-readable device; empty when none.</summary>
    IReadOnlyList<BatterySample> Read();
}
