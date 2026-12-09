using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Esc opens the pause menu (Lanjutkan / Pengaturan / Main Ulang / Keluar ke beranda).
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
    public Toggle demoModeToggle;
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
        if (demoModeToggle == null) demoModeToggle = CreateDemoModeToggle();
        if (demoModeToggle != null)
        {
            RefreshDemoModeToggle();
            demoModeToggle.onValueChanged.AddListener(value => { GameSettings.DemoMode = value; Click(); });
            GameSettings.DemoModeChanged += RefreshDemoModeToggle;
        }
        RefreshLabels();
    }

    Toggle CreateDemoModeToggle()
    {
        if (settingsPanel == null) return null;
        var card = settingsPanel.transform.Find("SettingsCard") as RectTransform;
        if (card == null) return null;
        card.sizeDelta += new Vector2(0f, 48f);

        var row = new GameObject("DemoModeToggle", typeof(RectTransform), typeof(Image), typeof(Toggle));
        var rect = (RectTransform)row.transform;
        rect.SetParent(card, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        float qualityRowY = qualityLabel != null ? qualityLabel.rectTransform.anchoredPosition.y : -576f;
        rect.anchoredPosition = new Vector2(40f, qualityRowY - 48f);
        rect.sizeDelta = new Vector2(560f, 40f);
        row.GetComponent<Image>().color = Color.clear;

        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = new Vector2(-44f, 0f);
        if (qualityLabel != null) label.font = qualityLabel.font;
        label.text = "Mode Demo (2–3 Menit)";
        label.fontSize = 19f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        var box = new GameObject("Kotak", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        box.rectTransform.SetParent(rect, false);
        box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = new Vector2(1f, 0.5f);
        box.rectTransform.anchoredPosition = Vector2.zero;
        box.rectTransform.sizeDelta = new Vector2(32f, 32f);
        box.color = new Color(0.20f, 0.30f, 0.33f);
        box.raycastTarget = false;

        var check = new GameObject("Tanda", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        check.rectTransform.SetParent(box.transform, false);
        check.rectTransform.sizeDelta = new Vector2(20f, 20f);
        check.color = new Color(0.24f, 0.86f, 0.52f);
        check.raycastTarget = false;

        var toggle = row.GetComponent<Toggle>();
        toggle.targetGraphic = box;
        toggle.graphic = check;
        return toggle;
    }

    void RefreshDemoModeToggle() => demoModeToggle.SetIsOnWithoutNotify(GameSettings.DemoMode);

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

    // Three named presets mapped onto the project's quality levels, so every step changes something.
    static readonly string[] PresetNames = { "Rendah", "Sedang", "Tinggi" };
    static int PresetLevel(int preset)
    {
        int last = QualitySettings.names.Length - 1;
        return preset == 0 ? Mathf.Min(1, last) : preset == 1 ? (last + 1) / 2 : last; // 6 levels: 1, 3, 5
    }
    static int CurrentPreset()
    {
        int level = GameSettings.Quality, best = 0;
        for (int i = 1; i < PresetNames.Length; i++)
            if (Mathf.Abs(PresetLevel(i) - level) < Mathf.Abs(PresetLevel(best) - level)) best = i;
        return best;
    }
    static string QualityName(int level) => PresetNames[CurrentPreset()];

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (settingsPanel.activeSelf) { CloseSettings(); return; }
        if (HomeScreenManager.IsAtHome) return;
        if (!IsPaused && (EnergyCodexUI.IsOpen || TechTreeUI.IsOpen || PrestigeUI.IsOpen || EnergyQuizUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen)) return;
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
    public void CloseSettings() { Click(); settingsPanel.SetActive(false); if (!HomeScreenManager.IsAtHome && pausePanel != null) pausePanel.SetActive(true); PlayerPrefs.Save(); }

    public void QualityPrev() { GameSettings.Quality = PresetLevel(Mathf.Max(0, CurrentPreset() - 1)); Click(); RefreshLabels(); }
    public void QualityNext() { GameSettings.Quality = PresetLevel(Mathf.Min(PresetNames.Length - 1, CurrentPreset() + 1)); Click(); RefreshLabels(); }

    public void RestartFromPause()
    {
        IsPaused = false;
        AudioListener.pause = false;
        FindObjectOfType<HUDManager>().RestartGame();
    }

    public void Quit()
    {
        Click();
        PlayerPrefs.Save();
        IsPaused = false;
        AudioListener.pause = false;
        HomeScreenManager.ExitToHomeScreen();
    }

    // UI click plays even while paused (AudioListener.pause would mute it otherwise).
    void Click()
    {
        // Drop UI focus so the clicked button doesn't stay highlighted on the next screen.
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        if (clickClip == null) return;
        var src = TycoonManager.Instance != null ? TycoonManager.Instance.sfxSource : null;
        if (src == null) return;
        src.ignoreListenerPause = true;
        src.PlayOneShot(clickClip);
    }

    void OnDestroy()
    {
        GameSettings.DemoModeChanged -= RefreshDemoModeToggle;
        IsPaused = false;
        AudioListener.pause = false;
    }
}
