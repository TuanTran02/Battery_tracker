namespace BatteryTracker.Core.Fullscreen;

/// <summary>Decides whether the overlay should hide, from the shell notification
/// state plus whether the foreground window covers a whole monitor.</summary>
public static class FullscreenEvaluator
{
    /// <summary>
    /// Hide when the shell reports a fullscreen/presentation/busy state, OR when the
    /// foreground window covers any monitor (catches borderless/browser fullscreen
    /// that the shell state misses).
    /// </summary>
    public static bool ShouldHide(UserNotificationState state, bool foregroundCoversAnyMonitor)
    {
        if (foregroundCoversAnyMonitor) return true;

        return state is UserNotificationState.RunningD3DFullScreen
            or UserNotificationState.PresentationMode
            or UserNotificationState.Busy;
    }
}
