using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Esc opens the pause menu (Lanjutkan / Pengaturan / Main Ulang / Keluar).
// Settings controls are built by the HUD styler and wired here at runtime.
public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject settingsPanel;

    [Header("Settings controls")]
    public Slider masterSlider;
    public Slider sfxSlider;
    public Slider ambientSlider;
    public Slider musicSlider;
    public Slider sensitivitySlider;
    public Slider fovSlider;
    public Toggle invertToggle;
    public Toggle fullscreenToggle;
    public TMP_Text qualityLabel;
    public TMP_Text sensitivityValue;
    public TMP_Text fovValue;

    [Header("Audio")]
    public AudioClip clickClip;

    public static bool IsPaused { get; private set; }

    PlayerController player;
    bool cursorWasLocked;

    void Start()
    {
        player = FindObjectOfType<PlayerController>();
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
        IsPaused = false;

        Bind(masterSlider, GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
        Bind(sfxSlider, GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);
        Bind(ambientSlider, GameSettings.AmbientVolume, v => GameSettings.AmbientVolume = v);
        Bind(musicSlider, GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
        Bind(sensitivitySlider, GameSettings.MouseSensitivity, v => { GameSettings.MouseSensitivity = v; RefreshLabels(); });
        Bind(fovSlider, GameSettings.FieldOfView, v => { GameSettings.FieldOfView = v; RefreshLabels(); });
        if (invertToggle != null) { invertToggle.isOn = GameSettings.InvertY; invertToggle.onValueChanged.AddListener(v => { GameSettings.InvertY = v; Click(); }); }
        if (fullscreenToggle != null) { fullscreenToggle.isOn = Screen.fullScreen; fullscreenToggle.onValueChanged.AddListener(v => { GameSettings.Fullscreen = v; Click(); }); }
        RefreshLabels();
    }

    static void Bind(Slider s, float value, System.Action<float> onChange)
    {
        if (s == null) return;
        s.SetValueWithoutNotify(value);
        s.onValueChanged.AddListener(v => onChange(v));
    }

    void RefreshLabels()
    {
        if (sensitivityValue != null) sensitivityValue.text = GameSettings.MouseSensitivity.ToString("0.0");
        if (fovValue != null) fovValue.text = Mathf.RoundToInt(GameSettings.FieldOfView) + "°";
        if (qualityLabel != null) qualityLabel.text = QualityName(GameSettings.Quality);
    }

    static string QualityName(int level)
    {
        int n = QualitySettings.names.Length;
        if (n <= 1) return "Standar";
        float t = level / (float)(n - 1);
        return t < 0.34f ? "Rendah" : t < 0.67f ? "Sedang" : "Tinggi";
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (settingsPanel.activeSelf) { CloseSettings(); return; }
        if (IsPaused) Resume(); else Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        pausePanel.SetActive(true);
        if (player != null) player.SetCursorLocked(false);
    }

    public void Resume()
    {
        Click();
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
        if (player != null && cursorWasLocked) player.SetCursorLocked(true);
    }

    public void OpenSettings() { Click(); settingsPanel.SetActive(true); pausePanel.SetActive(false); }
    public void CloseSettings() { Click(); settingsPanel.SetActive(false); pausePanel.SetActive(true); PlayerPrefs.Save(); }

    public void QualityPrev() { GameSettings.Quality = Mathf.Max(0, GameSettings.Quality - 1); Click(); RefreshLabels(); }
    public void QualityNext() { GameSettings.Quality = Mathf.Min(QualitySettings.names.Length - 1, GameSettings.Quality + 1); Click(); RefreshLabels(); }

    public void RestartFromPause()
    {
        IsPaused = false;
        AudioListener.pause = false;
        FindObjectOfType<HUDManager>().RestartGame();
    }

    public void Quit()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // UI click plays even while paused (AudioListener.pause would mute it otherwise).
    void Click()
    {
        if (clickClip == null) return;
        var src = TycoonManager.Instance != null ? TycoonManager.Instance.sfxSource : null;
        if (src == null) return;
        src.ignoreListenerPause = true;
        src.PlayOneShot(clickClip);
    }

    void OnDestroy()
    {
        IsPaused = false;
        AudioListener.pause = false;
    }
}
