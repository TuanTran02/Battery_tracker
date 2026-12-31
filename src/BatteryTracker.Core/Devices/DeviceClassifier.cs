using System;
using BatteryTracker.Core.Model;

namespace BatteryTracker.Core.Devices;

/// <summary>
/// Maps a device to a <see cref="DeviceCategory"/>. HID usage is the most
/// reliable signal, so it is tried first; otherwise the name is matched against
/// keyword/model tokens, falling back to <see cref="DeviceCategory.Unknown"/>.
/// </summary>
public static class DeviceClassifier
{
    private const ushort GenericDesktopPage = 0x01;
    private const ushort MouseUsage = 0x02;
    private const ushort KeyboardUsage = 0x06;

    // Ordered keyword/model tokens, checked keyboard-first so model names that
    // only a mouse brand uses (e.g. "viper") don't shadow a keyboard match.
    private static readonly (DeviceCategory Category, string[] Tokens)[] NameTokens =
    {
        (DeviceCategory.Keyboard, new[] { "keyboard", "bàn phím", " kb", "keychron", "aula", "f75", "g68", " k8", "rk " }),
        (DeviceCategory.Mouse, new[] { "mouse", "chuột", "viper", "deathadder", "superlight", "x11" }),
        (DeviceCategory.Headset, new[] { "headset", "headphone", "tai nghe", "earbud", "buds", "airpods", "l90", "wh-1000", "wh1000", "xm4", "xm5" }),
        (DeviceCategory.Speaker, new[] { "speaker", "loa", "m76", "emberton", "marshall" }),
        (DeviceCategory.Controller, new[] { "controller", "gamepad", "xbox", "dualsense", "dualshock", "joystick" }),
    };

    public static DeviceCategory Classify(string name, ushort usagePage, ushort usage)
    {
        if (usagePage == GenericDesktopPage)
        {
            if (usage == MouseUsage) return DeviceCategory.Mouse;
            if (usage == KeyboardUsage) return DeviceCategory.Keyboard;
        }

        var lower = (name ?? string.Empty).ToLowerInvariant();
        foreach (var (category, tokens) in NameTokens)
        {
            foreach (var token in tokens)
            {
                if (lower.Contains(token)) return category;
            }
        }

        return DeviceCategory.Unknown;
    }
}
