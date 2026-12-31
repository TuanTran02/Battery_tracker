using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Readers;

// Dev-only probe: prints what each battery reader currently reports.
var readers = new IBatteryReader[]
{
    new BluetoothPropertyReader(),
    new AulaCompxDongleReader(),
};

var (fsState, fsCovers) = BatteryTracker.Core.Fullscreen.FullscreenProbe.Query();
Console.WriteLine($"-- fullscreen -- state={fsState} coversMonitor={fsCovers} shouldHide={BatteryTracker.Core.Fullscreen.FullscreenEvaluator.ShouldHide(fsState, fsCovers)}");

foreach (var reader in readers)
{
    Console.WriteLine($"-- {reader.Source} --");
    try
    {
        var samples = reader.Read();
        if (samples.Count == 0) Console.WriteLine("  (none)");
        foreach (var s in samples)
            Console.WriteLine($"  {s.Name} [{s.Category}] {s.Percent}%  id={s.DeviceId}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  ERROR: {ex.Message}");
    }
}
