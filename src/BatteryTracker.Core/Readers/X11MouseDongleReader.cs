using System;
using System.Collections.Generic;
using System.Linq;
using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Interop;
using BatteryTracker.Core.Model;

namespace BatteryTracker.Core.Readers;

/// <summary>
/// Reads battery for the Attack Shark X11 mouse (2.4G receiver VID 1D57 / PID FA60).
/// The receiver pushes battery as an unsolicited input report (05-byte frame
/// <c>03 xx 40 xx PP</c>) on vendor usage page 0x000A, not as a feature report, so we
/// wait briefly for a frame. The last good level is cached so an occasional missed
/// frame (the mouse sends one only every few seconds) does not blink the device off.
/// </summary>
public sealed class X11MouseDongleReader : IBatteryReader
{
    private const ushort Vid = 0x1D57;
    private const ushort Pid = 0xFA60;
    private const ushort VendorUsagePage = 0x000A;
    private const string DeviceId = "1D57:FA60";

    private int _lastPercent; // 0 = no reading yet

    public string Source => "dongle:x11";

    public IReadOnlyList<BatterySample> Read()
    {
        var col = HidInterop.Enumerate()
            .FirstOrDefault(c => c.Vid == Vid && c.Pid == Pid && c.UsagePage == VendorUsagePage && c.InputLen > 0);
        if (col is null)
        {
            _lastPercent = 0; // receiver unplugged → device gone
            return Array.Empty<BatterySample>();
        }

        for (int attempt = 0; attempt < 2; attempt++)
        {
            var report = HidInterop.ReadInput(col.Path, col.InputLen, 2000);
            if (report is not null && X11ReportParser.TryParse(report, out var pct))
            {
                _lastPercent = pct;
                break;
            }
        }

        if (_lastPercent <= 0) return Array.Empty<BatterySample>(); // connected but no level yet (asleep)

        return new[]
        {
            new BatterySample(DeviceId, "Attack Shark X11", DeviceCategory.Mouse, _lastPercent, null, DateTimeOffset.Now, Source)
        };
    }
}
