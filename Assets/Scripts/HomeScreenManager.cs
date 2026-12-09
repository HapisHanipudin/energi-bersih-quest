using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Manages the in-scene Homescreen overlay, scenic orbiting island camera,
// "Tentang & Cara Main" modal, and smooth transition into first-person gameplay.
public class HomeScreenManager : MonoBehaviour
{
    public static HomeScreenManager Instance { get; private set; }
    public static bool IsAtHome { get; private set; }

    private static bool skipHomeOnNextLoad = false;

    [Header("Panels & Groups")]
    public GameObject homePanel;
    public GameObject aboutPanel;
    public CanvasGroup homeCanvasGroup;

    [Header("Buttons")]
    public UnityEngine.UI.Button playButton;
    public UnityEngine.UI.Button aboutButton;
    public UnityEngine.UI.Button settingsButton;
    public UnityEngine.UI.Button quitButton;
    public UnityEngine.UI.Button aboutCloseButton;

    [Header("Live Weather Display")]
    public TMP_Text homeWeatherText;

    [Header("Audio")]
    public AudioClip clickClip;

    [Header("Scenic Orbit Camera")]
    public Vector3 orbitTarget = new Vector3(-4f, 2f, 2f);
    public float orbitRadius = 35f;
    public float orbitHeight = 15.5f;
    public float orbitSpeedDeg = 5.5f;
    public float transitionDuration = 0.6f;

    // Color tokens matching HudStyler visual direction
    public static class Palette
    {
        public static readonly Color Panel = new Color(0.06f, 0.11f, 0.14f, 0.86f);
        public static readonly Color PanelSolid = new Color(0.06f, 0.11f, 0.14f, 0.96f);
        public static readonly Color CardInset = new Color(1f, 1f, 1f, 0.06f);
        public static readonly Color Scrim = new Color(0.02f, 0.06f, 0.09f, 0.36f);
        public static readonly Color OverlayDim = new Color(0.02f, 0.05f, 0.06f, 0.72f);
        public static readonly Color TextPrimary = new Color(0.96f, 0.97f, 0.96f, 1f);
        public static readonly Color TextMuted = new Color(0.66f, 0.74f, 0.77f, 1f);
        public static readonly Color TextBody = new Color(0.82f, 0.88f, 0.90f, 1f);
        public static readonly Color Green = new Color(0.24f, 0.86f, 0.52f, 1f);
        public static readonly Color GreenDark = new Color(0.03f, 0.18f, 0.10f, 1f);
        public static readonly Color Gold = new Color(1f, 0.79f, 0.24f, 1f);
        public static readonly Color Cyan = new Color(0.29f, 0.66f, 0.91f, 1f);
        public static readonly Color Track = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color SecondaryBtn = new Color(1f, 1f, 1f, 0.18f);
        public static readonly Color SubtleBtn = new Color(1f, 1f, 1f, 0.10f);
    }

    private static readonly string[] GameplayHudNames =
    {
        "CoinCard",
        "ProgressCard",
        "MissionPill",
        "WeatherCard",
        "Crosshair",
        "ControlsHint"
    };

    private readonly List<GameObject> gameplayHudObjects = new List<GameObject>();
    private PlayerController playerController;
    private PauseMenu pauseMenu;
    private Transform camTransform;
    private Vector3 savedCamLocalPos;
    private Quaternion savedCamLocalRot;
    private bool camStateSaved;
    private float orbitAngleDeg = -35f;
    private bool isTransitioning;

    // Auto-bootstrap whenever a gameplay scene loads even if the Editor menu builder hasn't been run yet.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterBootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindObjectOfType<HomeScreenManager>() != null) return;
        var hud = FindObjectOfType<HUDManager>();
        if (hud == null) return;
        hud.gameObject.AddComponent<HomeScreenManager>();
    }

    public static void SkipHomeOnNextLoad()
    {
        skipHomeOnNextLoad = true;
    }

    public static void ExitToHomeScreen()
    {
        skipHomeOnNextLoad = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
            SceneManager.LoadScene(activeScene.buildIndex);
        else
            SceneManager.LoadScene(activeScene.name);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (skipHomeOnNextLoad)
        {
            skipHomeOnNextLoad = false;
            IsAtHome = false;
        }
        else
        {
            IsAtHome = true;
        }

        if (homePanel == null)
        {
            BuildRuntimeFromCanvasResources();
        }

        WireButtons();
    }

    void Start()
    {
        playerController = FindObjectOfType<PlayerController>();
        pauseMenu = GetComponent<PauseMenu>();
        if (pauseMenu == null) pauseMenu = FindObjectOfType<PauseMenu>();

        if (clickClip == null && pauseMenu != null)
            clickClip = pauseMenu.clickClip;

        CacheGameplayHudObjects();

        if (playerController != null && playerController.cameraTransform != null)
        {
            camTransform = playerController.cameraTransform;
            savedCamLocalPos = camTransform.localPosition;
            savedCamLocalRot = camTransform.localRotation;
            camStateSaved = true;
        }

        if (TycoonManager.Instance != null)
            TycoonManager.Instance.OnStateChanged += RefreshWeather;

        RefreshWeather();

        if (IsAtHome)
        {
            EnterHomeState();
        }
        else
        {
            if (homePanel != null) homePanel.SetActive(false);
            if (aboutPanel != null) aboutPanel.SetActive(false);
            SetGameplayHudVisible(true);
        }
    }

    void Update()
    {
        if (!IsAtHome || isTransitioning) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (aboutPanel != null && aboutPanel.activeSelf)
            {
                CloseAbout();
            }
        }
    }

    void LateUpdate()
    {
        if (!IsAtHome || isTransitioning || camTransform == null) return;

        orbitAngleDeg = (orbitAngleDeg + orbitSpeedDeg * Time.unscaledDeltaTime) % 360f;
        float rad = orbitAngleDeg * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Sin(rad) * orbitRadius, orbitHeight, Mathf.Cos(rad) * orbitRadius);
        camTransform.position = orbitTarget + offset;
        camTransform.LookAt(orbitTarget, Vector3.up);
    }

    void OnDestroy()
    {
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.OnStateChanged -= RefreshWeather;
        if (Instance == this)
        {
            Instance = null;
            IsAtHome = false;
        }
    }

    public void StartGame()
    {
        if (!IsAtHome || isTransitioning) return;
        PlayClick();
        StartCoroutine(TransitionToGameplay());
    }

    public void OpenAbout()
    {
        if (!IsAtHome || isTransitioning || aboutPanel == null) return;
        PlayClick();
        aboutPanel.SetActive(true);
    }

    public void CloseAbout()
    {
        if (aboutPanel == null) return;
        PlayClick();
        aboutPanel.SetActive(false);
    }

    public void OpenSettings()
    {
        if (!IsAtHome || isTransitioning) return;
        if (pauseMenu != null && pauseMenu.settingsPanel != null)
        {
            PlayClick();
            pauseMenu.settingsPanel.SetActive(true);
        }
    }

    public void QuitGame()
    {
        PlayClick();
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ReturnToHome()
    {
        if (isTransitioning) return;
        PlayClick();
        ExitToHomeScreen();
    }

    void EnterHomeState()
    {
        IsAtHome = true;
        isTransitioning = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (playerController != null)
            playerController.SetInputEnabled(false);
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        SetGameplayHudVisible(false);

        if (homePanel != null) homePanel.SetActive(true);
        if (homeCanvasGroup != null)
        {
            homeCanvasGroup.alpha = 1f;
            homeCanvasGroup.interactable = true;
            homeCanvasGroup.blocksRaycasts = true;
        }
        if (aboutPanel != null) aboutPanel.SetActive(false);
    }

    IEnumerator TransitionToGameplay()
    {
        isTransitioning = true;

        if (aboutPanel != null) aboutPanel.SetActive(false);
        if (homeCanvasGroup != null)
        {
            homeCanvasGroup.interactable = false;
            homeCanvasGroup.blocksRaycasts = false;
        }

        Vector3 startPos = camTransform != null ? camTransform.position : Vector3.zero;
        Quaternion startRot = camTransform != null ? camTransform.rotation : Quaternion.identity;

        Vector3 targetWorldPos = startPos;
        Quaternion targetWorldRot = startRot;
        if (camTransform != null && camStateSaved && camTransform.parent != null)
        {
            targetWorldPos = camTransform.parent.TransformPoint(savedCamLocalPos);
            targetWorldRot = camTransform.parent.rotation * savedCamLocalRot;
        }

        float dur = Mathf.Max(0.15f, transitionDuration);
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / dur);
            if (homeCanvasGroup != null)
                homeCanvasGroup.alpha = 1f - Mathf.Clamp01(k * 1.4f);

            if (camTransform != null && camStateSaved)
            {
                camTransform.position = Vector3.Lerp(startPos, targetWorldPos, k);
                camTransform.rotation = Quaternion.Slerp(startRot, targetWorldRot, k);
            }
            yield return null;
        }

        if (camTransform != null && camStateSaved)
        {
            camTransform.localPosition = savedCamLocalPos;
            camTransform.localRotation = savedCamLocalRot;
        }

        if (homeCanvasGroup != null) homeCanvasGroup.alpha = 0f;
        if (homePanel != null) homePanel.SetActive(false);

        IsAtHome = false;
        isTransitioning = false;

        SetGameplayHudVisible(true);

        if (playerController != null)
            playerController.SetInputEnabled(true);
    }

    void CacheGameplayHudObjects()
    {
        gameplayHudObjects.Clear();
        for (int i = 0; i < GameplayHudNames.Length; i++)
        {
            Transform child = transform.Find(GameplayHudNames[i]);
            if (child != null)
                gameplayHudObjects.Add(child.gameObject);
        }
    }

    void SetGameplayHudVisible(bool visible)
    {
        for (int i = 0; i < gameplayHudObjects.Count; i++)
        {
            if (gameplayHudObjects[i] != null)
                gameplayHudObjects[i].SetActive(visible);
        }
    }

    void RefreshWeather()
    {
        if (homeWeatherText == null) return;
        var ws = WeatherService.Instance;
        if (ws == null)
        {
            homeWeatherText.text =
                "<size=72%><color=#A9BCC4>CUACA REALTIME</color></size>\n" +
                "Memuat data Open-Meteo...";
            return;
        }

        string status = ws.isOnlineData
            ? "<color=#3DDC84>● LIVE</color>"
            : "<color=#FFC93C>● OFFLINE</color>";

        homeWeatherText.text =
            $"<size=72%><color=#A9BCC4>CUACA {ws.locationName.ToUpperInvariant()}</color>   {status}</size>\n" +
            $"Radiasi <b>{ws.currentRadiationWm2:F0}</b> W/m²   ·   Angin <b>{ws.currentWindMs:F1}</b> m/s   ·   Awan <b>{ws.currentCloudCover:F0}</b>%\n" +
            $"<size=80%><color=#A9BCC4>Efisiensi</color>  Surya <color={MultColor(ws.solarMultiplier)}>{ws.solarMultiplier:F2}x</color>   Angin <color={MultColor(ws.windMultiplier)}>{ws.windMultiplier:F2}x</color></size>";
    }

    static string MultColor(float m) => m >= 1.0f ? "#3DDC84" : (m >= 0.9f ? "#FFC93C" : "#FF6B5B");

    void WireButtons()
    {
        BindButton(playButton, StartGame);
        BindButton(aboutButton, OpenAbout);
        BindButton(settingsButton, OpenSettings);
        BindButton(quitButton, QuitGame);
        BindButton(aboutCloseButton, CloseAbout);
    }

    static void BindButton(UnityEngine.UI.Button btn, UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(action);
        btn.onClick.AddListener(action);
    }

    void PlayClick()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);

        if (clickClip == null) return;
        var src = TycoonManager.Instance != null ? TycoonManager.Instance.sfxSource : null;
        if (src == null) return;
        src.ignoreListenerPause = true;
        src.PlayOneShot(clickClip);
    }

    void BuildRuntimeFromCanvasResources()
    {
        Sprite rounded = null;
        Sprite circle = null;
        TMP_FontAsset font = null;
        TMP_FontAsset fontBold = null;

        foreach (var img in GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if (img.sprite == null) continue;
            if (rounded == null && img.sprite.name == "UI_Rounded") rounded = img.sprite;
            else if (circle == null && img.sprite.name == "UI_Circle") circle = img.sprite;
        }

        foreach (var tmp in GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp.font == null) continue;
            if (fontBold == null && tmp.font.name.Contains("ExtraBold")) fontBold = tmp.font;
            else if (font == null && tmp.font.name.Contains("Medium")) font = tmp.font;
        }

        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (fontBold == null) fontBold = font;

        BuildUI(this, transform, rounded, circle, font, fontBold);
    }

    // Shared UI builder used both by Runtime fallback and Editor HudStyler/HomeScreenBuilder.
    public static void BuildUI(
        HomeScreenManager mgr,
        Transform canvasRoot,
        Sprite rounded,
        Sprite circle,
        TMP_FontAsset font,
        TMP_FontAsset fontBold)
    {
        if (mgr == null || canvasRoot == null) return;

        DestroyExistingChild(canvasRoot, "HomePanel");
        DestroyExistingChild(canvasRoot, "AboutPanel");

        // --- Full-screen HomePanel ---
        var homeRt = CreateBox("HomePanel", canvasRoot, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Palette.Scrim, null, false);
        homeRt.anchorMin = Vector2.zero;
        homeRt.anchorMax = Vector2.one;
        homeRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
        var cg = homeRt.gameObject.AddComponent<CanvasGroup>();

        mgr.homePanel = homeRt.gameObject;
        mgr.homeCanvasGroup = cg;

        // --- Left Hero Card ---
        var hero = CreateBox("HomeHeroCard", homeRt, new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(580f, 700f), Palette.Panel, rounded, true);
        hero.pivot = new Vector2(0f, 0.5f);
        hero.anchoredPosition = new Vector2(56f, 0f);

        var accentBar = CreateBox("HeroAccentBar", hero, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f, 0f), Palette.Green, null, false);
        accentBar.anchorMin = new Vector2(0f, 0f);
        accentBar.anchorMax = new Vector2(0f, 1f);
        accentBar.pivot = new Vector2(0f, 0.5f);
        accentBar.sizeDelta = new Vector2(8f, -48f);
        accentBar.anchoredPosition = new Vector2(0f, 0f);

        // SDG 7 pill badge
        var sdgCircle = CreateImg("SdgCircle", hero, circle, Palette.Green, new Vector2(0f, 1f), new Vector2(44f, -44f), new Vector2(44f, 44f));
        sdgCircle.rectTransform.pivot = new Vector2(0f, 1f);
        CreateLabel("SdgNum", sdgCircle.transform, "7", 24f, FontStyles.Bold, Palette.GreenDark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f), font, fontBold);

        var sdgLabel = CreateLabel("SdgKicker", hero, "MISI SDG 7  ·  ENERGI BERSIH", 14f, FontStyles.Bold, Palette.Green, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(102f, -44f), new Vector2(420f, 44f), font, fontBold);
        sdgLabel.rectTransform.pivot = new Vector2(0f, 1f);
        sdgLabel.characterSpacing = 6f;

        // Display Title
        var titleTop = CreateLabel("TitleTop", hero, "ENERGI BERSIH", 50f, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(44f, -108f), new Vector2(500f, 60f), font, fontBold);
        titleTop.rectTransform.pivot = new Vector2(0f, 1f);

        var titleSub = CreateLabel("TitleBottom", hero, "QUEST", 56f, FontStyles.Bold, Palette.Green, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(44f, -162f), new Vector2(500f, 68f), font, fontBold);
        titleSub.rectTransform.pivot = new Vector2(0f, 1f);
        titleSub.characterSpacing = 4f;

        // Subtitle / Story hook
        var desc = CreateLabel(
            "HeroSubtitle",
            hero,
            "Bangun pembangkit surya, angin, dan mikrohidro untuk menggantikan PLTU batu bara di desa pesisir.",
            18f,
            FontStyles.Normal,
            Palette.TextBody,
            TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f),
            new Vector2(44f, -242f),
            new Vector2(492f, 68f),
            font,
            fontBold);
        desc.rectTransform.pivot = new Vector2(0f, 1f);
        desc.lineSpacing = 8f;

        // Divider rule
        var rule = CreateBox("HeroRule", hero, new Vector2(0f, 1f), new Vector2(44f, -326f), new Vector2(492f, 2f), Palette.Track, null, false);
        rule.pivot = new Vector2(0f, 1f);

        // Action Buttons Stack
        mgr.playButton = CreateButton("PlayButton", hero, "Mulai Bermain", new Vector2(0f, 1f), new Vector2(44f, -350f), new Vector2(492f, 64f), ButtonStyle.Primary, rounded, font, fontBold);
        mgr.aboutButton = CreateButton("AboutButton", hero, "Tentang & Cara Main", new Vector2(0f, 1f), new Vector2(44f, -430f), new Vector2(492f, 54f), ButtonStyle.Secondary, rounded, font, fontBold);
        mgr.settingsButton = CreateButton("SettingsButton", hero, "Pengaturan", new Vector2(0f, 1f), new Vector2(44f, -498f), new Vector2(492f, 54f), ButtonStyle.Secondary, rounded, font, fontBold);
        mgr.quitButton = CreateButton("QuitButton", hero, "Keluar", new Vector2(0f, 1f), new Vector2(44f, -566f), new Vector2(492f, 50f), ButtonStyle.Subtle, rounded, font, fontBold);

        // Card footer hint
        var footer = CreateLabel("HeroFooter", hero, "<b>WASD</b> Gerak   ·   <b>Shift</b> Lari   ·   <b>Space</b> Lompat   ·   <b>Esc</b> Menu", 14f, FontStyles.Normal, Palette.TextMuted, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(44f, 28f), new Vector2(492f, 26f), font, fontBold);
        footer.rectTransform.pivot = new Vector2(0f, 0f);

        // --- Top-Right Live Weather Card ---
        var weatherCard = CreateBox("HomeWeatherCard", homeRt, new Vector2(1f, 1f), new Vector2(-48f, -40f), new Vector2(520f, 114f), Palette.Panel, rounded, true);
        weatherCard.pivot = new Vector2(1f, 1f);
        mgr.homeWeatherText = CreateLabel("HomeWeatherText", weatherCard, "Memuat cuaca Depok...", 18f, FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(472f, 84f), font, fontBold);
        mgr.homeWeatherText.rectTransform.pivot = new Vector2(0f, 1f);
        mgr.homeWeatherText.lineSpacing = 10f;

        // --- Bottom-Right Energy Pillars Strip ---
        var pillarsCard = CreateBox("HomePillarsCard", homeRt, new Vector2(1f, 0f), new Vector2(-48f, 40f), new Vector2(630f, 108f), Palette.Panel, rounded, true);
        pillarsCard.pivot = new Vector2(1f, 0f);
        CreatePillarItem(pillarsCard, "PillarSolar", "Panel Surya", "Radiasi matahari", Palette.Gold, 22f, circle, font, fontBold);
        CreatePillarItem(pillarsCard, "PillarWind", "Turbin Angin", "Kecepatan angin", Palette.Green, 222f, circle, font, fontBold);
        CreatePillarItem(pillarsCard, "PillarHydro", "Mikrohidro", "Aliran sungai", Palette.Cyan, 422f, circle, font, fontBold);

        // --- Modal: AboutPanel ("Tentang & Cara Main") ---
        var aboutOverlay = CreateBox("AboutPanel", canvasRoot, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Palette.OverlayDim, null, false);
        aboutOverlay.anchorMin = Vector2.zero;
        aboutOverlay.anchorMax = Vector2.one;
        aboutOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
        mgr.aboutPanel = aboutOverlay.gameObject;

        var aboutCard = CreateBox("AboutCard", aboutOverlay, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 640f), Palette.PanelSolid, rounded, true);

        var aboutKicker = CreateLabel("AboutKicker", aboutCard, "PANDUAN PERMAINAN  ·  SDG 7", 14f, FontStyles.Bold, Palette.Green, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(44f, -36f), new Vector2(600f, 22f), font, fontBold);
        aboutKicker.rectTransform.pivot = new Vector2(0f, 1f);
        aboutKicker.characterSpacing = 8f;

        var aboutTitle = CreateLabel("AboutTitle", aboutCard, "Cara Bermain Energi Bersih Quest", 34f, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(44f, -64f), new Vector2(860f, 46f), font, fontBold);
        aboutTitle.rectTransform.pivot = new Vector2(0f, 1f);

        var aboutLead = CreateLabel("AboutLead", aboutCard, "Capai 100% energi terbarukan untuk memadamkan PLTU batu bara dan menerangi seluruh desa.", 18f, FontStyles.Normal, Palette.TextMuted, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(44f, -118f), new Vector2(872f, 32f), font, fontBold);
        aboutLead.rectTransform.pivot = new Vector2(0f, 1f);

        CreateStepCard(
            aboutCard, "StepCard_1", "01", "Kumpulkan EcoCoin",
            "Kunjungi Collector Energi di plaza pusat atau ambil Energy Orb biru yang tersebar di sekitar pulau.",
            Palette.Gold, 44f, rounded, circle, font, fontBold);

        CreateStepCard(
            aboutCard, "StepCard_2", "02", "Bangun Pembangkit",
            "Injak Pad Hijau untuk membangun Panel Surya, Turbin Angin, Kincir Mikrohidro, hingga Smart Grid.",
            Palette.Green, 344f, rounded, circle, font, fontBold);

        CreateStepCard(
            aboutCard, "StepCard_3", "03", "Pantau Cuaca Nyata",
            "Data cuaca Open-Meteo memengaruhi efisiensi energi surya dan angin secara langsung saat bermain.",
            Palette.Cyan, 644f, rounded, circle, font, fontBold);

        var ctrlBar = CreateBox("AboutControlsBar", aboutCard, new Vector2(0.5f, 0f), new Vector2(0f, 112f), new Vector2(872f, 56f), Palette.CardInset, rounded, true);
        ctrlBar.pivot = new Vector2(0.5f, 0f);
        CreateLabel("AboutControlsText", ctrlBar, "<b>Kontrol:</b>   WASD Gerak   ·   Shift Lari   ·   Space Lompat   ·   Mouse Kamera   ·   Esc Jeda", 17f, FontStyles.Normal, Palette.TextBody, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 44f), font, fontBold);

        mgr.aboutCloseButton = CreateButton("AboutCloseButton", aboutCard, "Mengerti, Tutup", new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(300f, 56f), ButtonStyle.Primary, rounded, font, fontBold);
        mgr.aboutCloseButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        aboutOverlay.gameObject.SetActive(false);

        // Keep PausePanel and SettingsPanel above HomePanel & AboutPanel in draw order.
        KeepOverlayOnTop(canvasRoot, "PausePanel");
        KeepOverlayOnTop(canvasRoot, "SettingsPanel");
    }

    static void KeepOverlayOnTop(Transform canvasRoot, string name)
    {
        var t = canvasRoot.Find(name);
        if (t != null) t.SetAsLastSibling();
    }

    static void DestroyExistingChild(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing == null) return;
        if (Application.isPlaying) Destroy(existing.gameObject);
        else DestroyImmediate(existing.gameObject);
    }

    static void CreatePillarItem(
        RectTransform parent, string name, string title, string sub, Color dotColor, float x,
        Sprite circle, TMP_FontAsset font, TMP_FontAsset fontBold)
    {
        var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent, false);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0f, 0.5f);
        box.anchoredPosition = new Vector2(x, 0f);
        box.sizeDelta = new Vector2(186f, 68f);

        var dot = CreateImg("Dot", box, circle, dotColor, new Vector2(0f, 1f), new Vector2(0f, -10f), new Vector2(14f, 14f));
        dot.rectTransform.pivot = new Vector2(0f, 1f);

        var t = CreateLabel("Title", box, title, 18f, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(24f, -4f), new Vector2(160f, 28f), font, fontBold);
        t.rectTransform.pivot = new Vector2(0f, 1f);

        var s = CreateLabel("Sub", box, sub, 15f, FontStyles.Normal, Palette.TextMuted, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(24f, -34f), new Vector2(160f, 26f), font, fontBold);
        s.rectTransform.pivot = new Vector2(0f, 1f);
    }

    static void CreateStepCard(
        RectTransform parent, string name, string num, string title, string body, Color accent, float x,
        Sprite rounded, Sprite circle, TMP_FontAsset font, TMP_FontAsset fontBold)
    {
        var card = CreateBox(name, parent, new Vector2(0f, 1f), new Vector2(x, -172f), new Vector2(272f, 264f), Palette.CardInset, rounded, true);
        card.pivot = new Vector2(0f, 1f);

        var badge = CreateImg("Badge", card, circle, accent, new Vector2(0f, 1f), new Vector2(22f, -22f), new Vector2(44f, 44f));
        badge.rectTransform.pivot = new Vector2(0f, 1f);
        CreateLabel("BadgeNum", badge.transform, num, 18f, FontStyles.Bold, Palette.GreenDark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f), font, fontBold);

        var t = CreateLabel("StepTitle", card, title, 21f, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(22f, -82f), new Vector2(228f, 34f), font, fontBold);
        t.rectTransform.pivot = new Vector2(0f, 1f);

        var b = CreateLabel("StepBody", card, body, 16f, FontStyles.Normal, Palette.TextBody, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(22f, -122f), new Vector2(228f, 124f), font, fontBold);
        b.rectTransform.pivot = new Vector2(0f, 1f);
        b.lineSpacing = 8f;
    }

    enum ButtonStyle { Primary, Secondary, Subtle }

    static UnityEngine.UI.Button CreateButton(
        string name, Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size,
        ButtonStyle style, Sprite rounded, TMP_FontAsset font, TMP_FontAsset fontBold)
    {
        Color bgColor = style == ButtonStyle.Primary
            ? Palette.Green
            : (style == ButtonStyle.Secondary ? Palette.SecondaryBtn : Palette.SubtleBtn);

        var rt = CreateBox(name, parent, anchor, pos, size, bgColor, rounded, true);
        rt.pivot = anchor;

        var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
        var img = rt.GetComponent<UnityEngine.UI.Image>();
        img.raycastTarget = true;
        btn.targetGraphic = img;

        var colors = btn.colors;
        if (style == ButtonStyle.Primary)
        {
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.86f, 1f, 0.91f, 1f);
            colors.pressedColor = new Color(0.70f, 0.86f, 0.76f, 1f);
        }
        else
        {
            colors.normalColor = new Color(1f, 1f, 1f, 0.75f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.90f, 0.92f, 1f);
        }
        colors.selectedColor = colors.normalColor;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        var nav = btn.navigation;
        nav.mode = UnityEngine.UI.Navigation.Mode.None;
        btn.navigation = nav;

        Color labelColor = style == ButtonStyle.Primary ? Palette.GreenDark : Palette.TextPrimary;
        float fontSize = style == ButtonStyle.Primary ? 22f : 19f;
        CreateLabel("Label", rt, text, fontSize, FontStyles.Bold, labelColor, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size, font, fontBold);
        return btn;
    }

    static RectTransform CreateBox(
        string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
        Color color, Sprite rounded, bool useSprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.color = color;
        if (useSprite && rounded != null)
        {
            img.sprite = rounded;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            float minSide = Mathf.Min(size.x, size.y);
            if (minSide > 0f && minSide < 48f)
                img.pixelsPerUnitMultiplier = 48f / minSide;
        }
        img.raycastTarget = false;
        return rt;
    }

    static UnityEngine.UI.Image CreateImg(
        string name, Transform parent, Sprite sprite, Color color,
        Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = CreateBox(name, parent, anchor, pos, size, color, null, false);
        var img = rt.GetComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Simple;
        img.preserveAspect = true;
        return img;
    }

    static TextMeshProUGUI CreateLabel(
        string name, Transform parent, string text, float sizePx, FontStyles style, Color color,
        TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 size,
        TMP_FontAsset font, TMP_FontAsset fontBold)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var t = go.GetComponent<TextMeshProUGUI>();
        bool bold = (style & FontStyles.Bold) != 0 && fontBold != null;
        if (font != null) t.font = bold ? fontBold : font;
        t.text = text;
        t.fontSize = sizePx;
        t.fontStyle = bold ? (style & ~FontStyles.Bold) : style;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }
}
