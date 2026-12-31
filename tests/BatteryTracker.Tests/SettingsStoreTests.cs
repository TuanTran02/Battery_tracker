using System;
using System.IO;
using BatteryTracker.Core.Config;
using Xunit;

namespace BatteryTracker.Tests;

public class SettingsStoreTests
{
    [Fact]
    public void Missing_file_returns_defaults()
    {
        var s = SettingsStore.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json"));
        Assert.Equal(20, s.ThresholdPercent);
        Assert.Equal(10, s.PollIntervalSeconds);
        Assert.True(s.AutoStart);
    }

    [Fact]
    public void Corrupt_file_returns_defaults()
    {
        var p = Path.GetTempFileName();
        File.WriteAllText(p, "{ not json ");
        try
        {
            Assert.Equal(20, SettingsStore.Load(p).ThresholdPercent);
        }
        finally { File.Delete(p); }
    }

    [Fact]
    public void Roundtrips()
    {
        var p = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            SettingsStore.Save(p, new Settings { ThresholdPercent = 15 });
            Assert.Equal(15, SettingsStore.Load(p).ThresholdPercent);
        }
        finally { File.Delete(p); }
    }
}
