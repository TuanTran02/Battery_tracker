using System;

namespace BatteryTracker.Core.Ui;

/// <summary>
/// Computes the overlay's top-left so it sits in the bottom-left of the work area
/// with a margin, clamped to stay fully inside the work area. Uses primitive
/// doubles so Core needs no WPF reference.
/// </summary>
public static class OverlayPositioner
{
    public static (double X, double Y) Compute(
        double workLeft, double workTop, double workWidth, double workHeight,
        double overlayWidth, double overlayHeight, int margin)
    {
        double x = workLeft + margin;
        double y = workTop + workHeight - overlayHeight - margin;

        x = Clamp(x, workLeft, workLeft + workWidth - overlayWidth);
        y = Clamp(y, workTop, workTop + workHeight - overlayHeight);
        return (x, y);
    }

    private static double Clamp(double value, double min, double max)
    {
        // When the overlay is larger than the work area, max < min; pin to min (the edge).
        if (max < min) return min;
        return Math.Max(min, Math.Min(value, max));
    }
}
