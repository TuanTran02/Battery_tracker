using BatteryTracker.Core.Ui;
using Xunit;

namespace BatteryTracker.Tests;

public class TaskbarOverlayPlacementTests
{
    // --- DecideSlot: which taskbar (or hidden) per the per-monitor fullscreen state ---

    [Theory]
    [InlineData(false, false, true, OverlaySlot.PrimaryLeft)]   // nothing fullscreen -> primary left
    [InlineData(false, true, true, OverlaySlot.PrimaryLeft)]    // only secondary fullscreen -> stay primary
    [InlineData(true, false, true, OverlaySlot.SecondaryRight)] // primary fullscreen, secondary free -> jump to secondary
    [InlineData(true, true, true, OverlaySlot.Hidden)]          // both fullscreen -> hide
    [InlineData(true, false, false, OverlaySlot.Hidden)]        // primary fullscreen, no secondary -> hide
    [InlineData(false, false, false, OverlaySlot.PrimaryLeft)]  // single monitor, free -> primary left
    public void DecideSlot_maps_state_to_slot(bool primaryFs, bool secondaryFs, bool secondaryExists, OverlaySlot expected)
        => Assert.Equal(expected, TaskbarOverlayPlacement.DecideSlot(primaryFs, secondaryFs, secondaryExists));

    // --- PositionInTaskbar: top-left inside the 48px taskbar strip ---

    [Fact]
    public void Left_aligned_sits_at_left_margin_and_vertically_centered()
    {
        var (x, y) = TaskbarOverlayPlacement.PositionInTaskbar(
            tbLeft: 0, tbTop: 1032, tbWidth: 1920, tbHeight: 48,
            chipWidth: 120, chipHeight: 30, sideMargin: 6, reserveRight: 150, rightAligned: false);
        Assert.Equal(6, x);
        Assert.Equal(1041, y); // 1032 + (48-30)/2
    }

    [Fact]
    public void Right_aligned_leaves_room_for_the_clock()
    {
        var (x, y) = TaskbarOverlayPlacement.PositionInTaskbar(
            tbLeft: 0, tbTop: 1032, tbWidth: 1920, tbHeight: 48,
            chipWidth: 120, chipHeight: 30, sideMargin: 6, reserveRight: 150, rightAligned: true);
        Assert.Equal(1644, x); // 0 + 1920 - 150 - 120 - 6
        Assert.Equal(1041, y);
    }

    [Fact]
    public void Right_aligned_on_a_secondary_taskbar_at_negative_x()
    {
        var (x, _) = TaskbarOverlayPlacement.PositionInTaskbar(
            tbLeft: -1920, tbTop: 1032, tbWidth: 1920, tbHeight: 48,
            chipWidth: 120, chipHeight: 30, sideMargin: 6, reserveRight: 150, rightAligned: true);
        Assert.Equal(-276, x); // -1920 + 1920 - 150 - 120 - 6
    }

    [Fact]
    public void Chip_wider_than_the_taskbar_is_pinned_to_the_left_edge()
    {
        var (x, _) = TaskbarOverlayPlacement.PositionInTaskbar(
            tbLeft: 0, tbTop: 1032, tbWidth: 100, tbHeight: 48,
            chipWidth: 500, chipHeight: 30, sideMargin: 6, reserveRight: 150, rightAligned: true);
        Assert.Equal(0, x);
    }
}
