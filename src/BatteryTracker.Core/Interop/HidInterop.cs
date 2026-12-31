using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace BatteryTracker.Core.Interop;

/// <summary>One HID top-level collection on the system.</summary>
public sealed record HidCollection(
    string Path, ushort Vid, ushort Pid, ushort UsagePage, ushort Usage,
    ushort InputLen, ushort OutputLen, ushort FeatureLen, string Product);

/// <summary>
/// Minimal user-mode HID access via SetupAPI + hid.dll: enumerate collections and
/// read a feature report. Read-only; validated by the spike against the real dongles.
/// </summary>
public static class HidInterop
{
    private const int DIGCF_PRESENT = 0x2;
    private const int DIGCF_DEVICEINTERFACE = 0x10;
    private const uint GENERIC_READ = 0x80000000;
    private const uint GENERIC_WRITE = 0x40000000;
    private const uint OPEN_EXISTING = 3;
    private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
    private const int ERROR_IO_PENDING = 997;
    private const int HIDP_STATUS_SUCCESS = 0x00110000;
    private static Guid _hidGuid = new("4D1E55B2-F16F-11CF-88CB-001111000030");

    [DllImport("setupapi.dll")]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr enumerator, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr devInfo, ref Guid g, int index, ref SP_DID data);
    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DID data, IntPtr detail, int detailSize, ref int required, IntPtr devInfo);
    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DID { public int cbSize; public Guid g; public int flags; public IntPtr reserved; }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr template);
    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(IntPtr h, IntPtr buf, uint toRead, IntPtr read, ref OVERLAPPED ov);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateEventW(IntPtr attr, bool manualReset, bool initialState, IntPtr name);
    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")]
    private static extern bool GetOverlappedResult(IntPtr h, ref OVERLAPPED ov, out uint transferred, bool wait);
    [DllImport("kernel32.dll")]
    private static extern bool CancelIo(IntPtr h);

    [StructLayout(LayoutKind.Sequential)]
    private struct OVERLAPPED { public IntPtr Internal, InternalHigh; public uint Offset, OffsetHigh; public IntPtr hEvent; }

    [DllImport("hid.dll")] private static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr pp);
    [DllImport("hid.dll")] private static extern bool HidD_FreePreparsedData(IntPtr pp);
    [DllImport("hid.dll")] private static extern int HidP_GetCaps(IntPtr pp, ref HIDP_CAPS caps);
    [DllImport("hid.dll")] private static extern bool HidD_GetAttributes(IntPtr h, ref HIDD_ATTR a);
    [DllImport("hid.dll", CharSet = CharSet.Unicode)] private static extern bool HidD_GetProductString(IntPtr h, byte[] buf, int len);
    [DllImport("hid.dll")] private static extern bool HidD_GetFeature(IntPtr h, byte[] buf, int len);

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDD_ATTR { public int Size; public ushort Vid, Pid, Ver; }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDP_CAPS
    {
        public ushort Usage, UsagePage, InLen, OutLen, FeatLen;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
        public ushort NumLink, NInBtn, NInVal, NInData, NOutBtn, NOutVal, NOutData, NFeatBtn, NFeatVal, NFeatData;
    }

    public static IReadOnlyList<HidCollection> Enumerate()
    {
        var list = new List<HidCollection>();
        IntPtr set = SetupDiGetClassDevs(ref _hidGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (set == (IntPtr)(-1)) return list;
        try
        {
            var did = new SP_DID { cbSize = Marshal.SizeOf<SP_DID>() };
            for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref _hidGuid, i, ref did); i++)
            {
                int req = 0;
                SetupDiGetDeviceInterfaceDetail(set, ref did, IntPtr.Zero, 0, ref req, IntPtr.Zero);
                if (req <= 0) continue;
                IntPtr detail = Marshal.AllocHGlobal(req);
                try
                {
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                    string? path = null;
                    if (SetupDiGetDeviceInterfaceDetail(set, ref did, detail, req, ref req, IntPtr.Zero))
                        path = Marshal.PtrToStringAuto(detail + 4);
                    if (path is null) continue;

                    IntPtr h = CreateFile(path, 0, 3, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
                    if (h == (IntPtr)(-1)) continue;
                    try
                    {
                        var at = new HIDD_ATTR { Size = Marshal.SizeOf<HIDD_ATTR>() };
                        HidD_GetAttributes(h, ref at);
                        string product = "";
                        var pb = new byte[512];
                        if (HidD_GetProductString(h, pb, pb.Length))
                            product = Encoding.Unicode.GetString(pb).TrimEnd('\0');
                        if (HidD_GetPreparsedData(h, out var pp))
                        {
                            try
                            {
                                var caps = new HIDP_CAPS();
                                if (HidP_GetCaps(pp, ref caps) == HIDP_STATUS_SUCCESS)
                                    list.Add(new HidCollection(path, at.Vid, at.Pid, caps.UsagePage, caps.Usage,
                                        caps.InLen, caps.OutLen, caps.FeatLen, product));
                            }
                            finally { HidD_FreePreparsedData(pp); }
                        }
                    }
                    finally { CloseHandle(h); }
                }
                finally { Marshal.FreeHGlobal(detail); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return list;
    }

    /// <summary>Reads a feature report (report id in byte 0). Returns null on failure.</summary>
    public static byte[]? GetFeature(string path, byte reportId, int length)
    {
        if (length <= 0) return null;
        IntPtr h = CreateFile(path, GENERIC_READ | GENERIC_WRITE, 3, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (h == (IntPtr)(-1)) h = CreateFile(path, GENERIC_READ, 3, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (h == (IntPtr)(-1)) h = CreateFile(path, 0, 3, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (h == (IntPtr)(-1)) return null;
        try
        {
            var buf = new byte[length];
            buf[0] = reportId;
            return HidD_GetFeature(h, buf, buf.Length) ? buf : null;
        }
        finally { CloseHandle(h); }
    }

    /// <summary>
    /// Reads one HID input report (byte 0 = report id), waiting up to <paramref name="timeoutMs"/>
    /// for the device to send one. Returns null on timeout or failure. Used for devices (e.g. some
    /// 2.4G mice) that push battery as an unsolicited input report rather than a feature report.
    /// </summary>
    public static byte[]? ReadInput(string path, int length, int timeoutMs)
    {
        if (length <= 0) return null;
        IntPtr h = CreateFile(path, GENERIC_READ, 3, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero);
        if (h == (IntPtr)(-1)) return null;
        IntPtr ev = CreateEventW(IntPtr.Zero, true, false, IntPtr.Zero);
        IntPtr ubuf = Marshal.AllocHGlobal(length);
        try
        {
            var ov = new OVERLAPPED { hEvent = ev };
            if (!ReadFile(h, ubuf, (uint)length, IntPtr.Zero, ref ov))
            {
                if (Marshal.GetLastWin32Error() != ERROR_IO_PENDING) return null;
                if (WaitForSingleObject(ev, (uint)timeoutMs) != 0) { CancelIo(h); return null; } // timeout
            }
            if (!GetOverlappedResult(h, ref ov, out uint read, false) || read == 0) return null;
            var buf = new byte[length];
            Marshal.Copy(ubuf, buf, 0, (int)Math.Min(read, (uint)length));
            return buf;
        }
        finally
        {
            Marshal.FreeHGlobal(ubuf);
            if (ev != IntPtr.Zero) CloseHandle(ev);
            CloseHandle(h);
        }
    }
}
