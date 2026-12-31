using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using BatteryTracker.Core.Config;
using BatteryTracker.Core.Model;
using BatteryTracker.Core.Ui;

namespace BatteryTracker.App.Ui;

/// <summary>
/// Borderless always-on-top overlay docked bottom-left. Shows one chip per device
/// (category icon + percent), green at/above the threshold, red below it. Never
/// takes focus and never appears in Alt-Tab.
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
        Loaded += (_, _) => Reposition();
        SizeChanged += (_, _) => Reposition();
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        Closed += (_, _) => SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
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
        Reposition();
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

    private void OnDisplayChanged(object? sender, EventArgs e) => Dispatcher.Invoke(Reposition);

    private void Reposition()
    {
        var wa = SystemParameters.WorkArea;
        var (x, y) = OverlayPositioner.Compute(
            wa.Left, wa.Top, wa.Width, wa.Height, ActualWidth, ActualHeight, _settings.OverlayMargin);
        Left = x;
        Top = y;
    }

    private void ApplyExStyles()
    {
        var h = new WindowInteropHelper(this).Handle;
        int ex = GetWindowLong(h, GWL_EXSTYLE);
        SetWindowLong(h, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern int GetWindowLong(IntPtr hWnd, int index);
    [DllImport("user32.dll", SetLastError = true)] private static extern int SetWindowLong(IntPtr hWnd, int index, int value);
}
