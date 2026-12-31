using System;
using System.Windows.Threading;
using BatteryTracker.Core.Fullscreen;

namespace BatteryTracker.App.Fullscreen;

/// <summary>
/// Polls the fullscreen state ~1s and raises <see cref="HiddenChanged"/> (true = hide
/// the overlay) only when the decision flips.
/// </summary>
public sealed class FullscreenWatcher
{
    private readonly DispatcherTimer _timer;
    private bool _lastHidden;

    public FullscreenWatcher()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Poll();
    }

    /// <summary>Raised with true when the overlay should hide, false when it may show.</summary>
    public event Action<bool>? HiddenChanged;

    public void Start()
    {
        Poll();
        _timer.Start();
    }

    public void Stop() => _timer.Stop();

    private void Poll()
    {
        var (state, covers) = FullscreenProbe.Query();
        var hidden = FullscreenEvaluator.ShouldHide(state, covers);
        if (hidden == _lastHidden) return;
        _lastHidden = hidden;
        HiddenChanged?.Invoke(hidden);
    }
}
