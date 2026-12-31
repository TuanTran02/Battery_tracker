using BatteryTracker.Core.Ui;
using Xunit;

namespace BatteryTracker.Tests;

public class OverlayPositionerTests
{
    [Fact]
    public void Bottom_left_with_margin()
    {
        var (x, y) = OverlayPositioner.Compute(0, 0, 1920, 1040, 200, 36, 6);
        Assert.Equal(6, x);
        Assert.Equal(1040 - 36 - 6, y);
    }

    [Fact]
    public void Clamps_when_overlay_bigger_than_workarea()
    {
        var (x, y) = OverlayPositioner.Compute(0, 0, 100, 50, 200, 80, 6);
        Assert.True(x >= 0 && y >= 0);
    }

    [Fact]
    public void Respects_nonzero_work_area_origin()
    {
        var (x, y) = OverlayPositioner.Compute(100, 50, 800, 600, 200, 36, 6);
        Assert.Equal(106, x);
        Assert.Equal(50 + 600 - 36 - 6, y);
    }
}
