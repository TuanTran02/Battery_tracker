namespace BatteryTracker.Core.Fullscreen;

/// <summary>
/// Mirrors the Win32 <c>QUERY_USER_NOTIFICATION_STATE</c> values so a watcher can
/// cast the shell result directly into this enum.
/// </summary>
public enum UserNotificationState
{
    Unknown = 0,
    NotPresent = 1,              // QUNS_NOT_PRESENT
    Busy = 2,                    // QUNS_BUSY (a fullscreen app is running)
    RunningD3DFullScreen = 3,    // QUNS_RUNNING_D3D_FULL_SCREEN
    PresentationMode = 4,        // QUNS_PRESENTATION_MODE
    AcceptsNotifications = 5,    // QUNS_ACCEPTS_NOTIFICATIONS
    QuietTime = 6,               // QUNS_QUIET_TIME
    App = 7                      // QUNS_APP
}
