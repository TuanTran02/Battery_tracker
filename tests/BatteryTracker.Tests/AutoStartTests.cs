using BatteryTracker.Core.Startup;
using Xunit;

namespace BatteryTracker.Tests;

public class AutoStartTests
{
    [Fact]
    public void Enable_then_disable_roundtrips()
    {
        const string value = "BatteryTracker.Test";
        try
        {
            AutoStart.Enable(value, @"C:\nonexistent\bt.exe");
            Assert.True(AutoStart.IsEnabled(value));
        }
        finally
        {
            AutoStart.Disable(value);
        }
        Assert.False(AutoStart.IsEnabled(value));
    }
}
