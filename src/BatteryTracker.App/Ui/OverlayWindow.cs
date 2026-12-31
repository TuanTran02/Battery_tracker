using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using BatteryTracker.Core.Config;
using BatteryTracker.Core.Model;
using BatteryTracker.Core.Ui;

namespace BatteryTracker.App.Ui;

/// <summary>
/// Borderless always-on-top overlay that sits inside a taskbar strip (primary left, or
/// secondary right when the primary monitor goes fullscreen). Shows one chip per device
/// (category icon + percent), green at/above the threshold, red below it. Never takes
/// focus and never appears in Alt-Tab.
/// </summary>
public sealed class OverlayWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private static readonly Brush Green = new SolidColorBrush(Color.FromRgb(0x2E, 0xCC, 0x71));
    private static readonly Brush Red = new SolidColorBrush(Color.FromRgb(0xE7, 0x4C, 0x3C));

    private readonly StackPanel _panel;
    private readonly Settings _settings;

    private PixelRect? _taskbar;
    private bool _rightAligned;

    public OverlayWindow(Settings settings)
    {
        _settings = settings;
        Green.Freeze();
        Red.Freeze();

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        Title = "Battery Tracker Overlay";

        _panel = new StackPanel { Orientation = Orientation.Horizontal };
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(205, 24, 24, 24)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 4, 8, 4),
            Child = _panel,
        };

        SourceInitialized += (_, _) => ApplyExStyles();
        SizeChanged += (_, _) => ReapplyPlacement();

        // TranslucentTB (and similar taskbar effects) re-raise the taskbar when a window opens,
        // which can draw their blur/tint over the chip. Re-assert top-most each second so the
        // chip stays above the effect and renders crisply.
        var keepTop = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        keepTop.Tick += (_, _) => BringToTop();
        keepTop.Start();
    }

    private void BringToTop()
    {
        if (!IsVisible) return;
        var hwnd = Handle;
        if (hwnd != IntPtr.Zero)
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
    }

    /// <summary>Places the chip inside the given taskbar strip; <paramref name="rightAligned"/>
    /// puts it at the right corner (clear of the clock), otherwise the left corner.</summary>
    public void PlaceInTaskbar(PixelRect taskbar, bool rightAligned)
    {
        _taskbar = taskbar;
        _rightAligned = rightAligned;
        ReapplyPlacement();
    }

    /// <summary>Rebuilds the chips from the latest samples (respects per-device overrides).</summary>
    public void Update(IReadOnlyList<BatterySample> samples)
    {
        _panel.Children.Clear();
        foreach (var s in samples)
        {
            _settings.Overrides.TryGetValue(s.DeviceId, out var ov);
            if (ov is { Hidden: true }) continue;

            var name = string.IsNullOrWhiteSpace(ov?.Name) ? s.Name : ov!.Name!;
            var brush = BatteryStatus.Evaluate(s.Percent, _settings.ThresholdPercent) == BatteryState.Low ? Red : Green;
            _panel.Children.Add(BuildChip(s.Category, s.Percent, brush, name));
        }
        ReapplyPlacement();
    }

    private static UIElement BuildChip(DeviceCategory category, int percent, Brush brush, string tooltip)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(5, 0, 5, 0), ToolTip = tooltip };
        row.Children.Add(IconFactory.Create(category, brush));
        row.Children.Add(new TextBlock
        {
            Text = $" {percent}%",
            Foreground = brush,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        });
        return row;
    }

    private void ReapplyPlacement()
    {
        if (_taskbar is not { } tb) return;
        var hwnd = Handle;
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var r)) return;

        // Work entirely in physical pixels (taskbar rects are physical), so DPI scaling can't
        // throw the chip out of the taskbar strip.
        int w = r.right - r.left, h = r.bottom - r.top;
        var (x, y) = TaskbarOverlayPlacement.PositionInTaskbar(
            tb.Left, tb.Top, tb.Width, tb.Height,
            w, h, _settings.OverlayMargin, _settings.ClockReserveWidth, _rightAligned);
        SetWindowPos(hwnd, HWND_TOPMOST, (int)x, (int)y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
    }

    /// <summary>The native window handle, so the fullscreen scan can skip our own overlay.</summary>
    public IntPtr Handle => new WindowInteropHelper(this).Handle;

    private void ApplyExStyles()
    {
        var h = new WindowInteropHelper(this).Handle;
        int ex = GetWindowLong(h, GWL_EXSTYLE);
        SetWindowLong(h, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern int GetWindowLong(IntPtr hWnd, int index);
    [DllImport("user32.dll", SetLastError = true)] private static extern int SetWindowLong(IntPtr hWnd, int index, int value);

    private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOACTIVATE = 0x0010;
    private static readonly IntPtr HWND_TOPMOST = new(-1);
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int left, top, right, bottom; }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
