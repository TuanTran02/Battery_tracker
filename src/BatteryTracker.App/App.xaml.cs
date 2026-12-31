using System.Threading;
using System.Windows;

namespace BatteryTracker.App;

/// <summary>App entry point: a tray-resident app with no main window. Enforces a
/// single instance, then starts the <see cref="AppHost"/>.</summary>
public partial class App : Application
{
    private Mutex? _mutex;
    private AppHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, "BatteryTracker_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _host = new AppHost();
        _host.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        try { _mutex?.ReleaseMutex(); } catch { /* not owned */ }
        base.OnExit(e);
    }
}
