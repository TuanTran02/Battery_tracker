using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Model;
using Xunit;

namespace BatteryTracker.Tests;

public class DeviceClassifierTests
{
    [Theory]
    [InlineData("HAVIT M76", DeviceCategory.Speaker)]
    [InlineData("AULA-F75 5.0 KB", DeviceCategory.Keyboard)]
    [InlineData("L90", DeviceCategory.Headset)]
    [InlineData("Razer Viper V3 Pro", DeviceCategory.Mouse)]
    public void Classify_by_name(string name, DeviceCategory expected)
        => Assert.Equal(expected, DeviceClassifier.Classify(name, 0, 0));

    [Theory]
    [InlineData((ushort)0x01, (ushort)0x02, DeviceCategory.Mouse)]
    [InlineData((ushort)0x01, (ushort)0x06, DeviceCategory.Keyboard)]
    public void Classify_by_usage(ushort page, ushort usage, DeviceCategory expected)
        => Assert.Equal(expected, DeviceClassifier.Classify("2.4G Wireless Device", page, usage));
}
