using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Manajer input native controller PS4 (DualShock 4 / DualSense HID & DirectInput) + XInput (Xbox / DS4Windows).
/// Fitur:
/// - Deteksi otomatis Keyboard/Mouse <-> Controller secara real-time.
/// - Analog kiri = gerak (WASD), Analog kanan = kamera langsung (via HID Sony / XInput / DirectInput tanpa bocor R2!).
/// - Mapping PS4: X = Interaksi/Ambil/Konfirmasi UI, Segitiga = Tab/Codex, Kotak = Upgrade,
///   Lingkaran = Tutup/Batal/Jatuhkan, L1 = Lompat, L2 = Sprint, R1 = Zoom Dekat, R2 = Zoom Jauh,
///   OPTIONS (atau START di Xbox/DS4Windows) = Esc / Pause Menu.
/// - Sensor Gyro/Accelerometer asli PS4/PS5 via DualShockHidReader untuk minigame Gyro Balance.
/// - Getar (Rumble) saat bencana alam via XInput Windows native.
/// </summary>
public static class GamepadInput
{
    public static bool IsUsingController { get; private set; } = false;
    public static event Action<bool> InputModeChanged;

    private static bool cachedIsPlayStation = true;
    private static bool cachedHasGamepad = false;
    private static float nextDetectTime = -1f;
    private static Vector3 lastMousePos;
    private static bool mousePosInit = false;

    // XInput & HID unified button bitmask state (updated once per frame before all gameplay scripts)
    private static bool xinputConnected = false;
    private static XInputGamepad xinputGamepad;
    private static uint currentButtonsMask = 0;
    private static uint prevButtonsMask = 0;
    private static uint downButtonsMask = 0;
    private static uint currentDPadMask = 0;
    private static uint prevDPadMask = 0;
    private static uint downDPadMask = 0;

    private const uint DPadBitUp = 1u << 0;
    private const uint DPadBitDown = 1u << 1;
    private const uint DPadBitLeft = 1u << 2;
    private const uint DPadBitRight = 1u << 3;

    // Rumble state
    private static float rumbleEndTime = 0f;
    private static bool rumbleActive = false;

    public static bool HasGamepad
    {
        get
        {
            RefreshDeviceDetectionIfNeeded();
            return cachedHasGamepad || DualShockHidReader.IsConnected || xinputConnected;
        }
    }

    public static bool IsPlayStation
    {
        get
        {
            RefreshDeviceDetectionIfNeeded();
            if (DualShockHidReader.IsConnected) return true;
            return cachedIsPlayStation;
        }
    }

    public static bool HasHardwareGyro =>
        (DualShockHidReader.IsConnected && DualShockHidReader.HasImuData) ||
        (SystemInfo.supportsGyroscope && Input.gyro.enabled);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureUpdater()
    {
        if (UnityEngine.Object.FindObjectOfType<GamepadInputUpdater>() != null) return;
        GameObject go = new GameObject("GamepadInputUpdater");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<GamepadInputUpdater>();
    }

    [DefaultExecutionOrder(-1000)]
    sealed class GamepadInputUpdater : MonoBehaviour
    {
        void Update() => GamepadInput.Tick();
        void OnApplicationQuit()
        {
            GamepadInput.StopRumble();
            DualShockHidReader.Shutdown();
        }
        void OnDestroy()
        {
            GamepadInput.StopRumble();
            DualShockHidReader.Shutdown();
        }
    }

    static void Tick()
    {
        RefreshDeviceDetectionIfNeeded();
        DualShockHidReader.EnsureStarted();
        PollXInputState();

        // Gabungkan seluruh tombol dari Native Sony HID + Native XInput + Unity InputManager fallback
        prevButtonsMask = currentButtonsMask;
        currentButtonsMask = BuildUnifiedButtonsMask();
        downButtonsMask = currentButtonsMask & ~prevButtonsMask;

        prevDPadMask = currentDPadMask;
        currentDPadMask = BuildDPadMask();
        downDPadMask = currentDPadMask & ~prevDPadMask;

        // Update & auto-stop rumble
        if (rumbleActive && Time.unscaledTime >= rumbleEndTime)
        {
            StopRumble();
        }

        // Auto-detect switching antara Controller <-> Keyboard/Mouse
        if (HasGamepad && DetectAnyGamepadActivity())
        {
            SetInputMode(true);
        }
        else if (DetectAnyKeyboardMouseActivity())
        {
            SetInputMode(false);
        }
    }

    static void SetInputMode(bool usingController)
    {
        if (IsUsingController == usingController) return;
        IsUsingController = usingController;
        InputModeChanged?.Invoke(usingController);
    }

    static uint BuildUnifiedButtonsMask()
    {
        uint mask = 0;

        // 1. Native Sony HID (DualShock 4 / DualSense USB & Bluetooth)
        if (DualShockHidReader.IsConnected)
        {
            mask |= DualShockHidReader.ButtonsMask;
        }

        // 2. Native Windows XInput (DS4Windows / Steam Input / Xbox)
        if (xinputConnected)
        {
            ushort w = xinputGamepad.wButtons;
            if ((w & 0x4000) != 0) mask |= DualShockHidReader.BitSquare;   // X
            if ((w & 0x1000) != 0) mask |= DualShockHidReader.BitCross;    // A
            if ((w & 0x2000) != 0) mask |= DualShockHidReader.BitCircle;   // B
            if ((w & 0x8000) != 0) mask |= DualShockHidReader.BitTriangle; // Y
            if ((w & 0x0100) != 0) mask |= DualShockHidReader.BitL1;       // LB
            if ((w & 0x0200) != 0) mask |= DualShockHidReader.BitR1;       // RB
            if (xinputGamepad.bLeftTrigger > 50) mask |= DualShockHidReader.BitL2;
            if (xinputGamepad.bRightTrigger > 50) mask |= DualShockHidReader.BitR2;
            if ((w & 0x0020) != 0) mask |= DualShockHidReader.BitShare;    // Back
            if ((w & 0x0010) != 0) mask |= DualShockHidReader.BitOptions;  // Start
            if ((w & 0x0040) != 0) mask |= DualShockHidReader.BitL3;
            if ((w & 0x0080) != 0) mask |= DualShockHidReader.BitR3;
        }

        // 3. Fallback Unity Legacy InputManager bila HID & XInput keduanya tidak aktif
        if (!DualShockHidReader.IsConnected && !xinputConnected && cachedHasGamepad)
        {
            if (IsPlayStation)
            {
                if (Input.GetKey(KeyCode.JoystickButton0)) mask |= DualShockHidReader.BitSquare;
                if (Input.GetKey(KeyCode.JoystickButton1)) mask |= DualShockHidReader.BitCross;
                if (Input.GetKey(KeyCode.JoystickButton2)) mask |= DualShockHidReader.BitCircle;
                if (Input.GetKey(KeyCode.JoystickButton3)) mask |= DualShockHidReader.BitTriangle;
                if (Input.GetKey(KeyCode.JoystickButton4)) mask |= DualShockHidReader.BitL1;
                if (Input.GetKey(KeyCode.JoystickButton5)) mask |= DualShockHidReader.BitR1;
                if (Input.GetKey(KeyCode.JoystickButton6)) mask |= DualShockHidReader.BitL2;
                if (Input.GetKey(KeyCode.JoystickButton7)) mask |= DualShockHidReader.BitR2;
                if (Input.GetKey(KeyCode.JoystickButton8)) mask |= DualShockHidReader.BitShare;
                if (Input.GetKey(KeyCode.JoystickButton9)) mask |= DualShockHidReader.BitOptions;
                if (Input.GetKey(KeyCode.JoystickButton10)) mask |= DualShockHidReader.BitL3;
                if (Input.GetKey(KeyCode.JoystickButton11)) mask |= DualShockHidReader.BitR3;
                if (Input.GetKey(KeyCode.JoystickButton13)) mask |= DualShockHidReader.BitTouchpad;
            }
            else
            {
                if (Input.GetKey(KeyCode.JoystickButton2)) mask |= DualShockHidReader.BitSquare;
                if (Input.GetKey(KeyCode.JoystickButton0)) mask |= DualShockHidReader.BitCross;
                if (Input.GetKey(KeyCode.JoystickButton1)) mask |= DualShockHidReader.BitCircle;
                if (Input.GetKey(KeyCode.JoystickButton3)) mask |= DualShockHidReader.BitTriangle;
                if (Input.GetKey(KeyCode.JoystickButton4)) mask |= DualShockHidReader.BitL1;
                if (Input.GetKey(KeyCode.JoystickButton5)) mask |= DualShockHidReader.BitR1;
                if (Input.GetKey(KeyCode.JoystickButton6)) mask |= DualShockHidReader.BitShare;
                if (Input.GetKey(KeyCode.JoystickButton7)) mask |= DualShockHidReader.BitOptions;
                if (Input.GetKey(KeyCode.JoystickButton8)) mask |= DualShockHidReader.BitL3;
                if (Input.GetKey(KeyCode.JoystickButton9)) mask |= DualShockHidReader.BitR3;
            }
        }

        return mask;
    }

    static bool DetectAnyGamepadActivity()
    {
        if (currentButtonsMask != 0) return true;
        if (GetMoveStick().sqrMagnitude > 0.08f) return true;
        if (GetLookStick().sqrMagnitude > 0.08f) return true;
        if (GetDPad().sqrMagnitude > 0.25f) return true;
        return false;
    }

    static bool DetectAnyKeyboardMouseActivity()
    {
        if (Input.anyKeyDown)
        {
            bool isJoystick = false;
            for (int i = 0; i <= 19; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + i)))
                {
                    isJoystick = true;
                    break;
                }
            }
            if (!isJoystick) return true;
        }

        if (!mousePosInit)
        {
            lastMousePos = Input.mousePosition;
            mousePosInit = true;
        }
        else
        {
            Vector3 delta = Input.mousePosition - lastMousePos;
            lastMousePos = Input.mousePosition;
            if (delta.sqrMagnitude > 36f || Mathf.Abs(Input.GetAxis("Mouse ScrollWheel")) > 0.01f)
                return true;
        }

        return false;
    }

    private static void RefreshDeviceDetectionIfNeeded()
    {
        float now = Time.unscaledTime;
        if (now < nextDetectTime) return;
        nextDetectTime = now + 1.0f;

        string[] names = Input.GetJoystickNames();
        cachedHasGamepad = false;
        cachedIsPlayStation = true;

        if (names == null || names.Length == 0) return;

        for (int i = 0; i < names.Length; i++)
        {
            string raw = names[i];
            if (string.IsNullOrWhiteSpace(raw)) continue;

            cachedHasGamepad = true;
            string lower = raw.ToLowerInvariant();
            if (lower.Contains("wireless controller") ||
                lower.Contains("dualshock") ||
                lower.Contains("dualsense") ||
                lower.Contains("playstation") ||
                lower.Contains("sony") ||
                lower.Contains("ps4") ||
                lower.Contains("ps5"))
            {
                cachedIsPlayStation = true;
                return;
            }

            if (lower.Contains("xbox") || lower.Contains("xinput") || lower.Contains("x-box"))
            {
                cachedIsPlayStation = false;
                return;
            }
        }
    }

    private static float SafeAxis(string axisName)
    {
        try { return Input.GetAxisRaw(axisName); }
        catch { return 0f; }
    }

    private static float NormalizeXInputThumb(short raw, float deadzone = 0.14f)
    {
        float v = raw < 0 ? raw / 32768f : raw / 32767f;
        return Mathf.Abs(v) < deadzone ? 0f : Mathf.Clamp(v, -1f, 1f);
    }

    // ==================== STICKS, GYRO & D-PAD ====================

    public static Vector2 GetMoveStick()
    {
        if (!HasGamepad) return Vector2.zero;

        // 1. Native Sony HID (paling presisi untuk PS4/PS5 USB & Bluetooth)
        if (DualShockHidReader.IsConnected)
        {
            Vector2 hid = DualShockHidReader.LeftStick;
            if (hid.sqrMagnitude >= 0.02f) return Vector2.ClampMagnitude(hid, 1f);
        }

        // 2. Native XInput (Xbox / DS4Windows)
        if (xinputConnected)
        {
            Vector2 xi = new Vector2(
                NormalizeXInputThumb(xinputGamepad.sThumbLX),
                NormalizeXInputThumb(xinputGamepad.sThumbLY));
            if (xi.sqrMagnitude >= 0.02f) return Vector2.ClampMagnitude(xi, 1f);
        }

        // 3. Fallback Unity InputManager
        Vector2 v = new Vector2(SafeAxis("GamepadMoveX"), SafeAxis("GamepadMoveY"));
        if (v.sqrMagnitude < 0.04f) return Vector2.zero;
        return Vector2.ClampMagnitude(v, 1f);
    }

    /// <summary>
    /// Membaca Analog Kanan langsung untuk memutar sudut kamera (tanpa pernah terpicu oleh L2/R2!).
    /// Prioritas: 1) DualShock/DualSense HID native, 2) XInput native, 3) Unity InputManager yang aman.
    /// </summary>
    public static Vector2 GetLookStick()
    {
        if (!HasGamepad) return Vector2.zero;

        // 1. Native Sony HID: Byte 3 & 4 langsung dari controller PS4/PS5 (100% terpisah dari R2/L2!)
        if (DualShockHidReader.IsConnected)
        {
            Vector2 hid = DualShockHidReader.RightStick;
            return hid.sqrMagnitude < 0.02f ? Vector2.zero : Vector2.ClampMagnitude(hid, 1f);
        }

        // 2. Native XInput: sThumbRX & sThumbRY langsung dari Xbox / DS4Windows
        if (xinputConnected)
        {
            Vector2 xi = new Vector2(
                NormalizeXInputThumb(xinputGamepad.sThumbRX),
                NormalizeXInputThumb(xinputGamepad.sThumbRY));
            return xi.sqrMagnitude < 0.02f ? Vector2.zero : Vector2.ClampMagnitude(xi, 1f);
        }

        // 3. Fallback Unity InputManager (JANGAN pernah jatuh ke axis 3/4 jika PlayStation, karena itu L2/R2!)
        Vector2 fallback = IsPlayStation
            ? new Vector2(SafeAxis("PS4RightStickX"), SafeAxis("PS4RightStickY"))
            : new Vector2(SafeAxis("XInputRightStickX"), SafeAxis("XInputRightStickY"));

        if (fallback.sqrMagnitude < 0.04f) return Vector2.zero;
        return Vector2.ClampMagnitude(fallback, 1f);
    }

    public static void RecalibrateGyro()
    {
        DualShockHidReader.RecalibrateNeutralTilt();
    }

    /// <summary>
    /// Membaca kemiringan asli sensor Gyro/Accelerometer dari controller PS4/PS5 di PC Windows
    /// (atau gyro perangkat mobile bila tersedia).
    /// </summary>
    public static Vector2 GetGyroTilt(out bool hardwareGyroActive)
    {
        if (DualShockHidReader.IsConnected && DualShockHidReader.HasImuData)
        {
            hardwareGyroActive = true;
            return DualShockHidReader.GetTiltVector();
        }

        if (SystemInfo.supportsGyroscope && Input.gyro.enabled)
        {
            hardwareGyroActive = true;
            Vector3 g = Input.gyro.gravity;
            return Vector2.ClampMagnitude(new Vector2(g.x, g.y) * 2.2f, 1f);
        }

        hardwareGyroActive = false;
        return Vector2.zero;
    }

    public static Vector2 GetDPad()
    {
        if (!HasGamepad) return Vector2.zero;

        if (DualShockHidReader.IsConnected)
        {
            Vector2 hidD = DualShockHidReader.DPad;
            if (hidD.sqrMagnitude > 0.09f) return hidD;
        }

        if (xinputConnected)
        {
            float dx = ((xinputGamepad.wButtons & 0x0008) != 0 ? 1f : 0f) - ((xinputGamepad.wButtons & 0x0004) != 0 ? 1f : 0f);
            float dy = ((xinputGamepad.wButtons & 0x0001) != 0 ? 1f : 0f) - ((xinputGamepad.wButtons & 0x0002) != 0 ? 1f : 0f);
            if (Mathf.Abs(dx) > 0.1f || Mathf.Abs(dy) > 0.1f)
                return new Vector2(dx, dy);
        }

        Vector2 d = new Vector2(SafeAxis("GamepadDPadX"), SafeAxis("GamepadDPadY"));
        if (d.sqrMagnitude < 0.09f) return Vector2.zero;
        return d;
    }

    // ==================== MAPPING TOMBOL PS4 & XINPUT (UNIFIED BITMASK) ====================

    // X (Cross): Interaksi utama (E), Ambil/Jatuhkan komponen, Konfirmasi UI
    public static bool GetInteractDown() => (downButtonsMask & DualShockHidReader.BitCross) != 0;
    public static bool GetInteractHeld() => (currentButtonsMask & DualShockHidReader.BitCross) != 0;
    public static bool GetSubmitDown() => GetInteractDown();

    // L1: Lompat (Space)
    public static bool GetJumpDown() => (downButtonsMask & DualShockHidReader.BitL1) != 0;

    // L2 atau L3: Lari / Sprint (Shift)
    public static bool GetSprintHeld() => (currentButtonsMask & (DualShockHidReader.BitL2 | DualShockHidReader.BitL3)) != 0;

    // R1: Zoom Kamera Dekat
    public static bool GetR1Held() => (currentButtonsMask & DualShockHidReader.BitR1) != 0;
    public static bool GetR1Down() => (downButtonsMask & DualShockHidReader.BitR1) != 0;

    // R2: Zoom Kamera Jauh / Fallback Tiup Minigame
    public static bool GetR2Held() => (currentButtonsMask & DualShockHidReader.BitR2) != 0;

    // Segitiga (Triangle): Buka & Tutup Tab / Codex Energi
    public static bool GetCodexToggleDown() => (downButtonsMask & DualShockHidReader.BitTriangle) != 0;

    // Kotak (Square): Buka & Tutup Upgrade (U)
    public static bool GetUpgradeToggleDown() => (downButtonsMask & DualShockHidReader.BitSquare) != 0;

    // Lingkaran (Circle): Tutup modal / Batal / Jatuhkan komponen (Q)
    public static bool GetCancelDown() => (downButtonsMask & DualShockHidReader.BitCircle) != 0;

    // OPTIONS (PS4/PS5) atau START (Xbox / DS4Windows): Pengganti tombol Esc / Pause Menu!
    public static bool GetPauseDown() => (downButtonsMask & DualShockHidReader.BitOptions) != 0;

    // Share / Touchpad: Log Misi (J)
    public static bool GetMissionLogDown() => (downButtonsMask & (DualShockHidReader.BitShare | DualShockHidReader.BitTouchpad)) != 0;

    // D-Pad & R3 shortcuts (aktif saat di gameplay tanpa modal terbuka)
    public static bool GetTeleportToggleDown() => (downDPadMask & DPadBitUp) != 0;
    public static bool GetTechTreeToggleDown() => (downDPadMask & DPadBitRight) != 0;
    public static bool GetGuideToggleDown() => (downDPadMask & DPadBitDown) != 0;
    public static bool GetQuickSaveDown() => (downDPadMask & DPadBitLeft) != 0;
    public static bool GetMitigationToggleDown() => (downButtonsMask & DualShockHidReader.BitR3) != 0;

    static uint BuildDPadMask()
    {
        Vector2 d = GetDPad();
        uint m = 0;
        if (d.y > 0.5f) m |= DPadBitUp;
        if (d.y < -0.5f) m |= DPadBitDown;
        if (d.x < -0.5f) m |= DPadBitLeft;
        if (d.x > 0.5f) m |= DPadBitRight;
        return m;
    }

    // ==================== SIMBOL TOMBOL DINAMIS (KEYBOARD <-> CONTROLLER) ====================

    public static string KeyInteract => IsUsingController ? "[X]" : "[E]";
    public static string KeyDrop => IsUsingController ? "[O]" : "[Q]";
    public static string KeyJump => IsUsingController ? "[L1]" : "[Space]";
    public static string KeySprint => IsUsingController ? "[L2]" : "[Shift]";
    public static string KeyMove => IsUsingController ? "[L-Stick]" : "[WASD]";
    public static string KeyCodex => IsUsingController ? "[Tri]" : "[Tab]";
    public static string KeyUpgrade => IsUsingController ? "[Sq]" : "[U]";
    public static string KeyMission => IsUsingController ? "[Share]" : "[J]";
    public static string KeyPause => IsUsingController ? "[Options]" : "[Esc]";
    public static string KeyTeleport => IsUsingController ? "[D-Up]" : "[G]";
    public static string KeyTech => IsUsingController ? "[D-Rt]" : "[T]";
    public static string KeyGuide => IsUsingController ? "[D-Dn]" : "[H]";
    public static string KeySave => IsUsingController ? "[D-Lt]" : "[F5]";
    public static string KeyMitigation => IsUsingController ? "[R3]" : "[M]";

    // ==================== XINPUT NATIVE (STATE + RUMBLE) ====================

    [StructLayout(LayoutKind.Sequential)]
    struct XInputGamepad
    {
        public ushort wButtons;
        public byte bLeftTrigger;
        public byte bRightTrigger;
        public short sThumbLX;
        public short sThumbLY;
        public short sThumbRX;
        public short sThumbRY;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct XInputState
    {
        public uint dwPacketNumber;
        public XInputGamepad Gamepad;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct XInputVibration
    {
        public ushort wLeftMotorSpeed;
        public ushort wRightMotorSpeed;
    }

    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    static extern uint XInputGetState14(uint dwUserIndex, ref XInputState pState);

    [DllImport("xinput1_3.dll", EntryPoint = "XInputGetState")]
    static extern uint XInputGetState13(uint dwUserIndex, ref XInputState pState);

    [DllImport("xinput1_4.dll", EntryPoint = "XInputSetState")]
    static extern uint XInputSetState14(uint dwUserIndex, ref XInputVibration pVibration);

    [DllImport("xinput1_3.dll", EntryPoint = "XInputSetState")]
    static extern uint XInputSetState13(uint dwUserIndex, ref XInputVibration pVibration);

    static void PollXInputState()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        var st = new XInputState();
        uint res = 1;
        try { res = XInputGetState14(0, ref st); }
        catch
        {
            try { res = XInputGetState13(0, ref st); }
            catch { res = 1; }
        }

        if (res == 0)
        {
            xinputConnected = true;
            xinputGamepad = st.Gamepad;
        }
        else
        {
            xinputConnected = false;
        }
#endif
    }

    public static void TriggerRumble(float lowFreq, float highFreq, float durationSeconds)
    {
        if (!HasGamepad) return;
        ApplyRumbleRaw(Mathf.Clamp01(lowFreq), Mathf.Clamp01(highFreq));
        rumbleActive = true;
        rumbleEndTime = Mathf.Max(rumbleEndTime, Time.unscaledTime + Mathf.Max(0.1f, durationSeconds));
    }

    public static void StopRumble()
    {
        rumbleActive = false;
        rumbleEndTime = 0f;
        ApplyRumbleRaw(0f, 0f);
    }

    static void ApplyRumbleRaw(float low, float high)
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        var vib = new XInputVibration
        {
            wLeftMotorSpeed = (ushort)(Mathf.Clamp01(low) * 65535f),
            wRightMotorSpeed = (ushort)(Mathf.Clamp01(high) * 65535f)
        };
        try
        {
            XInputSetState14(0, ref vib);
            return;
        }
        catch { }

        try
        {
            XInputSetState13(0, ref vib);
        }
        catch { }
#endif
    }
}
