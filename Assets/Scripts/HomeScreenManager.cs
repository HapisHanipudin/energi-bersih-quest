using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Manages the in-scene Homescreen overlay, scenic orbiting island camera,
// Main Menu actions (Continue / New Game / Load / Stages / Achievements / Profile / Options / About / Credits / Quit),
// and smooth transition into first-person gameplay.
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
    public UnityEngine.UI.Button continueButton;
    public UnityEngine.UI.Button newGameButton;
    public UnityEngine.UI.Button resetProgressButton;
    public UnityEngine.UI.Button loadGameButton;
    public UnityEngine.UI.Button levelsButton;
    public UnityEngine.UI.Button achievementsButton;
    public UnityEngine.UI.Button profileButton;
    public UnityEngine.UI.Button aboutButton;
    public UnityEngine.UI.Button settingsButton;
    public UnityEngine.UI.Button creditsButton;
    public UnityEngine.UI.Button quitButton;
    public UnityEngine.UI.Button aboutCloseButton;

    // Legacy alias kept for compatibility with older callers
    public UnityEngine.UI.Button playButton { get => newGameButton; set => newGameButton = value; }

    [Header("Live Displays")]
    public TMP_Text homeWeatherText;
    public TMP_Text profileChipText;

    [Header("Audio")]
    public AudioClip clickClip;

    [Header("Scenic Orbit Camera")]
    public Vector3 orbitTarget = new Vector3(-4f, 2f, 2f);
    public float orbitRadius = 35f;
    public float orbitHeight = 15.5f;
    public float orbitSpeedDeg = 5.5f;
    public float transitionDuration = 0.6f;

    private static readonly string[] GameplayHudNames =
    {
        "CoinCard",
        "ProgressCard",
        "MissionPill",
        "WeatherCard",
        "Crosshair",
        "ControlsHint",
        "QuickActionsBar"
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

        if (homePanel == null || homePanel.transform.Find("HomeHeroCard/ContinueButton") == null ||
            homePanel.transform.Find("HomeHeroCard/ResetProgressButton") == null)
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

        if (GameProgressManager.Instance != null)
            GameProgressManager.Instance.OnProgressUpdated += RefreshHomeSummary;

        RefreshWeather();
        RefreshHomeSummary();

        if (IsAtHome)
        {
            EnterHomeState();
        }
        else
        {
            if (homePanel != null) homePanel.SetActive(false);
            if (aboutPanel != null) aboutPanel.SetActive(false);
            SetGameplayHudVisible(true);
            GetComponent<HUDManager>()?.RefreshHintVisibility();
        }
    }

    void Update()
    {
        if (!IsAtHome || isTransitioning || FeatureUIManager.IsBlockingGameplay) return;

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
        if (GameProgressManager.Instance != null)
            GameProgressManager.Instance.OnProgressUpdated -= RefreshHomeSummary;

        if (Instance == this)
        {
            Instance = null;
            IsAtHome = false;
        }
    }

    public void StartGame()
    {
        if (!IsAtHome || isTransitioning) return;
        TycoonManager.Instance?.ApplyStartingBalance();
        PlayClick();
        StartCoroutine(TransitionToGameplay());
    }

    public void ContinueGame()
    {
        if (!IsAtHome || isTransitioning) return;
        var pm = GameProgressManager.Instance;
        if (pm != null)
        {
            int latest = pm.GetMostRecentSlotIndex();
            if (latest >= 0)
            {
                PlayClick();
                pm.LoadFromSlot(latest);
                return;
            }
        }
        StartGame();
    }

    public void OpenNewGame()
    {
        if (!IsAtHome || isTransitioning) return;
        if (FeatureUIManager.Instance != null)
            FeatureUIManager.Instance.OpenNewGame();
        else
            StartGame();
    }

    public void ResetAllProgress()
    {
        if (!IsAtHome || isTransitioning) return;
        if (FeatureUIManager.Instance != null)
        {
            FeatureUIManager.Instance.ShowConfirm(
                GameSettings.Tr("Reset Semua Progres?", "Reset All Progress?"),
                GameSettings.Tr(
                    "Semua data save, level, bintang, pencapaian (achievement), lencana, dan profil akan dihapus dan kembali kosong dari awal. Lanjutkan?",
                    "All saves, levels, stars, achievements, badges, and profile data will be erased back to zero. Continue?"),
                ExecuteResetProgress);
            return;
        }
        ExecuteResetProgress();
    }

    void ExecuteResetProgress()
    {
        PlayClick();
        GameProgressManager.Instance?.ClearAllProgressData();
        RefreshHomeSummary();
        ExitToHomeScreen();
    }

    public void OpenLoadGame()
    {
        if (!IsAtHome || isTransitioning) return;
        FeatureUIManager.Instance?.OpenSaveLoad(false);
    }

    public void OpenLevels()
    {
        if (!IsAtHome || isTransitioning) return;
        FeatureUIManager.Instance?.OpenLevelSelect();
    }

    public void OpenAchievements()
    {
        if (!IsAtHome || isTransitioning) return;
        FeatureUIManager.Instance?.OpenAchievements();
    }

    public void OpenProfile()
    {
        if (!IsAtHome || isTransitioning) return;
        FeatureUIManager.Instance?.OpenProfile();
    }

    public void OpenCredits()
    {
        if (!IsAtHome || isTransitioning) return;
        FeatureUIManager.Instance?.OpenCredits();
    }

    public void OpenAbout()
    {
        if (!IsAtHome || isTransitioning || aboutPanel == null) return;
        PlayClick();
        aboutPanel.transform.SetAsLastSibling();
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
        if (FeatureUIManager.Instance != null)
        {
            FeatureUIManager.Instance.OpenSettings();
            return;
        }
        if (pauseMenu != null && pauseMenu.settingsPanel != null)
        {
            PlayClick();
            pauseMenu.settingsPanel.SetActive(true);
        }
    }

    public void QuitGame()
    {
        if (FeatureUIManager.Instance != null)
        {
            FeatureUIManager.Instance.ShowConfirm(
                GameSettings.Tr("Keluar Game?", "Quit Game?"),
                GameSettings.Tr("Yakin ingin keluar dari Energi Bersih Quest?", "Are you sure you want to quit Energi Bersih Quest?"),
                ExecuteQuit);
            return;
        }
        ExecuteQuit();
    }

    void ExecuteQuit()
    {
        PlayClick();
        PlayerPrefs.Save();
        GameProgressManager.Instance?.SaveProfile();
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
        RefreshHomeSummary();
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
        GetComponent<HUDManager>()?.RefreshHintVisibility();

        if (playerController != null)
            playerController.SetInputEnabled(true);
    }

    public void RefreshCacheAfterHudBuild()
    {
        CacheGameplayHudObjects();
        if (IsAtHome) SetGameplayHudVisible(false);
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

    void RefreshHomeSummary()
    {
        if (!IsAtHome) return;
        var pm = GameProgressManager.Instance;
        if (pm == null) return;

        bool hasSave = pm.HasAnySave();
        if (continueButton != null)
        {
            continueButton.interactable = hasSave;
            var lbl = continueButton.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
            {
                if (hasSave)
                {
                    var latest = pm.ReadSaveSlot(pm.GetMostRecentSlotIndex());
                    lbl.text = $"LANJUTKAN ({Mathf.RoundToInt(latest.cleanEnergyPercent)}%)";
                }
                else
                {
                    lbl.text = "LANJUTKAN (BELUM ADA SAVE)";
                }
            }
        }

        if (loadGameButton != null)
            loadGameButton.interactable = hasSave;

        if (profileChipText != null)
        {
            profileChipText.text = $"<b>{pm.Profile.playerName}</b>  |  Lv.{pm.GetPlayerLevel()}  |  {pm.GetTotalStars()}/15 bintang  |  {pm.GetUnlockedAchievementCount()}/7";
        }
    }

    void RefreshWeather()
    {
        if (homeWeatherText == null) return;
        var ws = WeatherService.Instance;
        if (ws == null)
        {
            homeWeatherText.text = "<b>CUACA REALTIME</b>\nMemuat data Open-Meteo...";
            return;
        }

        string status = ws.isOnlineData
            ? "<color=#1C4F12>LIVE</color>"
            : "<color=#9A5800>OFFLINE</color>";

        homeWeatherText.text =
            $"<b>CUACA {ws.locationName.ToUpperInvariant()}</b>   {status}\n" +
            $"Radiasi <b>{ws.currentRadiationWm2:F0}</b> W/m²  ·  Angin <b>{ws.currentWindMs:F1}</b> m/s  ·  Awan <b>{ws.currentCloudCover:F0}</b>%\n" +
            $"Efisiensi Surya <b>{ws.solarMultiplier:F2}x</b>  ·  Angin <b>{ws.windMultiplier:F2}x</b>";
    }

    void WireButtons()
    {
        BindButton(continueButton, ContinueGame);
        BindButton(newGameButton, OpenNewGame);
        BindButton(resetProgressButton, ResetAllProgress);
        BindButton(loadGameButton, OpenLoadGame);
        BindButton(levelsButton, OpenLevels);
        BindButton(achievementsButton, OpenAchievements);
        BindButton(profileButton, OpenProfile);
        BindButton(aboutButton, OpenAbout);
        BindButton(settingsButton, OpenSettings);
        BindButton(creditsButton, OpenCredits);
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
        TMP_FontAsset font = null;
        TMP_FontAsset fontBold = null;

        foreach (var tmp in GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp.font == null) continue;
            if (fontBold == null && tmp.font.name.Contains("ExtraBold")) fontBold = tmp.font;
            else if (font == null && tmp.font.name.Contains("Medium")) font = tmp.font;
        }

        BuildUI(this, transform, null, null, font, fontBold);
    }

    // Shared UI builder used by both Runtime bootstrap and Editor HudStyler.
    public static void BuildUI(
        HomeScreenManager mgr,
        Transform canvasRoot,
        Sprite rounded,
        Sprite circle,
        TMP_FontAsset font,
        TMP_FontAsset fontBold)
    {
        if (mgr == null || canvasRoot == null) return;
        ThemeUI.EnsureAssets(font, fontBold);

        DestroyExistingChild(canvasRoot, "HomePanel");
        DestroyExistingChild(canvasRoot, "AboutPanel");

        // --- Full-screen HomePanel ---
        var homeRt = ThemeUI.CreateOverlay("HomePanel", canvasRoot, ThemeUI.Colors.ScrimHome, true);
        var cg = homeRt.gameObject.AddComponent<CanvasGroup>();
        mgr.homePanel = homeRt.gameObject;
        mgr.homeCanvasGroup = cg;

        // --- Left Hero Card (Warm Cream + Green Ribbon) ---
        var hero = ThemeUI.CreateCard("HomeHeroCard", homeRt, new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(580f, 800f), false);
        hero.pivot = new Vector2(0f, 0.5f);
        hero.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

        var ribbon = ThemeUI.CreateSlicedBox("HomeRibbon", hero, ThemeUI.RibbonSprite, ThemeUI.Colors.GreenRibbon,
            new Vector2(0.5f, 1f), new Vector2(0f, 14f), new Vector2(340f, 52f));
        ribbon.pivot = new Vector2(0.5f, 1f);
        var ribbonTxt = ThemeUI.CreateLabel("RibbonText", ribbon, "MISI SDG 7 · ENERGI BERSIH", 17f, FontStyles.Bold,
            ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(320f, 40f));
        ThemeUI.AddTextShadow(ribbonTxt);

        // Title
        var titleTop = ThemeUI.CreateLabel("TitleTop", hero, "ENERGI BERSIH", 46f, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(40f, -66f), new Vector2(500f, 54f));
        titleTop.rectTransform.pivot = new Vector2(0f, 1f);

        var titleSub = ThemeUI.CreateLabel("TitleBottom", hero, "QUEST", 52f, FontStyles.Bold, ThemeUI.Colors.GreenDark,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(40f, -116f), new Vector2(500f, 60f));
        titleSub.rectTransform.pivot = new Vector2(0f, 1f);
        titleSub.characterSpacing = 4f;

        var desc = ThemeUI.CreateLabel("HeroSubtitle", hero,
            "Bangun pembangkit surya, angin, dan mikrohidro untuk menggantikan PLTU batu bara di desa pesisir.",
            16f, FontStyles.Normal, ThemeUI.Colors.TextMuted, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(40f, -184f), new Vector2(500f, 54f));
        desc.rectTransform.pivot = new Vector2(0f, 1f);
        desc.lineSpacing = 6f;

        // Profile Quick Chip
        var profChip = ThemeUI.CreateCard("ProfileChip", hero, new Vector2(0.5f, 1f), new Vector2(0f, -246f), new Vector2(500f, 44f), true);
        profChip.pivot = new Vector2(0.5f, 1f);
        mgr.profileChipText = ThemeUI.CreateLabel("ProfileChipText", profChip, "Eko-Pionir  |  Lv.1  |  0/15 bintang", 15f, FontStyles.Bold,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(472f, 36f));

        // Primary Menu Buttons Stack
        mgr.continueButton = ThemeUI.CreateGlossyButton("ContinueButton", hero, "LANJUTKAN",
            new Vector2(0.5f, 1f), new Vector2(0f, -304f), new Vector2(500f, 54f), ThemeUI.ButtonRole.Primary, null, 20f);
        mgr.continueButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

        mgr.newGameButton = ThemeUI.CreateGlossyButton("NewGameButton", hero, "MULAI BARU (NEW GAME)",
            new Vector2(0.5f, 1f), new Vector2(0f, -368f), new Vector2(500f, 52f), ThemeUI.ButtonRole.Primary, null, 19f);
        mgr.newGameButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

        mgr.resetProgressButton = ThemeUI.CreateGlossyButton("ResetProgressButton", hero, "RESET PROGRES (DARI AWAL)",
            new Vector2(0.5f, 1f), new Vector2(0f, -430f), new Vector2(500f, 46f), ThemeUI.ButtonRole.Danger, null, 17f);
        mgr.resetProgressButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

        mgr.loadGameButton = ThemeUI.CreateGlossyButton("LoadGameButton", hero, "MUAT GAME (LOAD)",
            new Vector2(0f, 1f), new Vector2(40f, -490f), new Vector2(242f, 48f), ThemeUI.ButtonRole.Secondary, null, 17f);
        mgr.loadGameButton.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

        mgr.levelsButton = ThemeUI.CreateGlossyButton("LevelsButton", hero, "PILIH TAHAP",
            new Vector2(1f, 1f), new Vector2(-40f, -490f), new Vector2(242f, 48f), ThemeUI.ButtonRole.Secondary, null, 17f);
        mgr.levelsButton.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

        mgr.aboutButton = ThemeUI.CreateGlossyButton("AboutButton", hero, "CARA MAIN",
            new Vector2(0f, 1f), new Vector2(40f, -550f), new Vector2(242f, 46f), ThemeUI.ButtonRole.Secondary, null, 17f);
        mgr.aboutButton.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

        mgr.settingsButton = ThemeUI.CreateGlossyButton("SettingsButton", hero, "PENGATURAN",
            new Vector2(1f, 1f), new Vector2(-40f, -550f), new Vector2(242f, 46f), ThemeUI.ButtonRole.Secondary, null, 17f);
        mgr.settingsButton.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

        // Bottom circular icon row matching PNG (Achievements, Profile, Credits, Quit)
        float iconY = 66f;
        mgr.achievementsButton = CreateLabeledMiniIcon(hero, "AchIconBtn", ThemeIcons.IconKind.Trophy, "Pencapaian", -174f, iconY, ThemeUI.ButtonRole.Primary);
        mgr.profileButton = CreateLabeledMiniIcon(hero, "ProfIconBtn", ThemeIcons.IconKind.User, "Profil", -58f, iconY, ThemeUI.ButtonRole.Primary);
        mgr.creditsButton = CreateLabeledMiniIcon(hero, "CredIconBtn", ThemeIcons.IconKind.Star, "Kredit", 58f, iconY, ThemeUI.ButtonRole.Secondary);
        mgr.quitButton = CreateLabeledMiniIcon(hero, "QuitIconBtn", ThemeIcons.IconKind.Cross, "Keluar", 174f, iconY, ThemeUI.ButtonRole.Danger);

        var footer = ThemeUI.CreateLabel("HeroFooter", hero, "<b>WASD</b> Gerak  ·  <b>Shift</b> Lari  ·  <b>U</b> Upgrade  ·  <b>M</b> Misi  ·  <b>F5</b> Save",
            13f, FontStyles.Normal, ThemeUI.Colors.TextMuted, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(520f, 24f));
        footer.rectTransform.pivot = new Vector2(0.5f, 0f);

        // --- Top-Right Live Weather Card (Warm Cream) ---
        var weatherCard = ThemeUI.CreateCard("HomeWeatherCard", homeRt, new Vector2(1f, 1f), new Vector2(-44f, -38f), new Vector2(530f, 118f), false);
        weatherCard.pivot = new Vector2(1f, 1f);
        mgr.homeWeatherText = ThemeUI.CreateLabel("HomeWeatherText", weatherCard, "Memuat cuaca Depok...", 16f, FontStyles.Normal,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(484f, 88f));
        mgr.homeWeatherText.rectTransform.pivot = new Vector2(0f, 1f);
        mgr.homeWeatherText.lineSpacing = 8f;

        // --- Bottom-Right Energy Pillars Strip ---
        var pillarsCard = ThemeUI.CreateCard("HomePillarsCard", homeRt, new Vector2(1f, 0f), new Vector2(-44f, 38f), new Vector2(630f, 112f), false);
        pillarsCard.pivot = new Vector2(1f, 0f);
        CreatePillarItem(pillarsCard, "PillarSolar", "Panel Surya", "Radiasi matahari", ThemeIcons.IconKind.Sun, ThemeUI.Colors.SolarGold, 22f);
        CreatePillarItem(pillarsCard, "PillarWind", "Turbin Angin", "Kecepatan angin", ThemeIcons.IconKind.Wind, ThemeUI.Colors.WindGreen, 222f);
        CreatePillarItem(pillarsCard, "PillarHydro", "Mikrohidro", "Aliran sungai", ThemeIcons.IconKind.Drop, ThemeUI.Colors.HydroBlue, 422f);

        // --- Modal: AboutPanel ("Cara Bermain") ---
        var aboutOverlay = ThemeUI.CreateOverlay("AboutPanel", canvasRoot, ThemeUI.Colors.OverlayDim, true);
        mgr.aboutPanel = aboutOverlay.gameObject;
        var aboutCard = ThemeUI.CreateRibbonCard("AboutCard", aboutOverlay, "CARA BERMAIN", new Vector2(960f, 620f), 320f, () => mgr.CloseAbout());

        var aboutLead = ThemeUI.CreateLabel("AboutLead", aboutCard,
            "Capai 100% energi terbarukan untuk memadamkan PLTU batu bara dan menerangi seluruh desa.",
            18f, FontStyles.Bold, ThemeUI.Colors.TextMuted, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(860f, 34f));
        aboutLead.rectTransform.pivot = new Vector2(0.5f, 1f);

        CreateStepCard(aboutCard, "StepCard_1", "01", "Kumpulkan EcoCoin",
            "Kunjungi Collector Energi di plaza pusat atau ambil Energy Orb biru yang tersebar di sekitar pulau.",
            ThemeIcons.IconKind.Coin, ThemeUI.Colors.SolarGold, 44f);
        CreateStepCard(aboutCard, "StepCard_2", "02", "Bangun Pembangkit",
            "Injak Pad Hijau untuk membangun Panel Surya, Turbin Angin, Kincir Mikrohidro, hingga Smart Grid.",
            ThemeIcons.IconKind.Bolt, ThemeUI.Colors.WindGreen, 344f);
        CreateStepCard(aboutCard, "StepCard_3", "03", "Pantau & Upgrade",
            "Cuaca Open-Meteo memengaruhi efisiensi energi secara langsung. Tekan U untuk Upgrade teknologi hijau!",
            ThemeIcons.IconKind.Sun, ThemeUI.Colors.HydroBlue, 644f);

        var ctrlBar = ThemeUI.CreateCard("AboutControlsBar", aboutCard, new Vector2(0.5f, 0f), new Vector2(0f, 102f), new Vector2(872f, 54f), true);
        ctrlBar.pivot = new Vector2(0.5f, 0f);
        ThemeUI.CreateLabel("AboutControlsText", ctrlBar,
            "<b>Kontrol:</b>  WASD Gerak  ·  Shift Lari  ·  Space Lompat  ·  U Upgrades  ·  M Log Misi  ·  F5 Save  ·  Esc Jeda",
            16f, FontStyles.Normal, ThemeUI.Colors.TextDark, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 42f));

        mgr.aboutCloseButton = ThemeUI.CreateGlossyButton("AboutCloseButton", aboutCard, "MENGERTI, TUTUP",
            new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(300f, 54f), ThemeUI.ButtonRole.Primary, null, 19f);
        mgr.aboutCloseButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        aboutOverlay.gameObject.SetActive(false);

        KeepOverlayOnTop(canvasRoot, "PausePanel");
        KeepOverlayOnTop(canvasRoot, "SettingsPanel");
    }

    static UnityEngine.UI.Button CreateLabeledMiniIcon(
        Transform parent, string name, ThemeIcons.IconKind icon, string caption, float x, float y, ThemeUI.ButtonRole role)
    {
        var btn = ThemeUI.CreateIconButton(name, parent, icon, new Vector2(0.5f, 0f), new Vector2(x, y + 20f), 54f, role, null);
        btn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        var cap = ThemeUI.CreateLabel("Cap", parent, caption, 13f, FontStyles.Bold, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(x, y - 4f), new Vector2(100f, 22f));
        cap.rectTransform.pivot = new Vector2(0.5f, 0f);
        return btn;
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
        RectTransform parent, string name, string title, string sub, ThemeIcons.IconKind icon, Color badgeColor, float x)
    {
        var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent, false);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0f, 0.5f);
        box.anchoredPosition = new Vector2(x, 0f);
        box.sizeDelta = new Vector2(190f, 70f);

        var badge = ThemeUI.CreateCircleBadge("Badge", box, badgeColor, new Vector2(0f, 0.5f), new Vector2(0f, 0f), 42f);
        badge.rectTransform.pivot = new Vector2(0f, 0.5f);
        ThemeUI.CreateIcon("Icon", badge.transform, icon, ThemeUI.Colors.TextWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));

        var t = ThemeUI.CreateLabel("Title", box, title, 16f, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(52f, -8f), new Vector2(138f, 24f));
        t.rectTransform.pivot = new Vector2(0f, 1f);

        var s = ThemeUI.CreateLabel("Sub", box, sub, 13f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(52f, -36f), new Vector2(138f, 24f));
        s.rectTransform.pivot = new Vector2(0f, 1f);
    }

    static void CreateStepCard(
        RectTransform parent, string name, string num, string title, string body,
        ThemeIcons.IconKind icon, Color accent, float x)
    {
        var card = ThemeUI.CreateCard(name, parent, new Vector2(0f, 1f), new Vector2(x, -124f), new Vector2(272f, 296f), true);
        card.pivot = new Vector2(0f, 1f);

        var badge = ThemeUI.CreateCircleBadge("Badge", card, accent, new Vector2(0f, 1f), new Vector2(22f, -22f), 50f);
        badge.rectTransform.pivot = new Vector2(0f, 1f);
        ThemeUI.CreateIcon("Icon", badge.transform, icon, ThemeUI.Colors.TextWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));

        var numLbl = ThemeUI.CreateLabel("StepNum", card, $"LANGKAH {num}", 13f, FontStyles.Bold, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(84f, -34f), new Vector2(160f, 26f));
        numLbl.rectTransform.pivot = new Vector2(0f, 1f);

        var t = ThemeUI.CreateLabel("StepTitle", card, title, 20f, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(22f, -88f), new Vector2(228f, 34f));
        t.rectTransform.pivot = new Vector2(0f, 1f);

        var b = ThemeUI.CreateLabel("StepBody", card, body, 15f, FontStyles.Normal, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(22f, -128f), new Vector2(228f, 148f));
        b.rectTransform.pivot = new Vector2(0f, 1f);
        b.lineSpacing = 8f;
    }
}
