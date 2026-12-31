using System;
using System.Runtime.InteropServices;

namespace BatteryTracker.Core.Fullscreen;

/// <summary>Reads the live Win32 inputs for <see cref="FullscreenEvaluator"/>.</summary>
public static class FullscreenProbe
{
    private const int MONITOR_DEFAULTTONEAREST = 2;

    public static (UserNotificationState State, bool ForegroundCoversAnyMonitor) Query()
    {
        var state = UserNotificationState.Unknown;
        if (SHQueryUserNotificationState(out int raw) == 0 && Enum.IsDefined(typeof(UserNotificationState), raw))
            state = (UserNotificationState)raw;

        return (state, ForegroundCoversMonitor());
    }

    private static bool ForegroundCoversMonitor()
    {
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || fg == GetShellWindow() || fg == GetDesktopWindow()) return false;
        if (!GetWindowRect(fg, out RECT w)) return false;

        IntPtr mon = MonitorFromWindow(fg, MONITOR_DEFAULTTONEAREST);
        var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(mon, ref mi)) return false;

        var m = mi.rcMonitor;
        return w.left <= m.left && w.top <= m.top && w.right >= m.right && w.bottom >= m.bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public int dwFlags; }

    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hWnd, int flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);
}
