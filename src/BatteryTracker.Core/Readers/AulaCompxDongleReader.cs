using System;
using System.Collections.Generic;
using System.Linq;
using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Interop;
using BatteryTracker.Core.Model;

namespace BatteryTracker.Core.Readers;

/// <summary>
/// Reads battery for the AULA/Compx "BY" 2.4G keyboard receiver (VID 3554 /
/// PID FA09) via the vendor feature report on usage page FF04 (report id 6).
/// </summary>
public sealed class AulaCompxDongleReader : IBatteryReader
{
    private const ushort Vid = 0x3554;
    private const ushort Pid = 0xFA09;
    private const ushort VendorUsagePage = 0xFF04;
    private const byte ReportId = 0x06;
    private const string DeviceId = "3554:FA09";

    public string Source => "dongle:aula";

    public IReadOnlyList<BatterySample> Read()
    {
        var col = HidInterop.Enumerate()
            .FirstOrDefault(c => c.Vid == Vid && c.Pid == Pid && c.UsagePage == VendorUsagePage && c.FeatureLen > 0);
        if (col is null) return Array.Empty<BatterySample>();

        var feature = HidInterop.GetFeature(col.Path, ReportId, col.FeatureLen);
        if (feature is null || !AulaReportParser.TryParse(feature, out var percent))
            return Array.Empty<BatterySample>();

        return new[]
        {
            new BatterySample(DeviceId, "AULA F75", DeviceCategory.Keyboard, percent, null, DateTimeOffset.Now, Source)
        };
    }
}
