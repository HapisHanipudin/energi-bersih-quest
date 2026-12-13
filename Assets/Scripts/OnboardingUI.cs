using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Kartu Onboarding 1-layar bergaya kartun (ThemeUI) yang menjelaskan secara ringkas:
/// 1) Tujuan SDG 7 (0% -> 100%),
/// 2) Kontrol cepat Keyboard & Controller PS4 (termasuk [E] tukar / [Q] lepas komponen),
/// 3) Perbedaan Mode Demo vs Mode Penuh.
/// Muncul otomatis sekali saat pertama masuk gameplay dan bisa dibuka ulang kapan saja lewat [H].
/// </summary>
public class OnboardingUI : MonoBehaviour
{
    public static OnboardingUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    private static bool shownThisSession = false;

    private GameObject panelRoot;
    private TMP_Text modeSummaryText;
    private bool wasCursorLocked;
    private PlayerController cachedPlayer;
    private float autoOpenDelay = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterBootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureExists();
    }

    public static OnboardingUI EnsureExists()
    {
        if (Instance != null) return Instance;
        OnboardingUI existing = FindObjectOfType<OnboardingUI>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("OnboardingUI");
        Instance = go.AddComponent<OnboardingUI>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        IsOpen = false;
        BuildUi();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        IsOpen = false;
    }

    void Update()
    {
        if (HomeScreenManager.IsAtHome)
        {
            if (IsOpen) SetOpen(false);
            return;
        }

        // Muncul otomatis sekali saja setelah pemain masuk desa dari Homescreen
        if (!shownThisSession && !IsOpen && !PauseMenu.IsPaused && !FeatureUIManager.IsBlockingGameplay
            && !EnergyCodexUI.IsOpen && !TechTreeUI.IsOpen && !PrestigeUI.IsOpen
            && !EnergyQuizUI.IsOpen && !AssemblyMiniPuzzleUI.IsOpen && !PakKadesNPC.IsOpen
            && !ExtendedDisasterManager.IsMitigationOpen)
        {
            if (autoOpenDelay < 0f) autoOpenDelay = 0.65f;
            autoOpenDelay -= Time.unscaledDeltaTime;
            if (autoOpenDelay <= 0f)
            {
                shownThisSession = true;
                SetOpen(true);
                return;
            }
        }

        if (IsOpen)
        {
            if (PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay
                || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.H)
                || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)
                || GamepadInput.GetCancelDown() || GamepadInput.GetInteractDown())
            {
                SetOpen(false);
            }
            return;
        }

        if (PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay || FeatureUIManager.IsPhaseOverlayOpen)
            return;

        if (Input.GetKeyDown(KeyCode.H) || GamepadInput.GetGuideToggleDown())
        {
            SetOpen(true);
        }
    }

    public void Toggle()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay)
            return;
        if (!IsOpen && FeatureUIManager.IsPhaseOverlayOpen)
            return;
        SetOpen(!IsOpen);
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        if (open)
        {
            shownThisSession = true;
            cachedPlayer = FindObjectOfType<PlayerController>();
            wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            if (cachedPlayer != null) cachedPlayer.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            IsOpen = true;
            if (panelRoot == null) BuildUi();
            RefreshModeText();
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
        }
        else
        {
            IsOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);

            if (cachedPlayer != null && !PauseMenu.IsPaused && !HomeScreenManager.IsAtHome)
            {
                cachedPlayer.SetInputEnabled(true);
                cachedPlayer.SetCursorLocked(wasCursorLocked);
            }
            else if (!PauseMenu.IsPaused && !HomeScreenManager.IsAtHome)
            {
                Cursor.lockState = wasCursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !wasCursorLocked;
            }
        }
    }

    void RefreshModeText()
    {
        if (modeSummaryText == null) return;
        bool demo = GameSettings.DemoMode;
        string activeTag = demo
            ? "<color=#1C5E18><b>AKTIF SEKARANG: MODE DEMO</b></color>"
            : "<color=#1A5C8F><b>AKTIF SEKARANG: MODE PENUH</b></color>";
        modeSummaryText.text =
            $"{activeTag}\n\n" +
            "• <b>Mode Demo:</b> Injak tombol hijau langsung jadi + bencana tornado/gempa tetap muncul ≥ 50% (cocok presentasi cepat).\n" +
            "• <b>Mode Penuh:</b> Rakit 3D + 6 minigame kalibrasi, Skill Tree <b>[T]</b>, 5 Zona + Situs Pilot/Endgame, & Rebirth <b>[P]</b>.\n" +
            "<i>Ubah mode kapan saja di Pengaturan (Esc).</i>";
    }

    void BuildUi()
    {
        ThemeUI.EnsureAssets();
        EnsureEventSystemExists();

        Canvas canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 165;

        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (gameObject.GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        RectTransform overlay = ThemeUI.CreateOverlay("OnboardingOverlay", transform, ThemeUI.Colors.OverlayDim, true);
        panelRoot = overlay.gameObject;

        RectTransform win = ThemeUI.CreateRibbonCard("OnboardingWindow", overlay, "PANDUAN CEPAT • ENERGI BERSIH QUEST",
            new Vector2(1140f, 650f), 540f, () => SetOpen(false));

        TMP_Text sub = ThemeUI.CreateLabel("Sub", win,
            "Ubah desa gelap berpolusi PLTU batu bara (0%) menjadi <b>100% Energi Bersih (SDG 7)</b>!",
            18f, FontStyles.Bold, ThemeUI.Colors.GreenDark, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(1040f, 34f));
        sub.rectTransform.pivot = new Vector2(0.5f, 1f);

        // 3 Kolom Kartu Panduan
        float cardW = 340f;
        float cardH = 380f;
        float[] xs = { -362f, 0f, 362f };

        BuildGuideCard(win, "CardGoal", xs[0], cardW, cardH,
            ThemeIcons.IconKind.Sun, ThemeUI.Colors.SolarGold, "1. ALUR MAIN (0% → 100%)",
            "• <b>Pungut Energy Orb</b> bercahaya & klaim koin berkala di pad biru <b>Collector</b>.\n\n" +
            "• <b>Ikuti Kompas</b> di kiri layar & injak <b>Tombol Hijau</b> pembangkit (PLTS → PLTB → PLTMH → Gardu → Matikan PLTU).\n\n" +
            "• <b>Perbaiki Bencana:</b> Jika pembangkit rusak karena tornado/gempa, dekati & tahan <b>[E]</b>.\n\n" +
            "• Sapa <b>Pak Kades</b> di tengah desa & jawab <b>Kuis [K]</b> untuk XP + RP!");

        BuildGuideCard(win, "CardControls", xs[1], cardW, cardH,
            ThemeIcons.IconKind.Bolt, ThemeUI.Colors.BtnNormal, "2. KONTROL & RAKIT 3D",
            "• <b>WASD / Analog Kiri:</b> Jalan • <b>Shift:</b> Lari • <b>Space:</b> Lompat\n" +
            "• <b>[E] / [X]:</b> Ambil/pasang komponen, perbaikan, & bicara Pak Kades\n" +
            "• <b>Salah urutan saat rakit?</b> Tekan <b>[Q] / [O]</b> lepas, atau tekan <b>[E]</b> langsung di item benar untuk <b>Tukar Otomatis</b>!\n" +
            "• <b>[T]</b> Skill Tree  •  <b>[Tab]</b> Codex  •  <b>[U]</b> Upgrade\n" +
            "• <b>[K]</b> Kuis  •  <b>[M]</b> Mitigasi  •  <b>[P]</b> Rebirth  •  <b>[Esc]</b> Jeda");

        RectTransform c3 = BuildGuideCard(win, "CardMode", xs[2], cardW, cardH,
            ThemeIcons.IconKind.Star, new Color(0.46f, 0.32f, 0.80f), "3. MODE DEMO vs PENUH", "");
        modeSummaryText = c3.Find("BodyText")?.GetComponent<TMP_Text>();
        RefreshModeText();

        ThemeUI.CreateGlossyButton("StartAdventureBtn", win, "MULAI PETUALANGAN!  [Space / H]",
            new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(440f, 56f),
            ThemeUI.ButtonRole.Primary, () => SetOpen(false), 18f);

        TMP_Text foot = ThemeUI.CreateLabel("Footer", win,
            "Tekan <b>[H]</b> kapan saja untuk membuka panduan ini kembali.",
            13.5f, FontStyles.Italic, ThemeUI.Colors.TextMuted, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(800f, 24f));
        foot.rectTransform.pivot = new Vector2(0.5f, 0f);
    }

    static RectTransform BuildGuideCard(RectTransform parent, string name, float x, float w, float h,
        ThemeIcons.IconKind icon, Color badgeColor, string title, string body)
    {
        RectTransform card = ThemeUI.CreateCard(name, parent, new Vector2(0.5f, 1f), new Vector2(x, -112f),
            new Vector2(w, h), true);
        card.pivot = new Vector2(0.5f, 1f);
        card.GetComponent<Image>().color = ThemeUI.Colors.CreamRow;

        Image badge = ThemeUI.CreateCircleBadge("Badge", card, badgeColor, new Vector2(0.5f, 1f), new Vector2(0f, -38f), 56f);
        ThemeUI.CreateIcon("Icon", badge.transform, icon, ThemeUI.Colors.TextWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));

        TMP_Text titleLbl = ThemeUI.CreateLabel("Title", card, title, 16f, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(w - 28f, 30f));
        titleLbl.rectTransform.pivot = new Vector2(0.5f, 1f);

        TMP_Text bodyLbl = ThemeUI.CreateLabel("BodyText", card, body, 14.5f, FontStyles.Normal, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(18f, -122f), new Vector2(w - 36f, h - 138f));
        bodyLbl.rectTransform.pivot = new Vector2(0f, 1f);
        bodyLbl.lineSpacing = 4f;
        bodyLbl.enableAutoSizing = true;
        bodyLbl.fontSizeMin = 12.5f;
        bodyLbl.fontSizeMax = 14.5f;

        return card;
    }

    static void EnsureEventSystemExists()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }
}
