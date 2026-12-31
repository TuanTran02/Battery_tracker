using System;
using System.Collections.Generic;
using System.Threading;
using BatteryTracker.Core.Model;

namespace BatteryTracker.Core.Devices;

/// <summary>
/// Runs the readers on a timer, merging their samples. A reader that throws is
/// skipped so one bad device never blanks the others; duplicate device ids are
/// collapsed (first reader wins).
/// </summary>
public sealed class Poller : IDisposable
{
    private readonly IReadOnlyList<IBatteryReader> _readers;
    private readonly TimeSpan _interval;
    private Timer? _timer;

    public Poller(IReadOnlyList<IBatteryReader> readers, TimeSpan interval)
    {
        _readers = readers;
        _interval = interval;
    }

    /// <summary>Raised after each poll with the merged, deduped samples.</summary>
    public event Action<IReadOnlyList<BatterySample>>? Updated;

    public static IReadOnlyList<BatterySample> Collect(IEnumerable<IBatteryReader> readers)
    {
        var result = new List<BatterySample>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var reader in readers)
        {
            IReadOnlyList<BatterySample> samples;
            try { samples = reader.Read(); }
            catch { continue; }
            foreach (var s in samples)
            {
                if (seen.Add(s.DeviceId)) result.Add(s);
            }
        }
        return result;
    }

    public void RefreshNow() => Updated?.Invoke(Collect(_readers));

    public void Start() => _timer ??= new Timer(_ => RefreshNow(), null, TimeSpan.Zero, _interval);

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose() => Stop();
}
