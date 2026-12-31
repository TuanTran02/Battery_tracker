using BatteryTracker.Core.Fullscreen;
using Xunit;

namespace BatteryTracker.Tests;

public class FullscreenEvaluatorTests
{
    [Theory]
    [InlineData(UserNotificationState.RunningD3DFullScreen, false, true)]
    [InlineData(UserNotificationState.PresentationMode, false, true)]
    [InlineData(UserNotificationState.Busy, false, true)]
    [InlineData(UserNotificationState.AcceptsNotifications, true, true)]  // e.g. browser YouTube fullscreen
    [InlineData(UserNotificationState.AcceptsNotifications, false, false)]
    public void ShouldHide(UserNotificationState s, bool covers, bool expected)
        => Assert.Equal(expected, FullscreenEvaluator.ShouldHide(s, covers));
}
