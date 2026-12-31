using System;

namespace BatteryTracker.Core.Devices;

/// <summary>
/// Parses the Attack Shark X11 receiver's 5-byte input report. The battery frame is
/// <c>03 xx 40 xx PP</c>: byte 0 = report id 0x03, byte 2 = 0x40 marks a battery frame,
/// byte 4 = percent (1..100). Any other byte-2 value (e.g. 0x01 = asleep) is not a battery frame.
/// </summary>
public static class X11ReportParser
{
    public static bool TryParse(ReadOnlySpan<byte> report, out int percent)
    {
        percent = 0;
        if (report.Length < 5) return false;
        if (report[0] != 0x03 || report[2] != 0x40) return false;

        int p = report[4];
        if (p < 1 || p > 100) return false;
        percent = p;
        return true;
    }
}
