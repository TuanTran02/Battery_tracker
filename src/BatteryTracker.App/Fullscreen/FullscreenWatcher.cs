using System;
using System.Windows.Threading;
using BatteryTracker.Core.Ui;

namespace BatteryTracker.App.Fullscreen;

/// <summary>
/// Polls the display layout (taskbars + per-monitor fullscreen) ~1s and raises
/// <see cref="LayoutChanged"/> only when something that affects overlay placement changes.
/// </summary>
public sealed class FullscreenWatcher
{
    private readonly DispatcherTimer _timer;
    private readonly Func<IntPtr> _ownOverlay;
    private DisplayLayout? _last;

    public FullscreenWatcher(Func<IntPtr> ownOverlay)
    {
        _ownOverlay = ownOverlay;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Poll();
    }

    public event Action<DisplayLayout>? LayoutChanged;

    public void Start()
    {
        Poll();
        _timer.Start();
    }

    public void Stop() => _timer.Stop();

    private void Poll()
    {
        var layout = DisplayProbe.Query(_ownOverlay());
        if (layout == _last) return; // record value-equality: only fire on a real change
        _last = layout;
        LayoutChanged?.Invoke(layout);
    }
}
