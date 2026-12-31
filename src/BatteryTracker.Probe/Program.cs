using BatteryTracker.Core.Readers;

// Dev-only probe: fullscreen state, then each battery reader's output.
var (fsState, fsCovers) = BatteryTracker.Core.Fullscreen.FullscreenProbe.Query();
Console.WriteLine($"-- fullscreen -- state={fsState} coversMonitor={fsCovers} shouldHide={BatteryTracker.Core.Fullscreen.FullscreenEvaluator.ShouldHide(fsState, fsCovers)}");

Console.WriteLine("-- bluetooth --");
foreach (var d in new BluetoothPropertyReader().Enumerate())
    Console.WriteLine($"  [{(d.Connected ? "on " : "off")}] {d.Sample.Name} [{d.Sample.Category}] {d.Sample.Percent}%  id={d.Sample.DeviceId}");

Console.WriteLine("-- dongle:aula --");
foreach (var s in new AulaCompxDongleReader().Read())
    Console.WriteLine($"  {s.Name} [{s.Category}] {s.Percent}%  id={s.DeviceId}");
