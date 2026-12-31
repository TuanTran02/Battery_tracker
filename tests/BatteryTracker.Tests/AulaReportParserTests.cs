using BatteryTracker.Core.Devices;
using Xunit;

namespace BatteryTracker.Tests;

public class AulaReportParserTests
{
    [Fact]
    public void Parses_observed_full_charge()
    {
        var r = new byte[] { 0x06, 0x04, 0x02, 0x64, 0x64, 0x64, 0xA9, 0x53 };
        Assert.True(AulaReportParser.TryParse(r, out var p));
        Assert.Equal(100, p);
    }

    [Theory]
    [InlineData(new byte[] { 0x06, 0x04, 0x02, 0x32, 0x32, 0x32, 0, 0 }, true, 50)]
    [InlineData(new byte[] { 0x06, 0x04, 0x02, 0xFF, 0xFF, 0xFF, 0, 0 }, false, 0)] // junk / asleep
    [InlineData(new byte[] { 0x06, 0x04, 0x02, 0x00, 0x00, 0x00, 0, 0 }, false, 0)] // 0 = not linked
    [InlineData(new byte[] { 0x06 }, false, 0)]                                      // too short
    public void Rejects_out_of_range(byte[] r, bool ok, int exp)
    {
        Assert.Equal(ok, AulaReportParser.TryParse(r, out var p));
        if (ok) Assert.Equal(exp, p);
    }
}
