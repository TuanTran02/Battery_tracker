using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using BatteryTracker.App.Fullscreen;
using BatteryTracker.App.Ui;
using BatteryTracker.Core.Config;
using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Model;
using BatteryTracker.Core.Readers;
using BatteryTracker.Core.Startup;
using BatteryTracker.Core.Ui;

namespace BatteryTracker.App;

/// <summary>Wires readers, poller, overlay, tray, fullscreen watcher and auto-start together.</summary>
public sealed class AppHost : IDisposable
{
    private const string AutoStartValue = "BatteryTracker";

    private readonly string _settingsPath;
    private readonly Settings _settings;

    private OverlayWindow _overlay = null!;
    private TrayIcon _tray = null!;
    private Poller _poller = null!;
    private FullscreenWatcher _fullscreen = null!;

    private bool _userVisible = true;   // tray toggle
    private bool _hasDevices;
    private IReadOnlyList<BatterySample> _lastSamples = Array.Empty<BatterySample>();
    private DisplayLayout? _lastLayout;

    public AppHost()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BatteryTracker");
        _settingsPath = Path.Combine(dir, "settings.json");
        _settings = SettingsStore.Load(_settingsPath);
    }

    public void Start()
    {
        SettingsStore.Save(_settingsPath, _settings); // materialize on first run
        SyncAutoStart();

        _overlay = new OverlayWindow(_settings);
        _overlay.Show();

        _tray = new TrayIcon(AutoStart.IsEnabled(AutoStartValue));
        _tray.ToggleOverlay += () => { _userVisible = !_userVisible; ApplyPlacement(); };
        _tray.RefreshNow += () => _poller.RefreshNow();
        _tray.OpenSettings += OpenSettings;
        _tray.Exit += () => Application.Current.Shutdown();
        _tray.AutoStartChanged += value =>
        {
            _settings.AutoStart = value;
            SettingsStore.Save(_settingsPath, _settings);
            SyncAutoStart();
        };
        _tray.DeviceVisibilityToggled += (id, hidden) =>
        {
            _settings.Overrides.TryGetValue(id, out var ov);
            _settings.Overrides[id] = (ov ?? new DeviceOverride()) with { Hidden = hidden };
            SettingsStore.Save(_settingsPath, _settings);
            ApplyToUi(_lastSamples);
        };

        var interval = TimeSpan.FromSeconds(Math.Max(3, _settings.PollIntervalSeconds));
        _poller = new Poller(
            new IBatteryReader[] { new BluetoothPropertyReader(), new AulaCompxDongleReader(), new X11MouseDongleReader() },
            interval);
        _poller.Updated += OnSamples;
        _poller.Start();

        _fullscreen = new FullscreenWatcher(() => _overlay.Handle);
        _fullscreen.LayoutChanged += layout =>
        {
            _lastLayout = layout;
            ApplyPlacement();
        };
        _fullscreen.Start();

        ApplyPlacement();
    }

    private void OnSamples(IReadOnlyList<BatterySample> samples)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            _lastSamples = samples;
            ApplyToUi(samples);
        });
    }

    private bool IsHidden(string deviceId) =>
        _settings.Overrides.TryGetValue(deviceId, out var ov) && ov.Hidden;

    private void ApplyToUi(IReadOnlyList<BatterySample> samples)
    {
        int shown = samples.Count(s => !IsHidden(s.DeviceId));
        _hasDevices = shown > 0;
        _overlay.Update(samples);                     // overlay skips hidden devices itself
        _tray.SetDevices(samples, IsHidden, shown);   // tray lists all, ticked = shown
        ApplyPlacement();
    }

    /// <summary>Shows the overlay in the right taskbar corner for the current fullscreen state,
    /// or hides it (user toggle off, no devices, or every monitor fullscreen).</summary>
    private void ApplyPlacement()
    {
        if (_lastLayout is not { } l)
        {
            _overlay.Visibility = Visibility.Hidden;
            return;
        }

        var slot = TaskbarOverlayPlacement.DecideSlot(l.PrimaryFullscreen, l.SecondaryFullscreen, l.SecondaryExists);
        bool show = _userVisible && _hasDevices && slot != OverlaySlot.Hidden;
        if (!show)
        {
            _overlay.Visibility = Visibility.Hidden;
            return;
        }

        if (slot == OverlaySlot.SecondaryRight && l.SecondaryTaskbar is { } sec)
            _overlay.PlaceInTaskbar(sec, rightAligned: true);
        else
            _overlay.PlaceInTaskbar(l.PrimaryTaskbar, rightAligned: false);

        _overlay.Visibility = Visibility.Visible;
    }

    private void SyncAutoStart()
    {
        var exe = Environment.ProcessPath;
        if (_settings.AutoStart && exe is not null)
            AutoStart.Enable(AutoStartValue, exe); // overwrites, so a moved/updated exe keeps a correct path
        else if (!_settings.AutoStart && AutoStart.IsEnabled(AutoStartValue))
            AutoStart.Disable(AutoStartValue);

        _tray?.SetAutoStartChecked(AutoStart.IsEnabled(AutoStartValue));
    }

    private void OpenSettings()
    {
        SettingsStore.Save(_settingsPath, _settings);
        Process.Start(new ProcessStartInfo(_settingsPath) { UseShellExecute = true });
    }

    public void Dispose()
    {
        _poller?.Dispose();
        _fullscreen?.Stop();
        _tray?.Dispose();
    }
}
