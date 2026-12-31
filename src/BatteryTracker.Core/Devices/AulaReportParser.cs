using System;

namespace BatteryTracker.Core.Devices;

/// <summary>
/// Parses the AULA/Compx "BY" keyboard receiver battery feature report
/// (VID 3554 / PID FA09, usage page FF04, report id 0x06, 8 bytes).
/// Observed full-charge frame: 06 04 02 64 64 64 A9 53 (0x64 = 100%).
/// The battery percent is byte index 3; values outside 1..100 (e.g. 0x00 when
/// the keyboard is not linked, 0xFF when asleep/garbage) are rejected.
/// </summary>
public static class AulaReportParser
{
    private const byte ExpectedReportId = 0x06;
    private const int BatteryIndex = 3;

    public static bool TryParse(ReadOnlySpan<byte> report, out int percent)
    {
        percent = 0;
        if (report.Length <= BatteryIndex) return false;
        if (report[0] != ExpectedReportId) return false;

        int value = report[BatteryIndex];
        if (value < 1 || value > 100) return false;

        percent = value;
        return true;
    }
}
