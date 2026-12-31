namespace BatteryTracker.Core.Fullscreen;

/// <summary>Decides whether the overlay should hide, from the shell notification
/// state plus whether the foreground window covers a whole monitor.</summary>
public static class FullscreenEvaluator
{
    /// <summary>
    /// Hide when the foreground window covers a whole monitor (catches borderless /
    /// browser YouTube fullscreen), or the shell reports an exclusive D3D fullscreen
    /// game or an explicit presentation mode. Bare <see cref="UserNotificationState.Busy"/>
    /// is NOT enough: the shell reports it system-wide, so a fullscreen app on another
    /// monitor would otherwise hide the overlay while the user works on the main screen.
    /// </summary>
    public static bool ShouldHide(UserNotificationState state, bool foregroundCoversAnyMonitor)
    {
        if (foregroundCoversAnyMonitor) return true;

        return state is UserNotificationState.RunningD3DFullScreen
            or UserNotificationState.PresentationMode;
    }
}
