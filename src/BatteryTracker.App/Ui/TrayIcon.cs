using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BatteryTracker.Core.Model;

namespace BatteryTracker.App.Ui;

/// <summary>
/// System-tray presence (lands in the Windows 11 hidden-icons overflow by default).
/// Left-click toggles the overlay; the context menu lists devices and actions.
/// </summary>
public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _notify;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _autoStartItem;
    private readonly ToolStripSeparator _devicesSeparator;
    private readonly List<ToolStripItem> _deviceItems = new();
    private readonly Icon _icon;

    public event Action? ToggleOverlay;
    public event Action? RefreshNow;
    public event Action? OpenSettings;
    public event Action? Exit;
    public event Action<bool>? AutoStartChanged;
    /// <summary>(deviceId, hidden) — user ticked/unticked a device row to show/hide it.</summary>
    public event Action<string, bool>? DeviceVisibilityToggled;

    public TrayIcon(bool autoStartChecked)
    {
        _icon = CreateBatteryIcon(Color.FromArgb(0x2E, 0xCC, 0x71));
        _menu = new ContextMenuStrip();

        _toggleItem = new ToolStripMenuItem("Hiện/Ẩn thanh pin", null, (_, _) => ToggleOverlay?.Invoke());
        _devicesSeparator = new ToolStripSeparator();
        _autoStartItem = new ToolStripMenuItem("Tự khởi động cùng Windows", null, (_, _) =>
        {
            _autoStartItem!.Checked = !_autoStartItem.Checked;
            AutoStartChanged?.Invoke(_autoStartItem.Checked);
        })
        { Checked = autoStartChecked, CheckOnClick = false };

        _menu.Items.Add(_toggleItem);
        _menu.Items.Add(_devicesSeparator);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_autoStartItem);
        _menu.Items.Add(new ToolStripMenuItem("Làm mới ngay", null, (_, _) => RefreshNow?.Invoke()));
        _menu.Items.Add(new ToolStripMenuItem("Mở file cài đặt", null, (_, _) => OpenSettings?.Invoke()));
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("Thoát", null, (_, _) => Exit?.Invoke()));

        _notify = new NotifyIcon
        {
            Icon = _icon,
            Visible = true,
            Text = "Battery Tracker",
            ContextMenuStrip = _menu,
        };
        _notify.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ToggleOverlay?.Invoke(); };
    }

    /// <summary>
    /// Refreshes the tooltip and the device rows. Each row is a checkable item —
    /// ticked = shown on the overlay, unticked = hidden — so the user can hide any
    /// device they don't use. <paramref name="isHidden"/> gives each device's current
    /// state; <paramref name="shownCount"/> is how many actually reach the overlay.
    /// </summary>
    public void SetDevices(IReadOnlyList<BatterySample> samples, Func<string, bool> isHidden, int shownCount)
    {
        foreach (var item in _deviceItems) { _menu.Items.Remove(item); item.Dispose(); }
        _deviceItems.Clear();

        int insertAt = _menu.Items.IndexOf(_devicesSeparator);
        foreach (var s in samples)
        {
            var id = s.DeviceId;
            var item = new ToolStripMenuItem($"{s.Name} — {s.Percent}%")
            {
                CheckOnClick = true,
                Checked = !isHidden(id),
                Tag = id,
                ToolTipText = "Bỏ chọn để ẩn thiết bị này khỏi thanh pin",
            };
            item.Click += (sender, _) =>
            {
                var mi = (ToolStripMenuItem)sender!;
                DeviceVisibilityToggled?.Invoke((string)mi.Tag!, !mi.Checked);
            };
            _menu.Items.Insert(++insertAt, item);
            _deviceItems.Add(item);
        }

        _notify.Text = samples.Count == 0
            ? "Battery Tracker — không có thiết bị"
            : Truncate($"Battery Tracker — hiện {shownCount}/{samples.Count} thiết bị");
    }

    public void SetAutoStartChecked(bool value) => _autoStartItem.Checked = value;

    private static string Truncate(string s) => s.Length <= 63 ? s : s[..63];

    private static Icon CreateBatteryIcon(Color color)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(color, 2.5f);
            using var brush = new SolidBrush(color);
            g.DrawRectangle(pen, 5, 10, 20, 12);   // body
            g.FillRectangle(brush, 25, 13, 3, 6);   // positive nub
            g.FillRectangle(brush, 8, 13, 10, 6);   // charge level
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose()
    {
        _notify.Visible = false;
        _notify.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }
}
