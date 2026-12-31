using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using BatteryTracker.Core.Devices;
using BatteryTracker.Core.Model;

namespace BatteryTracker.Core.Readers;

/// <summary>
/// Reads battery for Bluetooth devices (BLE and classic/HFP) via the Windows
/// device property DEVPKEY_Bluetooth_Battery ({104EA319-...} 2). Covers every
/// connected Bluetooth device that reports a level, with no per-vendor code.
/// </summary>
public sealed class BluetoothPropertyReader : IBatteryReader
{
    private const int DIGCF_PRESENT = 0x2;
    private const int DIGCF_ALLCLASSES = 0x4;

    private static DEVPROPKEY _batteryKey = new(new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), 2);
    private static DEVPROPKEY _nameKey = new(new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"), 10); // DEVPKEY_NAME

    public string Source => "bluetooth";

    public IReadOnlyList<BatterySample> Read()
    {
        var result = new List<BatterySample>();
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

                result.Add(new BatterySample(
                    id, name, DeviceClassifier.Classify(name, 0, 0), pct, null, DateTimeOffset.Now, Source));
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
