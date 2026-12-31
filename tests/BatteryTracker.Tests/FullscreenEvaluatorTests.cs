using BatteryTracker.Core.Fullscreen;
using Xunit;

namespace BatteryTracker.Tests;

public class FullscreenEvaluatorTests
{
    [Theory]
    [InlineData(UserNotificationState.RunningD3DFullScreen, false, true)]  // exclusive-fullscreen game
    [InlineData(UserNotificationState.PresentationMode, false, true)]      // user set presentation mode
    [InlineData(UserNotificationState.Busy, false, false)]                 // bare Busy (e.g. fullscreen app on another monitor) must NOT hide
    [InlineData(UserNotificationState.Busy, true, true)]                   // but a covering window still hides
    [InlineData(UserNotificationState.AcceptsNotifications, true, true)]   // e.g. browser YouTube fullscreen
    [InlineData(UserNotificationState.AcceptsNotifications, false, false)]
    public void ShouldHide(UserNotificationState s, bool covers, bool expected)
        => Assert.Equal(expected, FullscreenEvaluator.ShouldHide(s, covers));
}
