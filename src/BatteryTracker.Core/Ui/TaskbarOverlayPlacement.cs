namespace BatteryTracker.Core.Ui;

/// <summary>Where the battery chip should sit, given the per-monitor fullscreen state.</summary>
public enum OverlaySlot
{
    /// <summary>Do not show (both monitors busy, or the only monitor is busy).</summary>
    Hidden,
    /// <summary>Left corner of the primary monitor's taskbar.</summary>
    PrimaryLeft,
    /// <summary>Right corner of the secondary monitor's taskbar (clear of the clock).</summary>
    SecondaryRight,
}

/// <summary>
/// Pure placement logic for the taskbar overlay. The chip lives in the primary taskbar's
/// left corner, and jumps to the secondary taskbar's right corner only when the primary
/// monitor goes fullscreen; it hides when every available monitor is fullscreen.
/// </summary>
public static class TaskbarOverlayPlacement
{
    public static OverlaySlot DecideSlot(bool primaryFullscreen, bool secondaryFullscreen, bool secondaryExists)
    {
        if (!primaryFullscreen) return OverlaySlot.PrimaryLeft;          // (No,No) and (No,Yes)
        if (secondaryExists && !secondaryFullscreen) return OverlaySlot.SecondaryRight;
        return OverlaySlot.Hidden;                                        // both fullscreen, or nowhere to move
    }

    /// <summary>
    /// Top-left for a chip of <paramref name="chipWidth"/>×<paramref name="chipHeight"/> inside the
    /// taskbar rectangle, vertically centred. Left-aligned sits <paramref name="sideMargin"/> from the
    /// left edge; right-aligned sits against the right edge after reserving <paramref name="reserveRight"/>
    /// for the clock. The X is clamped to keep the chip within the taskbar.
    /// </summary>
    public static (double X, double Y) PositionInTaskbar(
        double tbLeft, double tbTop, double tbWidth, double tbHeight,
        double chipWidth, double chipHeight, int sideMargin, double reserveRight, bool rightAligned)
    {
        double y = tbTop + (tbHeight - chipHeight) / 2;
        double x = rightAligned
            ? tbLeft + tbWidth - reserveRight - chipWidth - sideMargin
            : tbLeft + sideMargin;

        double maxX = tbLeft + tbWidth - chipWidth;
        if (x > maxX) x = maxX;
        if (x < tbLeft) x = tbLeft;
        return (x, y);
    }
}
