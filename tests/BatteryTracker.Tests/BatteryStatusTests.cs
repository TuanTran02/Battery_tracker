using BatteryTracker.Core.Model;
using Xunit;

namespace BatteryTracker.Tests;

public class BatteryStatusTests
{
    [Theory]
    [InlineData(20, 20, BatteryState.Normal)] // at threshold = Normal
    [InlineData(19, 20, BatteryState.Low)]
    [InlineData(100, 20, BatteryState.Normal)]
    [InlineData(0, 20, BatteryState.Low)]
    public void Evaluate(int pct, int thr, BatteryState s)
        => Assert.Equal(s, BatteryStatus.Evaluate(pct, thr));
}
