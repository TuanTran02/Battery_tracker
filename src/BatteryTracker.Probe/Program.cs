using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Readers;

// Dev-only probe: fullscreen state, then every battery reader's output.
var (fsState, fsCovers) = BatteryTracker.Core.Fullscreen.FullscreenProbe.Query();
Console.WriteLine($"-- fullscreen -- state={fsState} coversMonitor={fsCovers} shouldHide={BatteryTracker.Core.Fullscreen.FullscreenEvaluator.ShouldHide(fsState, fsCovers)}");

var connectedClassic = BatteryTracker.Core.Interop.BluetoothConnections.ConnectedAddresses();
Console.WriteLine("-- bluetooth connected (classic, live) --");
foreach (var a in connectedClassic) Console.WriteLine($"  {a:X12}");

Console.WriteLine("-- bluetooth (all, * = shown) --");
foreach (var d in new BluetoothPropertyReader().Enumerate())
{
    bool on = BluetoothPropertyReader.IsConnected(d.Sample.DeviceId, d.Arrival, d.Removal, connectedClassic);
    Console.WriteLine($"  [{(on ? "*" : " ")}] {d.Sample.Name} [{d.Sample.Category}] {d.Sample.Percent}%  id={d.Sample.DeviceId}");
}

IBatteryReader[] dongles = { new AulaCompxDongleReader(), new X11MouseDongleReader() };
foreach (var reader in dongles)
{
    Console.WriteLine($"-- {reader.Source} --");
    var samples = reader.Read();
    if (samples.Count == 0) Console.WriteLine("  (none)");
    foreach (var s in samples)
        Console.WriteLine($"  {s.Name} [{s.Category}] {s.Percent}%  id={s.DeviceId}");
}
