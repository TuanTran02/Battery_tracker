using System;
using System.Collections.Generic;
using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Model;
using Xunit;

namespace BatteryTracker.Tests;

public class PollerTests
{
    private static BatterySample Sample(string id)
        => new(id, id, DeviceCategory.Mouse, 50, null, DateTimeOffset.UnixEpoch, "fake");

    private sealed class FakeReader : IBatteryReader
    {
        private readonly IReadOnlyList<BatterySample> _samples;
        public FakeReader(string source, IReadOnlyList<BatterySample> samples) { Source = source; _samples = samples; }
        public string Source { get; }
        public IReadOnlyList<BatterySample> Read() => _samples;
    }

    private sealed class ThrowingReader : IBatteryReader
    {
        public ThrowingReader(string source) { Source = source; }
        public string Source { get; }
        public IReadOnlyList<BatterySample> Read() => throw new InvalidOperationException("boom");
    }

    [Fact]
    public void Skips_throwing_reader_keeps_others()
    {
        var ok = new FakeReader("bt", new[] { Sample("a") });
        var bad = new ThrowingReader("dongle");
        var r = Poller.Collect(new IBatteryReader[] { ok, bad });
        Assert.Single(r);
        Assert.Equal("a", r[0].DeviceId);
    }

    [Fact]
    public void Dedupes_by_device_id()
    {
        var r = Poller.Collect(new IBatteryReader[]
        {
            new FakeReader("bt", new[] { Sample("a") }),
            new FakeReader("dongle", new[] { Sample("a") })
        });
        Assert.Single(r);
    }
}
