using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace BatteryTracker.Core.Ui;

/// <summary>
/// Reads the live <see cref="DisplayLayout"/> from Win32: the primary/secondary monitors,
/// their taskbars, and which monitor each fullscreen window covers. Read-only.
/// </summary>
public static class DisplayProbe
{
    private const int MONITORINFOF_PRIMARY = 1;
    private const int DWMWA_CLOAKED = 14;
    private const int GWL_EXSTYLE = -20;
    // Styles that mark a window as an overlay/compositor layer, never the fullscreen content
    // the user is actually watching: tool window, never-activated, click-through.
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int OverlayExStyles = WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;

    public static DisplayLayout Query(IntPtr ownOverlay)
    {
        PixelRect? primaryMon = null, secondaryMon = null;
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr h, IntPtr hdc, ref RECT rect, IntPtr data) =>
        {
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (!GetMonitorInfo(h, ref mi)) return true;
            var r = Rect(mi.rcMonitor);
            if ((mi.dwFlags & MONITORINFOF_PRIMARY) != 0) primaryMon = r;
            else secondaryMon ??= r;
            return true;
        }, IntPtr.Zero);

        var primary = primaryMon ?? new PixelRect(0, 0, 1920, 1080);

        // Taskbars: real windows where present, else a synthesized bottom strip.
        PixelRect primaryTaskbar = TaskbarRect(FindWindow("Shell_TrayWnd", null)) ?? BottomStrip(primary);
        PixelRect? secondaryTaskbar = null;
        if (secondaryMon is { } sec)
            secondaryTaskbar = SecondaryTaskbarOn(sec) ?? BottomStrip(sec);

        // Per-monitor fullscreen: any real content window (not an overlay) covering a monitor.
        // Geometric, not foreground-based, so a fullscreen video keeps the overlay on the other
        // monitor even after you click away to it. IsCandidate drops overlay-style windows
        // (tool/no-activate/transparent) such as TranslucentTB and app compositor layers, which
        // persistently cover a monitor without being the fullscreen content you are watching.
        bool primaryFs = false, secondaryFs = false;
        EnumWindows((IntPtr h, IntPtr param) =>
        {
            if (!IsCandidate(h, ownOverlay) || !GetWindowRect(h, out var w)) return true;
            if (Covers(w, primary)) primaryFs = true;
            if (secondaryMon is { } s && Covers(w, s)) secondaryFs = true;
            return true;
        }, IntPtr.Zero);

        return new DisplayLayout(primaryTaskbar, secondaryTaskbar, secondaryMon is not null, primaryFs, secondaryFs);
    }

    private static bool IsCandidate(IntPtr h, IntPtr ownOverlay)
    {
        if (h == ownOverlay || h == GetShellWindow() || h == GetDesktopWindow()) return false;
        if (!IsWindowVisible(h) || IsIconic(h)) return false;
        if (DwmGetWindowAttribute(h, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
        if ((GetWindowLong(h, GWL_EXSTYLE) & OverlayExStyles) != 0) return false;
        return ClassName(h) is not ("Progman" or "WorkerW");
    }

    private static bool Covers(RECT w, PixelRect m) =>
        w.left <= m.Left && w.top <= m.Top && w.right >= m.Right && w.bottom >= m.Bottom;

    private static PixelRect? TaskbarRect(IntPtr h) =>
        h != IntPtr.Zero && GetWindowRect(h, out var r) ? Rect(r) : null;

    private static PixelRect? SecondaryTaskbarOn(PixelRect monitor)
    {
        IntPtr h = IntPtr.Zero;
        while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            if (GetWindowRect(h, out var r))
            {
                int cx = (r.left + r.right) / 2, cy = (r.top + r.bottom) / 2;
                if (cx >= monitor.Left && cx < monitor.Right && cy >= monitor.Top && cy < monitor.Bottom)
                    return Rect(r);
            }
        return null;
    }

    private static PixelRect BottomStrip(PixelRect monitor) =>
        new(monitor.Left, monitor.Bottom - 48, monitor.Right, monitor.Bottom);

    private static string ClassName(IntPtr h)
    {
        var sb = new StringBuilder(64);
        GetClassName(h, sb, sb.Capacity);
        return sb.ToString();
    }

    private static PixelRect Rect(RECT r) => new(r.left, r.top, r.right, r.bottom);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }

    private delegate bool MonitorEnumProc(IntPtr h, IntPtr hdc, ref RECT r, IntPtr data);
    private delegate bool EnumWindowsProc(IntPtr h, IntPtr data);

    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc cb, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFO mi);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string cls, string? win);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string? win);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll", SetLastError = true)] private static extern int GetWindowLong(IntPtr hWnd, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int val, int size);
}
