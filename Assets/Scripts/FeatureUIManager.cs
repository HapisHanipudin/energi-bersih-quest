using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Coordinates all extended game UI panels (Main Menu modals, Settings, Save/Load,
// Achievements, Profile, Upgrades, Mission Log, Confirm Dialog, Loading Screen,
// FPS Counter, Brightness Overlay, and Achievement Popup Banners).
[DefaultExecutionOrder(-90)]
public class FeatureUIManager : MonoBehaviour
{
    public static FeatureUIManager Instance { get; private set; }

    public static bool IsBlockingGameplay =>
        Instance != null && (Instance.IsAnyModalOpen ||
            (Instance.confirmModal != null && Instance.confirmModal.activeSelf));

    public static bool IsPhaseOverlayOpen =>
        EnergyCodexUI.IsOpen || TechTreeUI.IsOpen || PrestigeUI.IsOpen || IslandTeleportUI.IsOpen ||
        EnergyQuizUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen || PakKadesNPC.IsOpen ||
        ExtendedDisasterManager.IsMitigationOpen || OnboardingUI.IsOpen;

    public bool IsAnyModalOpen { get; private set; }

    private Transform canvasRoot;
    private PlayerController playerController;
    private PauseMenu pauseMenu;

    // Overlays & Modal Roots
    private GameObject settingsModal;
    private GameObject saveLoadModal;
    private GameObject levelSelectModal;
    private GameObject newGameModal;
    private GameObject achievementsModal;
    private GameObject profileModal;
    private GameObject upgradesModal;
    private GameObject missionLogModal;
    private GameObject creditsModal;
    private GameObject confirmModal;
    private GameObject loadingOverlay;

    // Confirm Dialog Widgets
    private TMP_Text confirmTitleText;
    private TMP_Text confirmBodyText;
    private Action confirmAcceptAction;

    // Loading Screen Widgets
    private RectTransform loadingFillRect;
    private TMP_Text loadingTipText;
    private TMP_Text loadingPercentText;

    // Achievement Banner Widgets
    private GameObject achBannerRoot;
    private RectTransform achBannerRt;
    private CanvasGroup achBannerCg;
    private UnityEngine.UI.Image achBannerIcon;
    private TMP_Text achBannerTitle;
    private TMP_Text achBannerDesc;
    private readonly Queue<GameProgressManager.AchievementDef> achQueue = new Queue<GameProgressManager.AchievementDef>();
    private Coroutine achRoutine;

    // Runtime Overlays (Brightness + FPS)
    private UnityEngine.UI.Image brightnessOverlay;
    private GameObject fpsChip;
    private TMP_Text fpsText;
    private float fpsTimer;
    private int fpsFrames;

    // Modal state
    private bool saveModeForSaveLoad = false;
    private Action onModalClosedCallback;
    private string currentActiveModalName;

    // Refresh delegates set by FeatureModals
    internal Action refreshSettingsUI;
    internal Action<bool> refreshSaveLoadUI;
    internal Action refreshLevelSelectUI;
    internal Action refreshNewGameUI;
    internal Action refreshAchievementsUI;
    internal Action refreshProfileUI;
    internal Action refreshUpgradesUI;
    internal Action refreshMissionLogUI;

    private static readonly string[] LoadingTipsId =
    {
        "Tips SDG 7: Panel surya menghasilkan listrik optimal saat radiasi matahari tinggi dan minim awan.",
        "Tips: Kunjungi Collector Energi secara berkala atau ambil Energy Orb untuk modal awal lebih cepat.",
        "Tips: Turbin angin di bukit timur berputar lebih cepat saat kecepatan angin Depok meningkat!",
        "Tips: Tekan U untuk upgrade, J untuk Log Misi, atau M untuk Mitigasi Bencana.",
        "Tips: Tekan F5 kapan saja untuk Quick-Save progres desa energi bersihmu."
    };

    private static readonly string[] LoadingTipsEn =
    {
        "SDG 7 Tip: Solar panels generate peak power when radiation is high and cloud cover is low.",
        "Tip: Visit the Energy Collector regularly or pick up Energy Orbs to boost your EcoCoins.",
        "Tip: The wind turbine on the east hill spins faster with higher real-time wind speed!",
        "Tip: Press U for upgrades, J for the Mission Log, or M for disaster mitigation.",
        "Tip: Press F5 anytime to Quick-Save your clean energy village progress."
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterBootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindObjectOfType<FeatureUIManager>() != null) return;
        var hud = FindObjectOfType<HUDManager>();
        if (hud == null) return;
        hud.gameObject.AddComponent<FeatureUIManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        canvasRoot = transform;
    }

    void Start()
    {
        playerController = FindObjectOfType<PlayerController>();
        pauseMenu = GetComponent<PauseMenu>();
        if (pauseMenu == null) pauseMenu = FindObjectOfType<PauseMenu>();

        BuildAllOverlays();
        ApplyRuntimeVisualSettings();

        GameSettings.OnSettingsChanged += OnSettingsChanged;
        GameSettings.DemoModeChanged += OnDemoModeChanged;
        if (GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.OnAchievementUnlocked += EnqueueAchievementBanner;
            GameProgressManager.Instance.OnQuickToast += ShowInfoToast;
        }
    }

    void OnDestroy()
    {
        GameSettings.OnSettingsChanged -= OnSettingsChanged;
        GameSettings.DemoModeChanged -= OnDemoModeChanged;
        if (GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.OnAchievementUnlocked -= EnqueueAchievementBanner;
            GameProgressManager.Instance.OnQuickToast -= ShowInfoToast;
        }
        if (Instance == this) Instance = null;
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (GameSettings.MuteInBackground)
        {
            GameSettings.IsAppUnfocusedMuted = !hasFocus;
            GameSettings.Apply();
        }
        else if (GameSettings.IsAppUnfocusedMuted)
        {
            GameSettings.IsAppUnfocusedMuted = false;
            GameSettings.Apply();
        }
    }

    void Update()
    {
        UpdateFpsCounter();

        if (loadingOverlay != null && loadingOverlay.activeSelf) return;
        if (IsPhaseOverlayOpen) return;

        // Global modal Esc / PS4 Circle handling
        if (Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetCancelDown())
        {
            if (confirmModal != null && confirmModal.activeSelf)
            {
                CloseConfirm();
                return;
            }
            if (IsAnyModalOpen)
            {
                CloseAllModals();
                return;
            }
        }

        // Gameplay-only hotkeys
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || IsBlockingGameplay) return;
        var tm = TycoonManager.Instance;
        if (tm == null || (tm.hudManager != null && tm.hudManager.IsVictoryOpen)) return;

        if (Input.GetKeyDown(GameSettings.KeyUpgrades) || GamepadInput.GetUpgradeToggleDown())
        {
            if (PowerPlantUpgradeManager.Instance?.HasNearbyUpgradeablePlant() != true)
                OpenUpgrades();
        }
        else if ((Input.GetKeyDown(GameSettings.KeyMissionLog) &&
            (GameSettings.KeyMissionLog != KeyCode.M || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            || GamepadInput.GetMissionLogDown())
        {
            OpenMissionLog();
        }
        else if (Input.GetKeyDown(KeyCode.F5) || GamepadInput.GetQuickSaveDown())
        {
            GameProgressManager.Instance?.QuickSave();
        }
        else if (Input.GetKeyDown(KeyCode.F9))
        {
            ShowConfirm(
                GameSettings.Tr("Muat Quick-Save?", "Load Quick-Save?"),
                GameSettings.Tr("Progres saat ini yang belum disimpan akan diganti dengan data tersimpan terakhir.", "Unsaved current progress will be replaced by the latest save."),
                () => GameProgressManager.Instance?.QuickLoad());
        }
    }

    void BuildAllOverlays()
    {
        ThemeUI.EnsureAssets();

        // Brightness tint overlay (drawn above world, non-blocking)
        var brightRt = ThemeUI.CreateOverlay("BrightnessOverlay", canvasRoot, new Color(0f, 0f, 0f, 0f), false);
        brightnessOverlay = brightRt.GetComponent<UnityEngine.UI.Image>();

        // FPS counter chip (top-left below CoinCard or top-center-right)
        BuildFpsChip();

        // Build all themed modals via FeatureModals
        settingsModal = FeatureModals.BuildSettingsModal(this, canvasRoot);
        levelSelectModal = FeatureModals.BuildLevelSelectModal(this, canvasRoot);
        newGameModal = FeatureModals.BuildNewGameModal(this, canvasRoot);
        saveLoadModal = FeatureModals.BuildSaveLoadModal(this, canvasRoot);
        achievementsModal = FeatureModals.BuildAchievementsModal(this, canvasRoot);
        profileModal = FeatureModals.BuildProfileModal(this, canvasRoot);
        upgradesModal = FeatureModals.BuildUpgradesModal(this, canvasRoot);
        missionLogModal = FeatureModals.BuildMissionLogModal(this, canvasRoot);
        creditsModal = FeatureModals.BuildCreditsModal(this, canvasRoot);

        BuildConfirmDialog();
        BuildAchievementBanner();
        BuildLoadingScreen();

        HideAllModalsImmediate();
    }

    void BuildFpsChip()
    {
        var box = ThemeUI.CreateCard("FpsChip", canvasRoot, new Vector2(1f, 1f), new Vector2(-28f, -270f), new Vector2(130f, 36f), false);
        box.pivot = new Vector2(1f, 1f);
        fpsText = ThemeUI.CreateLabel("FpsText", box, "60 FPS", 15f, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 30f));
        fpsChip = box.gameObject;
        fpsChip.SetActive(GameSettings.ShowFps);
    }

    void BuildConfirmDialog()
    {
        var overlay = ThemeUI.CreateOverlay("ConfirmDialogOverlay", canvasRoot, ThemeUI.Colors.OverlayDim, true);
        confirmModal = overlay.gameObject;

        var card = ThemeUI.CreateRibbonCard("ConfirmCard", overlay, GameSettings.Tr("PERINGATAN", "WARNING"), new Vector2(540f, 320f), 260f, CloseConfirm);
        confirmTitleText = ThemeUI.CreateLabel("ConfirmTitle", card, "", 22f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(460f, 34f));
        confirmTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);

        var bodyBox = ThemeUI.CreateCard("ConfirmBodyBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(460f, 118f), true);
        confirmBodyText = ThemeUI.CreateLabel("ConfirmBody", bodyBox, "", 18f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 100f));

        var acceptBtn = ThemeUI.CreateGlossyButton("AcceptButton", card, GameSettings.Tr("TERIMA", "ACCEPT"),
            new Vector2(0.5f, 0f), new Vector2(-115f, 26f), new Vector2(200f, 52f), ThemeUI.ButtonRole.Primary, OnConfirmAccepted, 20f);
        acceptBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        var declineBtn = ThemeUI.CreateGlossyButton("DeclineButton", card, GameSettings.Tr("BATAL", "DECLINE"),
            new Vector2(0.5f, 0f), new Vector2(115f, 26f), new Vector2(200f, 52f), ThemeUI.ButtonRole.Secondary, CloseConfirm, 20f);
        declineBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        confirmModal.SetActive(false);
    }

    const float AchBannerHiddenY = -96f;
    const float AchBannerVisibleY = -144f;

    void BuildAchievementBanner()
    {
        // "FIRST BLOOD" style banner below ProgressCard at top-center
        var root = new GameObject("AchievementPopupBanner", typeof(RectTransform), typeof(CanvasGroup));
        achBannerRt = root.GetComponent<RectTransform>();
        achBannerRt.SetParent(canvasRoot, false);
        achBannerRt.anchorMin = achBannerRt.anchorMax = achBannerRt.pivot = new Vector2(0.5f, 1f);
        achBannerRt.anchoredPosition = new Vector2(0f, AchBannerVisibleY);
        achBannerRt.sizeDelta = new Vector2(560f, 126f);
        achBannerCg = root.GetComponent<CanvasGroup>();
        achBannerCg.alpha = 0f;

        var banner = ThemeUI.CreateSlicedBox("BannerCard", achBannerRt, ThemeUI.BannerSprite, ThemeUI.Colors.GoldBanner,
            new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(540f, 96f));
        banner.pivot = new Vector2(0.5f, 0f);

        var ribbon = ThemeUI.CreateSlicedBox("AchRibbon", achBannerRt, ThemeUI.RibbonSprite, ThemeUI.Colors.GreenRibbon,
            new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(300f, 42f));
        ribbon.pivot = new Vector2(0.5f, 1f);
        achBannerTitle = ThemeUI.CreateLabel("AchRibbonText", ribbon, "PENCAPAIAN TERBUKA!", 18f, FontStyles.Bold,
            ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(280f, 36f));
        ThemeUI.AddTextShadow(achBannerTitle);

        var iconWell = ThemeUI.CreateCard("IconWell", banner, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(68f, 68f), false);
        iconWell.pivot = new Vector2(0f, 0.5f);
        achBannerIcon = ThemeUI.CreateIcon("TrophyIcon", iconWell, ThemeIcons.IconKind.Trophy, ThemeUI.Colors.GoldBanner,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));

        achBannerDesc = ThemeUI.CreateLabel("AchDesc", banner, "", 18f, FontStyles.Bold, ThemeUI.Colors.TextWhite,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(102f, -2f), new Vector2(420f, 72f));
        achBannerDesc.rectTransform.pivot = new Vector2(0f, 0.5f);
        ThemeUI.AddTextShadow(achBannerDesc);

        achBannerRoot = root;
        achBannerRoot.SetActive(false);
    }

    void BuildLoadingScreen()
    {
        var overlay = ThemeUI.CreateOverlay("LoadingScreenOverlay", canvasRoot, ThemeUI.Colors.CreamPanel, true);
        loadingOverlay = overlay.gameObject;

        var card = ThemeUI.CreateRibbonCard("LoadingCard", overlay, GameSettings.Tr("MEMUAT PULAU", "LOADING ISLAND"), new Vector2(720f, 360f), 320f, null);
        ThemeUI.CreateIcon("SunIcon", card, ThemeIcons.IconKind.Sun, ThemeUI.Colors.SolarGold,
            new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(64f, 64f)).rectTransform.pivot = new Vector2(0.5f, 1f);

        loadingTipText = ThemeUI.CreateLabel("LoadingTip", card, "", 19f, FontStyles.Normal, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(620f, 84f));

        ThemeUI.CreateProgressBar("LoadingBar", card, new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(580f, 32f),
            0f, ThemeUI.Colors.GreenRibbon, out loadingFillRect);
        loadingPercentText = ThemeUI.CreateLabel("LoadingPct", card, "0%", 17f, FontStyles.Bold, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(200f, 28f));

        loadingOverlay.SetActive(false);
    }

    // --- Public Modal APIs ---

    public void OpenSettings(Action onClose = null) => OpenModal(settingsModal, "Settings", () => refreshSettingsUI?.Invoke(), onClose);
    public void OpenLevelSelect(Action onClose = null) => OpenModal(levelSelectModal, "Levels", () => refreshLevelSelectUI?.Invoke(), onClose);
    public void OpenNewGame(Action onClose = null) => OpenModal(newGameModal, "NewGame", () => refreshNewGameUI?.Invoke(), onClose);
    public void OpenSaveLoad(bool isSaveMode, Action onClose = null)
    {
        saveModeForSaveLoad = isSaveMode;
        OpenModal(saveLoadModal, "SaveLoad", () => refreshSaveLoadUI?.Invoke(saveModeForSaveLoad), onClose);
    }
    public void OpenAchievements(Action onClose = null) => OpenModal(achievementsModal, "Achievements", () => refreshAchievementsUI?.Invoke(), onClose);
    public void OpenProfile(Action onClose = null) => OpenModal(profileModal, "Profile", () => refreshProfileUI?.Invoke(), onClose);
    public void OpenUpgrades(Action onClose = null) => OpenModal(upgradesModal, "Upgrades", () => refreshUpgradesUI?.Invoke(), onClose);
    public void OpenMissionLog(Action onClose = null) => OpenModal(missionLogModal, "MissionLog", () => refreshMissionLogUI?.Invoke(), onClose);
    public void OpenCredits(Action onClose = null) => OpenModal(creditsModal, "Credits", null, onClose);

    void OpenModal(GameObject target, string modalName, Action refresh, Action onClose)
    {
        if (target == null || IsPhaseOverlayOpen) return;
        PlayClick();
        HideAllModalsImmediate();

        onModalClosedCallback = onClose;
        currentActiveModalName = modalName;
        IsAnyModalOpen = true;

        target.transform.SetAsLastSibling();
        BringPersistentOverlaysToFront();
        refresh?.Invoke();
        target.SetActive(true);

        if (!HomeScreenManager.IsAtHome && !PauseMenu.IsPaused)
        {
            if (playerController != null) playerController.SetCursorLocked(false);
        }
    }

    public void CloseAllModals()
    {
        PlayClick();
        HideAllModalsImmediate();
        IsAnyModalOpen = false;
        currentActiveModalName = null;

        var cb = onModalClosedCallback;
        onModalClosedCallback = null;
        cb?.Invoke();

        RestoreGameplayCursor();
    }

    void HideAllModalsImmediate()
    {
        if (settingsModal != null) settingsModal.SetActive(false);
        if (levelSelectModal != null) levelSelectModal.SetActive(false);
        if (newGameModal != null) newGameModal.SetActive(false);
        if (saveLoadModal != null) saveLoadModal.SetActive(false);
        if (achievementsModal != null) achievementsModal.SetActive(false);
        if (profileModal != null) profileModal.SetActive(false);
        if (upgradesModal != null) upgradesModal.SetActive(false);
        if (missionLogModal != null) missionLogModal.SetActive(false);
        if (creditsModal != null) creditsModal.SetActive(false);
        if (confirmModal != null) confirmModal.SetActive(false);
    }

    public void ShowConfirm(string title, string message, Action onAccept)
    {
        if (IsPhaseOverlayOpen) return;
        if (confirmModal == null) { onAccept?.Invoke(); return; }
        PlayClick();
        confirmTitleText.text = title;
        confirmBodyText.text = message;
        confirmAcceptAction = onAccept;
        confirmModal.transform.SetAsLastSibling();
        BringPersistentOverlaysToFront();
        confirmModal.SetActive(true);
        if (!HomeScreenManager.IsAtHome && !PauseMenu.IsPaused)
            playerController?.SetCursorLocked(false);
    }

    void OnConfirmAccepted()
    {
        PlayClick();
        var action = confirmAcceptAction;
        confirmAcceptAction = null;
        confirmModal.SetActive(false);
        RestoreGameplayCursor();
        action?.Invoke();
    }

    public void CloseConfirm()
    {
        PlayClick();
        confirmAcceptAction = null;
        if (confirmModal != null) confirmModal.SetActive(false);
        RestoreGameplayCursor();
    }

    void RestoreGameplayCursor()
    {
        if (!IsBlockingGameplay && !HomeScreenManager.IsAtHome && !PauseMenu.IsPaused &&
            (TycoonManager.Instance?.hudManager == null || !TycoonManager.Instance.hudManager.IsVictoryOpen))
            playerController?.SetCursorLocked(true);
    }

    public void RunWithLoadingScreen(Action onReady)
    {
        if (loadingOverlay == null || !isActiveAndEnabled)
        {
            onReady?.Invoke();
            return;
        }
        StartCoroutine(LoadingRoutine(onReady));
    }

    IEnumerator LoadingRoutine(Action onReady)
    {
        HideAllModalsImmediate();
        IsAnyModalOpen = true;
        loadingOverlay.transform.SetAsLastSibling();
        var tips = GameSettings.Language == 1 ? LoadingTipsEn : LoadingTipsId;
        loadingTipText.text = tips[UnityEngine.Random.Range(0, tips.Length)];
        loadingOverlay.SetActive(true);

        const float dur = 0.65f;
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / dur);
            if (loadingFillRect != null) loadingFillRect.anchorMax = new Vector2(p, 1f);
            if (loadingPercentText != null) loadingPercentText.text = $"{Mathf.RoundToInt(p * 100f)}%";
            yield return null;
        }
        if (loadingFillRect != null) loadingFillRect.anchorMax = Vector2.one;
        if (loadingPercentText != null) loadingPercentText.text = "100%";
        yield return new WaitForSecondsRealtime(0.08f);
        onReady?.Invoke();
    }

    // --- Achievement Banner & Quick Toasts ---

    void EnqueueAchievementBanner(GameProgressManager.AchievementDef def)
    {
        if (def == null) return;
        achQueue.Enqueue(def);
        if (achRoutine == null && isActiveAndEnabled)
            achRoutine = StartCoroutine(AchievementBannerLoop());
    }

    IEnumerator AchievementBannerLoop()
    {
        while (achQueue.Count > 0)
        {
            var def = achQueue.Dequeue();
            achBannerTitle.text = def.Title.ToUpperInvariant();
            achBannerDesc.text = def.Desc;
            achBannerIcon.sprite = ThemeIcons.Get(def.icon);
            achBannerRoot.transform.SetAsLastSibling();
            achBannerRoot.SetActive(true);

            // Slide down & fade in below ProgressCard
            for (float t = 0f; t < 0.28f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.28f);
                achBannerCg.alpha = k;
                achBannerRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(AchBannerHiddenY, AchBannerVisibleY, k));
                yield return null;
            }
            achBannerCg.alpha = 1f;
            achBannerRt.anchoredPosition = new Vector2(0f, AchBannerVisibleY);

            yield return new WaitForSecondsRealtime(3.2f);

            for (float t = 0f; t < 0.28f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(1f, 0f, t / 0.28f);
                achBannerCg.alpha = k;
                achBannerRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(AchBannerHiddenY, AchBannerVisibleY, k));
                yield return null;
            }
            achBannerCg.alpha = 0f;
            achBannerRoot.SetActive(false);
        }
        achRoutine = null;
    }

    void ShowInfoToast(string msg)
    {
        var hud = FindObjectOfType<HUDManager>();
        if (hud != null) hud.ShowEducationToast(msg);
    }

    void OnSettingsChanged()
    {
        ApplyRuntimeVisualSettings();
    }

    void OnDemoModeChanged()
    {
        if (settingsModal != null && settingsModal.activeSelf)
            refreshSettingsUI?.Invoke();
    }

    void ApplyRuntimeVisualSettings()
    {
        if (fpsChip != null)
            fpsChip.SetActive(GameSettings.ShowFps);

        if (brightnessOverlay != null)
        {
            float b = GameSettings.Brightness;
            if (b < 1f)
            {
                float darkness = Mathf.Clamp01((1f - b) / 0.3f) * 0.45f;
                brightnessOverlay.color = new Color(0f, 0f, 0f, darkness);
            }
            else
            {
                float lift = Mathf.Clamp01((b - 1f) / 0.3f) * 0.14f;
                brightnessOverlay.color = new Color(1f, 0.98f, 0.92f, lift);
            }
        }
    }

    void UpdateFpsCounter()
    {
        if (fpsChip == null || !fpsChip.activeSelf) return;
        fpsFrames++;
        fpsTimer += Time.unscaledDeltaTime;
        if (fpsTimer >= 0.4f)
        {
            int fps = Mathf.RoundToInt(fpsFrames / fpsTimer);
            fpsText.text = $"{fps} FPS";
            fpsFrames = 0;
            fpsTimer = 0f;
        }
    }

    void BringPersistentOverlaysToFront()
    {
        if (achBannerRoot != null) achBannerRoot.transform.SetAsLastSibling();
        if (brightnessOverlay != null) brightnessOverlay.transform.SetAsLastSibling();
        if (loadingOverlay != null && loadingOverlay.activeSelf) loadingOverlay.transform.SetAsLastSibling();
    }

    public void PlayClick()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);

        AudioClip clip = pauseMenu != null ? pauseMenu.clickClip : null;
        if (clip == null && HomeScreenManager.Instance != null)
            clip = HomeScreenManager.Instance.clickClip;
        if (clip == null) return;

        var src = TycoonManager.Instance != null ? TycoonManager.Instance.sfxSource : null;
        if (src == null) return;
        src.ignoreListenerPause = true;
        src.PlayOneShot(clip);
    }
}
