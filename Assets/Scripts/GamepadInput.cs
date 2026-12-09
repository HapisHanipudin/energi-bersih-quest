using UnityEngine;

// Helper input native untuk controller PS4 (DualShock 4 / DualSense DirectInput)
// dengan fallback otomatis ke XInput (Xbox / DS4Windows).
public static class GamepadInput
{
    private static bool cachedIsPlayStation = true;
    private static bool cachedHasGamepad = false;
    private static float nextDetectTime = -1f;

    public static bool HasGamepad
    {
        get
        {
            RefreshDeviceDetectionIfNeeded();
            return cachedHasGamepad;
        }
    }

    public static bool IsPlayStation
    {
        get
        {
            RefreshDeviceDetectionIfNeeded();
            return cachedIsPlayStation;
        }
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
        try
        {
            return Input.GetAxisRaw(axisName);
        }
        catch
        {
            return 0f;
        }
    }

    public static Vector2 GetMoveStick()
    {
        if (!HasGamepad) return Vector2.zero;

        Vector2 v = new Vector2(SafeAxis("GamepadMoveX"), SafeAxis("GamepadMoveY"));
        if (v.sqrMagnitude < 0.04f) return Vector2.zero;
        return Vector2.ClampMagnitude(v, 1f);
    }

    public static Vector2 GetLookStick()
    {
        if (!HasGamepad) return Vector2.zero;

        Vector2 v = IsPlayStation
            ? new Vector2(SafeAxis("PS4RightStickX"), SafeAxis("PS4RightStickY"))
            : new Vector2(SafeAxis("XInputRightStickX"), SafeAxis("XInputRightStickY"));

        if (v.sqrMagnitude < 0.04f) return Vector2.zero;
        return Vector2.ClampMagnitude(v, 1f);
    }

    // PS4: Cross (X) = JoystickButton1 | XInput: A = JoystickButton0
    public static bool GetJumpDown()
    {
        if (!HasGamepad) return false;
        return IsPlayStation
            ? Input.GetKeyDown(KeyCode.JoystickButton1)
            : Input.GetKeyDown(KeyCode.JoystickButton0);
    }

    // PS4: L1 (4), L3 (10) | XInput: LB (4), L3 (8)
    public static bool GetSprintHeld()
    {
        if (!HasGamepad) return false;
        return IsPlayStation
            ? (Input.GetKey(KeyCode.JoystickButton4) || Input.GetKey(KeyCode.JoystickButton10))
            : (Input.GetKey(KeyCode.JoystickButton4) || Input.GetKey(KeyCode.JoystickButton8));
    }

    // PS4: Kotak / Square (0) atau R1 (5) | XInput: X (2) atau RB (5)
    public static bool GetInteractDown()
    {
        if (!HasGamepad) return false;
        return IsPlayStation
            ? (Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.JoystickButton5))
            : (Input.GetKeyDown(KeyCode.JoystickButton2) || Input.GetKeyDown(KeyCode.JoystickButton5));
    }

    public static bool GetInteractHeld()
    {
        if (!HasGamepad) return false;
        return IsPlayStation
            ? (Input.GetKey(KeyCode.JoystickButton0) || Input.GetKey(KeyCode.JoystickButton5))
            : (Input.GetKey(KeyCode.JoystickButton2) || Input.GetKey(KeyCode.JoystickButton5));
    }

    // PS4: Options (9) | XInput: Start (7)
    public static bool GetPauseDown()
    {
        if (!HasGamepad) return false;
        return IsPlayStation
            ? Input.GetKeyDown(KeyCode.JoystickButton9)
            : Input.GetKeyDown(KeyCode.JoystickButton7);
    }

    // PS4: Lingkaran / Circle (2) | XInput: B (1)
    public static bool GetCancelDown()
    {
        if (!HasGamepad) return false;
        return IsPlayStation
            ? Input.GetKeyDown(KeyCode.JoystickButton2)
            : Input.GetKeyDown(KeyCode.JoystickButton1);
    }
}
