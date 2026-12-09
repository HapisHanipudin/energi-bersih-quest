using UnityEngine;

// Player-facing settings, persisted in PlayerPrefs and applied to the running scene.
public static class GameSettings
{
    public static float MasterVolume { get => Get("vol_master", 0.9f); set => Set("vol_master", value); }
    public static float SfxVolume { get => Get("vol_sfx", 0.9f); set => Set("vol_sfx", value); }
    public static float AmbientVolume { get => Get("vol_ambient", 0.6f); set => Set("vol_ambient", value); }
    public static float MusicVolume { get => Get("vol_music", 0.45f); set => Set("vol_music", value); }
    public static float MouseSensitivity { get => Get("mouse_sens", 2f); set => Set("mouse_sens", value); }
    public static float FieldOfView { get => Get("fov", 70f); set => Set("fov", value); }
    public static bool InvertY { get => PlayerPrefs.GetInt("invert_y", 0) == 1; set { PlayerPrefs.SetInt("invert_y", value ? 1 : 0); Apply(); } }
    public static bool Fullscreen { get => Screen.fullScreen; set { Screen.fullScreen = value; } }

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
        get => Mathf.Clamp(PlayerPrefs.GetInt("quality", QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
        set { PlayerPrefs.SetInt("quality", value); QualitySettings.SetQualityLevel(value, true); }
    }

    static float Get(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
    static void Set(string key, float value) { PlayerPrefs.SetFloat(key, value); Apply(); }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
        var tm = TycoonManager.Instance;
        if (tm != null && tm.sfxSource != null) tm.sfxSource.volume = SfxVolume;
        if (tm != null && tm.ambientSource != null) tm.ambientSource.volume = AmbientVolume;
        if (tm != null && tm.musicSource != null) tm.musicSource.volume = MusicVolume;
        if (Camera.main != null) Camera.main.fieldOfView = FieldOfView;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyOnBoot()
    {
        if (PlayerPrefs.HasKey("quality")) QualitySettings.SetQualityLevel(Quality, true);
        Apply();
    }
}
