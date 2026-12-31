using BatteryTracker.Core.Devices;
using Xunit;

namespace BatteryTracker.Tests;

public class X11ReportParserTests
{
    [Fact]
    public void Parses_battery_frame()
    {
        // 03 55 40 01 3A — index2=0x40 battery, index4=0x3A=58%
        Assert.True(X11ReportParser.TryParse(new byte[] { 0x03, 0x55, 0x40, 0x01, 0x3A }, out var pct));
        Assert.Equal(58, pct);
    }

    [Fact]
    public void Rejects_asleep_frame()
        => Assert.False(X11ReportParser.TryParse(new byte[] { 0x03, 0x55, 0x01, 0x00, 0x00 }, out _));

    [Fact]
    public void Rejects_wrong_report_id()
        => Assert.False(X11ReportParser.TryParse(new byte[] { 0x02, 0x55, 0x40, 0x01, 0x3A }, out _));

    [Theory]
    [InlineData(0x00)] // 0 invalid
    [InlineData(0x65)] // 101 out of range
    public void Rejects_out_of_range_percent(byte p)
        => Assert.False(X11ReportParser.TryParse(new byte[] { 0x03, 0x55, 0x40, 0x01, p }, out _));

    [Fact]
    public void Rejects_short_report()
        => Assert.False(X11ReportParser.TryParse(new byte[] { 0x03, 0x55, 0x40 }, out _));
}
