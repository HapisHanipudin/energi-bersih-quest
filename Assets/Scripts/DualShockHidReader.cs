using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using UnityEngine;

/// <summary>
/// Pembaca HID Windows native untuk DualShock 4 (PS4) & DualSense (PS5) via USB maupun Bluetooth.
/// Menyediakan:
/// - Analog Kiri & Analog Kanan akurat (tanpa bentrok axis L2/R2 di Unity DirectInput)
/// - Tombol Options (pengganti Esc)
/// - Sensor Accelerometer / Gyroscope asli controller untuk minigame Gyro Balance di PC Windows!
/// </summary>
public static class DualShockHidReader
{
    public const uint BitSquare = 1u << 0;
    public const uint BitCross = 1u << 1;
    public const uint BitCircle = 1u << 2;
    public const uint BitTriangle = 1u << 3;
    public const uint BitL1 = 1u << 4;
    public const uint BitR1 = 1u << 5;
    public const uint BitL2 = 1u << 6;
    public const uint BitR2 = 1u << 7;
    public const uint BitShare = 1u << 8;
    public const uint BitOptions = 1u << 9;
    public const uint BitL3 = 1u << 10;
    public const uint BitR3 = 1u << 11;
    public const uint BitTouchpad = 1u << 12;

    public static bool IsConnected => isConnected;
    public static bool IsDualSense => isDualSense;
    public static bool HasImuData => hasImuData;
    public static Vector2 LeftStick => leftStick;
    public static Vector2 RightStick => rightStick;
    public static Vector2 DPad => dpad;
    public static uint ButtonsMask => buttonsMask;
    public static bool OptionsHeld => (buttonsMask & BitOptions) != 0;

    private static volatile bool isConnected = false;
    private static volatile bool isDualSense = false;
    private static volatile bool hasImuData = false;
    private static volatile uint buttonsMask = 0;
    private static volatile bool stopRequested = false;

    private static Vector2 leftStick;
    private static Vector2 rightStick;
    private static Vector2 dpad;

    // Raw gravity vector dari accelerometer (1g ~ 1.0f) & gyro rate
    private static Vector3 rawAccel = new Vector3(0f, 1f, 0f);
    private static Vector3 neutralAccel = new Vector3(0f, 0.85f, 0.52f);
    private static Vector2 smoothedTilt = Vector2.zero;
    private static readonly object stateLock = new object();

    private static Thread readerThread;
    private static SafeFileHandle activeHandle;
    private static float nextReconnectTime = 0f;

    public static void EnsureStarted()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (readerThread != null && readerThread.IsAlive) return;
        if (Time.unscaledTime < nextReconnectTime) return;
        nextReconnectTime = Time.unscaledTime + 2.5f;

        stopRequested = false;
        readerThread = new Thread(ReaderLoop)
        {
            Name = "DualShockHidReader",
            IsBackground = true
        };
        readerThread.Start();
#endif
    }

    public static void Shutdown()
    {
        stopRequested = true;
        isConnected = false;
        hasImuData = false;
        buttonsMask = 0;
        leftStick = Vector2.zero;
        rightStick = Vector2.zero;
        dpad = Vector2.zero;
        try
        {
            if (activeHandle != null && !activeHandle.IsInvalid && !activeHandle.IsClosed)
                activeHandle.Close();
        }
        catch { }
        activeHandle = null;
    }

    public static void RecalibrateNeutralTilt()
    {
        lock (stateLock)
        {
            if (hasImuData && rawAccel.sqrMagnitude > 0.05f)
            {
                neutralAccel = rawAccel.normalized;
            }
            smoothedTilt = Vector2.zero;
        }
    }

    /// <summary>
    /// Mengembalikan kemiringan controller 2D (-1..1):
    /// X = miring kiri/kanan (roll), Y = miring depan/belakang (pitch) relatif terhadap posisi netral tangan.
    /// </summary>
    public static Vector2 GetTiltVector()
    {
        if (!isConnected || !hasImuData) return Vector2.zero;
        lock (stateLock)
        {
            return smoothedTilt;
        }
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private const ushort SonyVid = 0x054C;
    private static readonly ushort[] Ds4Pids = { 0x05C4, 0x09CC, 0x0BA0 };
    private static readonly ushort[] DualSensePids = { 0x0CE6, 0x0DF2 };

    private const uint DIGCF_PRESENT = 0x00000002;
    private const uint DIGCF_DEVICEINTERFACE = 0x00000010;
    private const uint GENERIC_READ = 0x80000000;
    private const uint FILE_SHARE_READ = 0x00000001;
    private const uint FILE_SHARE_WRITE = 0x00000002;
    private const uint OPEN_EXISTING = 3;

    [StructLayout(LayoutKind.Sequential)]
    struct SP_DEVICE_INTERFACE_DATA
    {
        public int cbSize;
        public Guid InterfaceClassGuid;
        public int Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct HIDD_ATTRIBUTES
    {
        public int Size;
        public ushort VendorID;
        public ushort ProductID;
        public ushort VersionNumber;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct HIDP_CAPS
    {
        public ushort Usage;
        public ushort UsagePage;
        public ushort InputReportByteLength;
        public ushort OutputReportByteLength;
        public ushort FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
        public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes;
        public ushort NumberInputButtonCaps;
        public ushort NumberInputValueCaps;
        public ushort NumberInputDataIndices;
        public ushort NumberOutputButtonCaps;
        public ushort NumberOutputValueCaps;
        public ushort NumberOutputDataIndices;
        public ushort NumberFeatureButtonCaps;
        public ushort NumberFeatureValueCaps;
        public ushort NumberFeatureDataIndices;
    }

    [DllImport("hid.dll")]
    static extern void HidD_GetHidGuid(out Guid hidGuid);

    [DllImport("hid.dll", SetLastError = true)]
    static extern bool HidD_GetAttributes(SafeFileHandle hidDeviceObject, ref HIDD_ATTRIBUTES attributes);

    [DllImport("hid.dll", SetLastError = true)]
    static extern bool HidD_GetPreparsedData(SafeFileHandle hidDeviceObject, out IntPtr preparsedData);

    [DllImport("hid.dll", SetLastError = true)]
    static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

    [DllImport("hid.dll", SetLastError = true)]
    static extern int HidP_GetCaps(IntPtr preparsedData, out HIDP_CAPS capabilities);

    [DllImport("hid.dll", SetLastError = true)]
    static extern bool HidD_GetFeature(SafeFileHandle hidDeviceObject, byte[] reportBuffer, int reportBufferLength);

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiEnumDeviceInterfaces(
        IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid,
        uint memberIndex, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    static extern bool SetupDiGetDeviceInterfaceDetail(
        IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData,
        IntPtr deviceInterfaceDetailData, uint deviceInterfaceDetailDataSize,
        out uint requiredSize, IntPtr deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    static extern SafeFileHandle CreateFile(
        string lpFileName, uint dwDesiredAccess, uint dwShareMode,
        IntPtr lpSecurityAttributes, uint dwCreationDisposition,
        uint dwFlagsAndAttributes, IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadFile(
        SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToRead,
        out uint lpNumberOfBytesRead, IntPtr lpOverlapped);

    static bool IsPidIn(ushort pid, ushort[] list)
    {
        for (int i = 0; i < list.Length; i++)
            if (list[i] == pid) return true;
        return false;
    }

    static bool TryOpenSonyController(out SafeFileHandle handle, out bool dualSense, out int inputLen, out int featureLen)
    {
        handle = null;
        dualSense = false;
        inputLen = 64;
        featureLen = 64;

        HidD_GetHidGuid(out Guid hidGuid);
        IntPtr devInfo = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (devInfo == IntPtr.Zero || devInfo.ToInt64() == -1) return false;

        try
        {
            var iface = new SP_DEVICE_INTERFACE_DATA();
            iface.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));

            for (uint idx = 0; SetupDiEnumDeviceInterfaces(devInfo, IntPtr.Zero, ref hidGuid, idx, ref iface); idx++)
            {
                SetupDiGetDeviceInterfaceDetail(devInfo, ref iface, IntPtr.Zero, 0, out uint reqSize, IntPtr.Zero);
                if (reqSize == 0) continue;

                IntPtr detailBuf = Marshal.AllocHGlobal((int)reqSize);
                try
                {
                    // cbSize pada struct SP_DEVICE_INTERFACE_DETAIL_DATA adalah 8 (64-bit) atau 6 (32-bit Unicode)
                    Marshal.WriteInt32(detailBuf, IntPtr.Size == 8 ? 8 : 4 + Marshal.SystemDefaultCharSize);
                    if (!SetupDiGetDeviceInterfaceDetail(devInfo, ref iface, detailBuf, reqSize, out _, IntPtr.Zero))
                        continue;

                    IntPtr pathPtr = new IntPtr(detailBuf.ToInt64() + 4);
                    string devicePath = Marshal.PtrToStringAuto(pathPtr);
                    if (string.IsNullOrEmpty(devicePath)) continue;

                    SafeFileHandle h = CreateFile(
                        devicePath,
                        GENERIC_READ,
                        FILE_SHARE_READ | FILE_SHARE_WRITE,
                        IntPtr.Zero,
                        OPEN_EXISTING,
                        0,
                        IntPtr.Zero);

                    if (h == null || h.IsInvalid) continue;

                    var attrs = new HIDD_ATTRIBUTES { Size = Marshal.SizeOf(typeof(HIDD_ATTRIBUTES)) };
                    if (HidD_GetAttributes(h, ref attrs) && attrs.VendorID == SonyVid)
                    {
                        bool isDs4 = IsPidIn(attrs.ProductID, Ds4Pids);
                        bool isDs5 = IsPidIn(attrs.ProductID, DualSensePids);
                        if (isDs4 || isDs5)
                        {
                            if (HidD_GetPreparsedData(h, out IntPtr ppd))
                            {
                                try
                                {
                                    if (HidP_GetCaps(ppd, out HIDP_CAPS caps) >= 0 && caps.UsagePage == 0x01 && caps.Usage == 0x05)
                                    {
                                        handle = h;
                                        dualSense = isDs5;
                                        inputLen = Math.Max(64, (int)caps.InputReportByteLength);
                                        featureLen = Math.Max(37, (int)caps.FeatureReportByteLength);
                                        return true;
                                    }
                                }
                                finally
                                {
                                    HidD_FreePreparsedData(ppd);
                                }
                            }
                        }
                    }

                    h.Close();
                }
                finally
                {
                    Marshal.FreeHGlobal(detailBuf);
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(devInfo);
        }

        return false;
    }

    static void ReaderLoop()
    {
        if (!TryOpenSonyController(out SafeFileHandle handle, out bool ds5, out int inputLen, out int featureLen))
        {
            isConnected = false;
            return;
        }

        activeHandle = handle;
        isDualSense = ds5;
        isConnected = true;
        hasImuData = false;

        try
        {
            // Pada koneksi Bluetooth (inputLen >= 78), baca Feature Report kalibrasi (0x02 DS4 / 0x05 DualSense)
            // agar controller otomatis beralih dari laporan singkat ke laporan penuh yang memuat Gyro & Accelerometer!
            if (inputLen >= 78)
            {
                byte[] feat = new byte[Math.Max(featureLen, 64)];
                feat[0] = ds5 ? (byte)0x05 : (byte)0x02;
                HidD_GetFeature(handle, feat, feat.Length);
            }

            byte[] buf = new byte[inputLen];
            while (!stopRequested && !handle.IsInvalid && !handle.IsClosed)
            {
                if (!ReadFile(handle, buf, (uint)buf.Length, out uint bytesRead, IntPtr.Zero) || bytesRead < 10)
                {
                    break;
                }

                ParseReport(buf, (int)bytesRead, ds5);
            }
        }
        catch { }
        finally
        {
            isConnected = false;
            hasImuData = false;
            buttonsMask = 0;
            leftStick = Vector2.zero;
            rightStick = Vector2.zero;
            dpad = Vector2.zero;
            try { handle.Close(); } catch { }
            if (activeHandle == handle) activeHandle = null;
        }
    }

    static float ByteToAxis(byte b, bool invertY)
    {
        float v = (b - 127.5f) / 127.5f;
        if (invertY) v = -v;
        return Mathf.Abs(v) < 0.10f ? 0f : Mathf.Clamp(v, -1f, 1f);
    }

    static short ReadInt16(byte[] buf, int offset)
    {
        return (short)(buf[offset] | (buf[offset + 1] << 8));
    }

    static Vector2 ParseHatToDPad(int hat)
    {
        switch (hat & 0x0F)
        {
            case 0: return new Vector2(0f, 1f);
            case 1: return new Vector2(1f, 1f).normalized;
            case 2: return new Vector2(1f, 0f);
            case 3: return new Vector2(1f, -1f).normalized;
            case 4: return new Vector2(0f, -1f);
            case 5: return new Vector2(-1f, -1f).normalized;
            case 6: return new Vector2(-1f, 0f);
            case 7: return new Vector2(-1f, 1f).normalized;
            default: return Vector2.zero;
        }
    }

    static uint PackButtons(byte b0, byte b1, byte b2, byte l2Analog, byte r2Analog)
    {
        uint mask = 0;
        if ((b0 & 0x10) != 0) mask |= BitSquare;
        if ((b0 & 0x20) != 0) mask |= BitCross;
        if ((b0 & 0x40) != 0) mask |= BitCircle;
        if ((b0 & 0x80) != 0) mask |= BitTriangle;

        if ((b1 & 0x01) != 0) mask |= BitL1;
        if ((b1 & 0x02) != 0) mask |= BitR1;
        if ((b1 & 0x04) != 0 || l2Analog > 45) mask |= BitL2;
        if ((b1 & 0x08) != 0 || r2Analog > 45) mask |= BitR2;
        if ((b1 & 0x10) != 0) mask |= BitShare;
        if ((b1 & 0x20) != 0) mask |= BitOptions;
        if ((b1 & 0x40) != 0) mask |= BitL3;
        if ((b1 & 0x80) != 0) mask |= BitR3;

        if ((b2 & 0x02) != 0) mask |= BitTouchpad;
        return mask;
    }

    static void ParseReport(byte[] buf, int len, bool ds5)
    {
        byte reportId = buf[0];
        int off = 0;

        if (ds5)
        {
            if (reportId == 0x01) off = 0;      // DualSense USB
            else if (reportId == 0x31) off = 1; // DualSense Bluetooth penuh
            else return;

            if (len < off + 11) return;

            leftStick = new Vector2(ByteToAxis(buf[off + 1], false), ByteToAxis(buf[off + 2], true));
            rightStick = new Vector2(ByteToAxis(buf[off + 3], false), ByteToAxis(buf[off + 4], true));
            byte l2 = buf[off + 5];
            byte r2 = buf[off + 6];
            byte b0 = buf[off + 8];
            byte b1 = buf[off + 9];
            byte b2 = buf[off + 10];
            dpad = ParseHatToDPad(b0);
            buttonsMask = PackButtons(b0, b1, b2, l2, r2);

            if (len >= off + 28)
            {
                float ax = ReadInt16(buf, off + 22) / 8192f;
                float ay = ReadInt16(buf, off + 24) / 8192f;
                float az = ReadInt16(buf, off + 26) / 8192f;
                UpdateImu(ax, ay, az);
            }
        }
        else
        {
            if (reportId == 0x01) off = 0;      // DualShock 4 USB (atau BT minimal)
            else if (reportId == 0x11) off = 2; // DualShock 4 Bluetooth penuh
            else return;

            if (len < off + 8) return;

            leftStick = new Vector2(ByteToAxis(buf[off + 1], false), ByteToAxis(buf[off + 2], true));
            rightStick = new Vector2(ByteToAxis(buf[off + 3], false), ByteToAxis(buf[off + 4], true));
            byte b0 = buf[off + 5];
            byte b1 = buf[off + 6];
            byte b2 = buf[off + 7];
            byte l2 = len > off + 8 ? buf[off + 8] : (byte)0;
            byte r2 = len > off + 9 ? buf[off + 9] : (byte)0;
            dpad = ParseHatToDPad(b0);
            buttonsMask = PackButtons(b0, b1, b2, l2, r2);

            if (len >= off + 25)
            {
                float ax = ReadInt16(buf, off + 19) / 8192f;
                float ay = ReadInt16(buf, off + 21) / 8192f;
                float az = ReadInt16(buf, off + 23) / 8192f;
                UpdateImu(ax, ay, az);
            }
        }
    }

    static void UpdateImu(float ax, float ay, float az)
    {
        Vector3 acc = new Vector3(ax, ay, az);
        if (acc.sqrMagnitude < 0.08f) return;

        Vector3 norm = acc.normalized;
        lock (stateLock)
        {
            if (!hasImuData)
            {
                neutralAccel = norm;
                hasImuData = true;
            }
            rawAccel = norm;

            // DS4/DualSense:
            // - Miring ke kiri/kanan mengubah komponen X (-ax = kanan, +ax = kiri)
            // - Miring ke depan/belakang mengubah komponen Z relatif terhadap posisi tangan netral
            float tiltX = Mathf.Clamp(-(norm.x - neutralAccel.x) * 2.4f, -1f, 1f);
            float tiltY = Mathf.Clamp((norm.z - neutralAccel.z) * 2.4f, -1f, 1f);
            if (Mathf.Abs(tiltX) < 0.05f) tiltX = 0f;
            if (Mathf.Abs(tiltY) < 0.05f) tiltY = 0f;

            smoothedTilt = Vector2.Lerp(smoothedTilt, new Vector2(tiltX, tiltY), 0.25f);
        }
    }
#endif
}
