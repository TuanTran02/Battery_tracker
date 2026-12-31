using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Interop;
using BatteryTracker.Core.Model;

namespace BatteryTracker.Core.Readers;

/// <summary>
/// Reads battery for Bluetooth devices (BLE and classic/HFP) via the Windows
/// device property DEVPKEY_Bluetooth_Battery ({104EA319-...} 2). Only devices that
/// are currently connected are reported: Windows keeps a paired-but-powered-off
/// device enumerated with its last-known battery, which we filter out by comparing
/// the device's last arrival and removal timestamps.
/// </summary>
public sealed class BluetoothPropertyReader : IBatteryReader
{
    private const int DIGCF_PRESENT = 0x2;
    private const int DIGCF_ALLCLASSES = 0x4;

    private static DEVPROPKEY _batteryKey = new(new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), 2);
    private static DEVPROPKEY _nameKey = new(new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"), 10); // DEVPKEY_NAME
    private static DEVPROPKEY _arrivalKey = new(new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), 102); // LastArrivalDate
    private static DEVPROPKEY _removalKey = new(new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), 103); // LastRemovalDate

    public string Source => "bluetooth";

    public IReadOnlyList<BatterySample> Read()
    {
        var connectedClassic = BluetoothConnections.ConnectedAddresses();
        var result = new List<BatterySample>();
        foreach (var d in Enumerate())
            if (IsConnected(d.Sample.DeviceId, d.Arrival, d.Removal, connectedClassic))
                result.Add(d.Sample);
        return result;
    }

    /// <summary>
    /// Whether a battery device is actually connected now. Classic (BR/EDR) devices are
    /// checked against the live radio connection set by MAC address — this drops a
    /// paired-but-powered-off device that Windows still reports with a stale level.
    /// Devices that aren't classic (e.g. BLE), or whose MAC can't be read, fall back to
    /// the arrival/removal timestamps.
    /// </summary>
    public static bool IsConnected(string deviceId, long arrival, long removal, HashSet<ulong> connectedClassic)
    {
        if (deviceId.StartsWith("BTHENUM", StringComparison.OrdinalIgnoreCase) && TryExtractMac(deviceId, out ulong mac))
            return connectedClassic.Contains(mac);
        return arrival >= removal;
    }

    /// <summary>Pulls the 12-hex-digit MAC out of a classic BT instance id
    /// (…&amp;AABBCCDDEEFF_C00000000 → 0xAABBCCDDEEFF).</summary>
    public static bool TryExtractMac(string deviceId, out ulong mac)
    {
        mac = 0;
        int amp = deviceId.LastIndexOf('&');
        if (amp < 0) return false;
        string tail = deviceId[(amp + 1)..];
        int us = tail.IndexOf('_');
        if (us >= 0) tail = tail[..us];
        return tail.Length is >= 12 and <= 16
            && ulong.TryParse(tail, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out mac);
    }

    /// <summary>Every BT device that reports a battery level, with its raw arrival/removal
    /// timestamps (FILETIME ticks). For diagnostics and for <see cref="Read"/>.</summary>
    public IReadOnlyList<(BatterySample Sample, long Arrival, long Removal)> Enumerate()
    {
        var result = new List<(BatterySample, long, long)>();
        IntPtr set = SetupDiGetClassDevsW(IntPtr.Zero, null, IntPtr.Zero, DIGCF_PRESENT | DIGCF_ALLCLASSES);
        if (set == (IntPtr)(-1)) return result;
        try
        {
            var data = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf<SP_DEVINFO_DATA>() };
            for (int i = 0; SetupDiEnumDeviceInfo(set, i, ref data); i++)
            {
                if (!TryGetByte(set, ref data, ref _batteryKey, out var pct)) continue;
                if (pct > 100) continue; // junk / not reporting

                var name = GetString(set, ref data, ref _nameKey);
                var id = GetInstanceId(set, ref data);
                if (string.IsNullOrWhiteSpace(name)) name = id;

                long arrival = GetFileTime(set, ref data, ref _arrivalKey);
                long removal = GetFileTime(set, ref data, ref _removalKey);
                var sample = new BatterySample(
                    id, name, DeviceClassifier.Classify(name, 0, 0), pct, null, DateTimeOffset.Now, Source);
                result.Add((sample, arrival, removal));
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return result;
    }

    private static bool TryGetByte(IntPtr set, ref SP_DEVINFO_DATA data, ref DEVPROPKEY key, out int value)
    {
        value = 0;
        var buf = new byte[8];
        if (SetupDiGetDevicePropertyW(set, ref data, ref key, out _, buf, buf.Length, out int req, 0) && req >= 1)
        {
            value = buf[0];
            return true;
        }
        return false;
    }

    private static long GetFileTime(IntPtr set, ref SP_DEVINFO_DATA data, ref DEVPROPKEY key)
    {
        var buf = new byte[8];
        if (SetupDiGetDevicePropertyW(set, ref data, ref key, out _, buf, buf.Length, out int req, 0) && req >= 8)
            return BitConverter.ToInt64(buf, 0);
        return 0;
    }

    private static string GetString(IntPtr set, ref SP_DEVINFO_DATA data, ref DEVPROPKEY key)
    {
        SetupDiGetDevicePropertyW(set, ref data, ref key, out _, null, 0, out int req, 0);
        if (req <= 0) return string.Empty;
        var buf = new byte[req];
        if (!SetupDiGetDevicePropertyW(set, ref data, ref key, out _, buf, buf.Length, out _, 0)) return string.Empty;
        return Encoding.Unicode.GetString(buf).TrimEnd('\0');
    }

    private static string GetInstanceId(IntPtr set, ref SP_DEVINFO_DATA data)
    {
        var buf = new char[512];
        return SetupDiGetDeviceInstanceIdW(set, ref data, buf, buf.Length, out int req) && req > 0
            ? new string(buf, 0, Math.Min(req, buf.Length)).TrimEnd('\0')
            : Guid.NewGuid().ToString();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA { public uint cbSize; public Guid ClassGuid; public uint DevInst; public IntPtr Reserved; }

    [StructLayout(LayoutKind.Sequential)]
    private struct DEVPROPKEY
    {
        public Guid fmtid;
        public uint pid;
        public DEVPROPKEY(Guid g, uint p) { fmtid = g; pid = p; }
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevsW(IntPtr classGuid, string? enumerator, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInfo(IntPtr set, int index, ref SP_DEVINFO_DATA data);
    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInstanceIdW(IntPtr set, ref SP_DEVINFO_DATA data, char[] buf, int bufSize, out int req);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDevicePropertyW(IntPtr set, ref SP_DEVINFO_DATA data, ref DEVPROPKEY key,
        out uint propType, byte[]? buffer, int bufferSize, out int requiredSize, uint flags);
}
