using System.Collections.Generic;
using BatteryTracker.Core.Readers;
using Xunit;

namespace BatteryTracker.Tests;

public class BluetoothConnectionFilterTests
{
    private const string M76 = @"BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_LOCALMFG&000A\7&1EBA8F7&0&F44EFD5E2202_C00000000";
    private const string AulaBle = @"BTHLE\DEV_FE1E49E9C317\7&18A0F25F&0&FE1E49E9C317";

    [Fact]
    public void Extracts_classic_mac()
    {
        Assert.True(BluetoothPropertyReader.TryExtractMac(M76, out var mac));
        Assert.Equal(0xF44EFD5E2202UL, mac);
    }

    [Fact]
    public void Classic_device_hidden_when_not_in_connected_set()
        => Assert.False(BluetoothPropertyReader.IsConnected(M76, arrival: 100, removal: 0, new HashSet<ulong>()));

    [Fact]
    public void Classic_device_shown_when_connected()
        => Assert.True(BluetoothPropertyReader.IsConnected(M76, arrival: 0, removal: 0, new HashSet<ulong> { 0xF44EFD5E2202UL }));

    [Fact]
    public void Ble_device_falls_back_to_timestamps()
    {
        var none = new HashSet<ulong>();
        Assert.True(BluetoothPropertyReader.IsConnected(AulaBle, arrival: 100, removal: 0, none));   // arrived, not removed
        Assert.False(BluetoothPropertyReader.IsConnected(AulaBle, arrival: 50, removal: 100, none)); // removed after arrival
    }
}
