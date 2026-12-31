using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Shapes;
using BatteryTracker.Core.Model;

namespace BatteryTracker.App.Ui;

/// <summary>Builds a small stroke-only vector icon (16x16) for each device category.</summary>
public static class IconFactory
{
    private static readonly Dictionary<DeviceCategory, string> Paths = new()
    {
        [DeviceCategory.Mouse] = "M8,2 C4.7,2 3,4 3,7 L3,10 C3,13 4.7,14.5 8,14.5 C11.3,14.5 13,13 13,10 L13,7 C13,4 11.3,2 8,2 Z M8,2.5 L8,6.5",
        [DeviceCategory.Keyboard] = "M2,5 H14 V11 H2 Z M4,7 H5 M6.5,7 H7.5 M9,7 H10 M11.5,7 H12.5 M4.5,9.2 H11.5",
        [DeviceCategory.Headset] = "M3,9 L3,7 C3,3.5 5.2,2 8,2 C10.8,2 13,3.5 13,7 L13,9 M2.5,9 H4.5 V13 H2.5 Z M11.5,9 H13.5 V13 H11.5 Z",
        [DeviceCategory.Speaker] = "M3,6 H6 L9,3 V13 L6,10 H3 Z M11,6 C12.6,7.6 12.6,8.4 11,10",
        [DeviceCategory.Controller] = "M5,6 H11 C13,6 14,8 14,10 C14,11.5 13.3,12.3 12.3,12.3 C11.3,12.3 10.8,11 10,11 H6 C5.2,11 4.7,12.3 3.7,12.3 C2.7,12.3 2,11.5 2,10 C2,8 3,6 5,6 Z M4.5,8 V9.8 M3.6,8.9 H5.4",
        [DeviceCategory.Unknown] = "M5.5,6 C5.5,3.2 10.5,3.2 10.5,6 C10.5,8 8,8 8,10 M8,12.4 L8,12.5",
    };

    public static Shape Create(DeviceCategory category, Brush stroke)
    {
        var data = Paths.TryGetValue(category, out var p) ? p : Paths[DeviceCategory.Unknown];
        return new Path
        {
            Data = Geometry.Parse(data),
            Stroke = stroke,
            StrokeThickness = 1.3,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Fill = Brushes.Transparent,
            Width = 16,
            Height = 16,
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = true,
        };
    }
}
