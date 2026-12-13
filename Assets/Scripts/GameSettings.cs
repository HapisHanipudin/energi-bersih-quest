using System;
using UnityEngine;

// Player-facing settings, persisted in PlayerPrefs and applied to the running scene.
public static class GameSettings
{
    public static event Action OnSettingsChanged;

    // --- Audio ---
    public static float MasterVolume { get => Get("vol_master", 0.9f); set => Set("vol_master", Mathf.Clamp01(value)); }
    public static float SfxVolume { get => Get("vol_sfx", 0.9f); set => Set("vol_sfx", Mathf.Clamp01(value)); }
    public static float AmbientVolume { get => Get("vol_ambient", 0.6f); set => Set("vol_ambient", Mathf.Clamp01(value)); }
    public static float MusicVolume { get => Get("vol_music", 0.45f); set => Set("vol_music", Mathf.Clamp01(value)); }
    public static bool MuteAll { get => GetBool("mute_all", false); set => SetBool("mute_all", value); }
    public static bool MuteInBackground { get => GetBool("mute_bg", true); set => SetBool("mute_bg", value); }

    // --- Video / Graphics ---
    // 0 = ExclusiveFullScreen, 1 = FullScreenWindow (Borderless), 2 = Windowed
    public static int ScreenMode
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("screen_mode", Screen.fullScreen ? 1 : 2), 0, 2);
        set { PlayerPrefs.SetInt("screen_mode", Mathf.Clamp(value, 0, 2)); ApplyDisplay(); Notify(); }
    }

    public static bool Fullscreen
    {
        get => ScreenMode != 2;
        set => ScreenMode = value ? 1 : 2;
    }

    public static int ResolutionIndex
    {
        get
        {
            var res = Screen.resolutions;
            if (res == null || res.Length == 0) return 0;
            int def = res.Length - 1;
            return Mathf.Clamp(PlayerPrefs.GetInt("res_index", def), 0, res.Length - 1);
        }
        set
        {
            var res = Screen.resolutions;
            if (res != null && res.Length > 0)
                PlayerPrefs.SetInt("res_index", Mathf.Clamp(value, 0, res.Length - 1));
            ApplyDisplay();
            Notify();
        }
    }

    public static event System.Action DemoModeChanged;

    public static bool DemoMode
    {
        get => PlayerPrefs.GetInt("demo_mode", 1) == 1;
        set
        {
            if (DemoMode == value) return;
            PlayerPrefs.SetInt("demo_mode", value ? 1 : 0);
            PlayerPrefs.Save();
            DemoModeChanged?.Invoke();
        }
    }

    public static int Quality
    {
        get
        {
            int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
            return Mathf.Clamp(PlayerPrefs.GetInt("quality", QualitySettings.GetQualityLevel()), 0, maxQ);
        }
        set
        {
            int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
            int q = Mathf.Clamp(value, 0, maxQ);
            PlayerPrefs.SetInt("quality", q);
            QualitySettings.SetQualityLevel(q, true);
            Apply();
        }
    }

    public static bool VSync { get => GetBool("vsync", true); set => SetBool("vsync", value); }
    // 0 = Unlimited, 30, 60, 120
    public static int TargetFps { get => PlayerPrefs.GetInt("target_fps", 60); set { PlayerPrefs.SetInt("target_fps", value); Apply(); } }
    public static bool ShowFps { get => GetBool("show_fps", false); set => SetBool("show_fps", value); }
    public static float Brightness { get => Get("brightness", 1f); set => Set("brightness", Mathf.Clamp(value, 0.7f, 1.3f)); }

    // --- Controls ---
    public static float MouseSensitivity { get => Get("mouse_sens", 2f); set => Set("mouse_sens", Mathf.Clamp(value, 0.4f, 6f)); }
    public static float FieldOfView { get => Get("fov", 70f); set => Set("fov", Mathf.Clamp(value, 55f, 105f)); }
    public static bool InvertY { get => GetBool("invert_y", false); set => SetBool("invert_y", value); }

    public static KeyCode KeyForward { get => GetKey("key_fwd", KeyCode.W); set => SetKey("key_fwd", value); }
    public static KeyCode KeyBack { get => GetKey("key_back", KeyCode.S); set => SetKey("key_back", value); }
    public static KeyCode KeyLeft { get => GetKey("key_left", KeyCode.A); set => SetKey("key_left", value); }
    public static KeyCode KeyRight { get => GetKey("key_right", KeyCode.D); set => SetKey("key_right", value); }
    public static KeyCode KeySprint { get => GetKey("key_sprint", KeyCode.LeftShift); set => SetKey("key_sprint", value); }
    public static KeyCode KeyJump { get => GetKey("key_jump", KeyCode.Space); set => SetKey("key_jump", value); }
    public static KeyCode KeyUpgrades { get => GetKey("key_upgrades", KeyCode.U); set => SetKey("key_upgrades", value); }
    public static KeyCode KeyMissionLog { get => GetKey("key_mission", KeyCode.J); set => SetKey("key_mission", value); }

    // --- Gameplay ---
    // 0 = Santai (modal lebih besar), 1 = Normal, 2 = Tantangan (modal lebih kecil & biaya +15%)
    public static int Difficulty { get => Mathf.Clamp(PlayerPrefs.GetInt("difficulty", 1), 0, 2); set { PlayerPrefs.SetInt("difficulty", Mathf.Clamp(value, 0, 2)); Notify(); } }
    public static bool AutoSave { get => GetBool("autosave", true); set => SetBool("autosave", value); }
    public static bool ShowHints { get => GetBool("show_hints", true); set => SetBool("show_hints", value); }
    public static bool CameraShake { get => GetBool("cam_shake", true); set => SetBool("cam_shake", value); }
    public static bool FirstPersonView { get => GetBool("first_person_view", false); set => SetBool("first_person_view", value); }

    // --- Language & Subtitle ---
    // 0 = Indonesia, 1 = English
    public static int Language { get => Mathf.Clamp(PlayerPrefs.GetInt("language", 0), 0, 1); set { PlayerPrefs.SetInt("language", Mathf.Clamp(value, 0, 1)); Notify(); } }
    public static bool SubtitlesEnabled { get => GetBool("subtitles", true); set => SetBool("subtitles", value); }

    // --- Accessibility ---
    public static bool ColorblindMode { get => GetBool("colorblind", false); set => SetBool("colorblind", value); }
    public static bool LargeText { get => GetBool("large_text", false); set => SetBool("large_text", value); }
    public static bool HighContrast { get => GetBool("high_contrast", false); set => SetBool("high_contrast", value); }

    // Runtime focus mute state (updated by FeatureUIManager/GameRuntimeHelper)
    public static bool IsAppUnfocusedMuted { get; set; }

    public static string Tr(string id, string en) => Language == 1 ? en : id;

    public static string DifficultyName(int diff)
    {
        switch (diff)
        {
            case 0: return Tr("Santai", "Relaxed");
            case 2: return Tr("Tantangan", "Challenge");
            default: return "Normal";
        }
    }

    static float Get(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
    static void Set(string key, float value) { PlayerPrefs.SetFloat(key, value); Apply(); }

    static bool GetBool(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) == 1;
    static void SetBool(string key, bool value) { PlayerPrefs.SetInt(key, value ? 1 : 0); Apply(); }

    static KeyCode GetKey(string key, KeyCode fallback)
    {
        int raw = PlayerPrefs.GetInt(key, (int)fallback);
        return Enum.IsDefined(typeof(KeyCode), raw) ? (KeyCode)raw : fallback;
    }

    static void SetKey(string key, KeyCode code)
    {
        PlayerPrefs.SetInt(key, (int)code);
        Notify();
    }

    public static void ResetToDefaults()
    {
        MasterVolume = 0.9f;
        SfxVolume = 0.9f;
        AmbientVolume = 0.6f;
        MusicVolume = 0.45f;
        MuteAll = false;
        MuteInBackground = true;

        VSync = true;
        TargetFps = 60;
        ShowFps = false;
        Brightness = 1f;
        if (QualitySettings.names.Length > 0)
            Quality = QualitySettings.names.Length - 1;

        MouseSensitivity = 2f;
        FieldOfView = 70f;
        InvertY = false;
        ResetKeybindings();

        Difficulty = 1;
        AutoSave = true;
        ShowHints = true;
        CameraShake = true;
        FirstPersonView = false;
        DemoMode = true;

        Language = 0;
        SubtitlesEnabled = true;

        ColorblindMode = false;
        LargeText = false;
        HighContrast = false;

        PlayerPrefs.Save();
        Apply();
    }

    public static void ResetKeybindings()
    {
        PlayerPrefs.SetInt("key_fwd", (int)KeyCode.W);
        PlayerPrefs.SetInt("key_back", (int)KeyCode.S);
        PlayerPrefs.SetInt("key_left", (int)KeyCode.A);
        PlayerPrefs.SetInt("key_right", (int)KeyCode.D);
        PlayerPrefs.SetInt("key_sprint", (int)KeyCode.LeftShift);
        PlayerPrefs.SetInt("key_jump", (int)KeyCode.Space);
        PlayerPrefs.SetInt("key_upgrades", (int)KeyCode.U);
        PlayerPrefs.SetInt("key_mission", (int)KeyCode.J);
        Notify();
    }

    public static void ApplyDisplay()
    {
        var mode = ScreenMode == 0
            ? FullScreenMode.ExclusiveFullScreen
            : (ScreenMode == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);

        var res = Screen.resolutions;
        if (res != null && res.Length > 0)
        {
            var r = res[ResolutionIndex];
            Screen.SetResolution(r.width, r.height, mode);
        }
        else
        {
            Screen.fullScreenMode = mode;
            Screen.fullScreen = ScreenMode != 2;
        }
    }

    public static void Apply()
    {
        bool muted = MuteAll || IsAppUnfocusedMuted;
        AudioListener.volume = muted ? 0f : MasterVolume;

        var tm = TycoonManager.Instance;
        if (tm != null)
        {
            if (tm.sfxSource != null) tm.sfxSource.volume = SfxVolume;
            if (tm.ambientSource != null) tm.ambientSource.volume = AmbientVolume;
            if (tm.musicSource != null) tm.musicSource.volume = MusicVolume;
        }

        if (Camera.main != null)
            Camera.main.fieldOfView = FieldOfView;

        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = TargetFps > 0 ? TargetFps : -1;

        Notify();
    }

    static void Notify() => OnSettingsChanged?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyOnBoot()
    {
        if (PlayerPrefs.HasKey("quality"))
            QualitySettings.SetQualityLevel(Quality, true);
        if (PlayerPrefs.HasKey("screen_mode") || PlayerPrefs.HasKey("res_index"))
            ApplyDisplay();
        Apply();
    }
}
