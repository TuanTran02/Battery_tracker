namespace BatteryTracker.Core.Ui;

/// <summary>A rectangle in physical screen pixels.</summary>
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
}

/// <summary>
/// The live display picture the overlay needs: the primary taskbar strip, the secondary
/// one (if any), and whether each monitor currently has a fullscreen window.
/// </summary>
public sealed record DisplayLayout(
    PixelRect PrimaryTaskbar,
    PixelRect? SecondaryTaskbar,
    bool SecondaryExists,
    bool PrimaryFullscreen,
    bool SecondaryFullscreen);
