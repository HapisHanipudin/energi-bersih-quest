using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Overlay Energy Codex & Panduan Rakit bertema kartun (ThemeUI) yang dibangun otomatis saat runtime.
/// Dibuka/ditutup dengan tombol Tab atau B (aman terhadap HomeScreen dan PauseMenu).
/// </summary>
public class EnergyCodexUI : MonoBehaviour
{
    public static EnergyCodexUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    enum ActiveTab
    {
        PanduanRakit,
        CodexEnergi
    }

    private GameObject panelRoot;
    private RectTransform scrollContentRt;
    private TMP_Text headerSubtitle;
    private Button tabPanduanBtn;
    private Button tabCodexBtn;
    private GameObject filterRow;

    private ActiveTab activeTab = ActiveTab.PanduanRakit;
    private int codexFilterIndex = 0; // 0 = Semua, 1 = Komersial, 2 = Pilot, 3 = Riset
    private readonly Button[] filterButtons = new Button[4];

    private bool wasCursorLocked;
    private PlayerController cachedPlayer;
    private GeneratorRecipe fallbackPltsRecipe;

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

    public static EnergyCodexUI EnsureExists()
    {
        if (Instance != null) return Instance;
        EnergyCodexUI existing = FindObjectOfType<EnergyCodexUI>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("EnergyCodexUI");
        Instance = go.AddComponent<EnergyCodexUI>();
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
        // Tutup otomatis jika user masuk PauseMenu atau HomeScreen atau tekan Esc/Lingkaran/Segitiga
        if (IsOpen && (PauseMenu.IsPaused || HomeScreenManager.IsAtHome || FeatureUIManager.IsBlockingGameplay
            || Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetCancelDown()))
        {
            SetOpen(false);
            return;
        }

        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchTab(ActiveTab.PanduanRakit);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchTab(ActiveTab.CodexEnergi);
        }

        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay || AssemblyMiniPuzzleUI.IsOpen
            || TechTreeUI.IsOpen || PrestigeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen)
            return;

        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.B) || GamepadInput.GetCodexToggleDown())
        {
            SetOpen(!IsOpen);
        }
    }

    public void Toggle()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay || AssemblyMiniPuzzleUI.IsOpen
            || TechTreeUI.IsOpen || PrestigeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen) return;
        SetOpen(!IsOpen);
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open || (open && FeatureUIManager.IsBlockingGameplay)) return;

        if (open)
        {
            cachedPlayer = FindObjectOfType<PlayerController>();
            wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            if (cachedPlayer != null) cachedPlayer.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            IsOpen = true;
            if (panelRoot == null) BuildUi();
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();

            if (BuildSiteController.ActiveSite != null && !BuildSiteController.ActiveSite.IsCompleted)
                activeTab = ActiveTab.PanduanRakit;

            RefreshContent();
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

    void SwitchTab(ActiveTab tab)
    {
        activeTab = tab;
        RefreshContent();
    }

    void SetCodexFilter(int idx)
    {
        codexFilterIndex = idx;
        RefreshContent();
    }

    void RefreshContent()
    {
        if (scrollContentRt == null) return;

        for (int i = scrollContentRt.childCount - 1; i >= 0; i--)
        {
            Destroy(scrollContentRt.GetChild(i).gameObject);
        }

        UpdateTabButtonStyles();
        if (filterRow != null) filterRow.SetActive(activeTab == ActiveTab.CodexEnergi);

        if (activeTab == ActiveTab.PanduanRakit)
        {
            RenderPanduanRakit();
        }
        else
        {
            RenderCodexEnergi();
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContentRt);
    }

    void UpdateTabButtonStyles()
    {
        ThemeUI.ApplyGlossyButtonRole(tabPanduanBtn, activeTab == ActiveTab.PanduanRakit ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary);
        ThemeUI.ApplyGlossyButtonRole(tabCodexBtn, activeTab == ActiveTab.CodexEnergi ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary);

        for (int i = 0; i < filterButtons.Length; i++)
        {
            if (filterButtons[i] != null)
            {
                ThemeUI.ApplyGlossyButtonRole(filterButtons[i], i == codexFilterIndex ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary);
            }
        }
    }

    void RenderPanduanRakit()
    {
        BuildSiteController site = BuildSiteController.ActiveSite;
        bool hasLiveSite = site != null && site.recipe != null;
        GeneratorRecipe recipe = hasLiveSite ? site.recipe : GetFallbackPltsRecipe();

        int currentIdx = hasLiveSite ? site.CurrentStepIndex : 0;
        bool siteDone = hasLiveSite && site.IsCompleted;

        string statusLine = !hasLiveSite
            ? "<b>Panduan Rakit Referensi (PLTS Silikon, 7 langkah)</b> — Beli & dekati Tapak Bangun (Build Site) untuk melihat progres perakitan secara langsung."
            : siteDone
                ? $"Tapak Aktif: <b>{recipe.displayName}</b>  •  <color=#1C4F12><b>SELESAI ({site.LastEarnedStars}/3 Bintang)</b></color>"
                : $"Tapak Aktif: <b>{recipe.displayName}</b>  •  Langkah <b>{Mathf.Min(currentIdx + 1, recipe.steps.Count)}/{recipe.steps.Count}</b>  •  Kesalahan: <b>{site.ErrorCount}</b>";

        headerSubtitle.text = statusLine;

        string diagram = BuildStepFlowDiagram(recipe, currentIdx, siteDone, hasLiveSite);
        CreateCard(
            "<color=#1C4F12>DIAGRAM URUTAN PERAKITAN</color>",
            diagram + "\n<size=88%><color=#755E38>Tip: Dekati komponen bercahaya di tapak, tekan <b>[E]</b> untuk angkat & pasang ke hologram hijau, atau <b>[Q]</b> untuk lepas.</color></size>",
            new Color(0.90f, 0.94f, 0.76f, 1f));

        for (int i = 0; i < recipe.steps.Count; i++)
        {
            AssemblyStepData step = recipe.steps[i];
            bool done = hasLiveSite && (siteDone || i < currentIdx);
            bool active = hasLiveSite && !siteDone && i == currentIdx;

            string stateBadge = done
                ? "<color=#1C4F12><b>[SELESAI]</b></color>"
                : active
                    ? "<color=#1A5C8F><b>[LANGKAH AKTIF]</b></color>"
                    : "<color=#755E38>[MENUNGGU]</color>";

            string puzzleNote = step.miniPuzzle != MiniPuzzleType.None
                ? $"  •  <color=#945905><b>Mini-Puzzle: {step.miniPuzzle}</b></color>"
                : "";

            string cardTitle = $"Langkah {i + 1}: {step.componentName}   <size=80%>{stateBadge}{puzzleNote}</size>";
            string cardBody =
                $"<b>Cara Rakit:</b> {step.instruction}\n" +
                $"<b>Fungsi Komponen:</b> {step.educationText}";

            Color cardBg = active
                ? new Color(0.86f, 0.94f, 0.78f, 1f)
                : done
                    ? new Color(0.91f, 0.92f, 0.78f, 1f)
                    : ThemeUI.Colors.CreamRow;

            CreateCard(cardTitle, cardBody, cardBg);
        }
    }

    static string BuildStepFlowDiagram(GeneratorRecipe recipe, int currentIdx, bool siteDone, bool hasLiveSite)
    {
        if (recipe == null || recipe.steps == null || recipe.steps.Count == 0) return "-";

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < recipe.steps.Count; i++)
        {
            AssemblyStepData st = recipe.steps[i];
            bool done = hasLiveSite && (siteDone || i < currentIdx);
            bool active = hasLiveSite && !siteDone && i == currentIdx;

            if (done) sb.Append($"<color=#1C4F12><b>[{i + 1}. {st.componentName}]</b></color>");
            else if (active) sb.Append($"<color=#1A5C8F><b>[{i + 1}. {st.componentName}]</b></color>");
            else sb.Append($"<color=#755E38>[{i + 1}. {st.componentName}]</color>");

            if (i < recipe.steps.Count - 1) sb.Append("  →  ");
        }
        sb.Append("  →  <color=#945905><b>[Uji Nyala & Skor Bintang]</b></color>");
        return sb.ToString();
    }

    void RenderCodexEnergi()
    {
        headerSubtitle.text = "<b>Ensiklopedia 12 Teknologi Energi Bersih</b> — Gunakan tombol filter di kanan untuk menyaring kategori Komersial, Pilot, atau Riset.";

        IReadOnlyList<EnergyCodexEntry> entries = EnergyCodexData.GetAllEntries();
        int shown = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            EnergyCodexEntry e = entries[i];
            if (codexFilterIndex == 1 && e.maturityTier != MaturityTier.Komersial) continue;
            if (codexFilterIndex == 2 && e.maturityTier != MaturityTier.Pilot) continue;
            if (codexFilterIndex == 3 && e.maturityTier != MaturityTier.Riset) continue;

            shown++;
            string tierColor = e.maturityTier == MaturityTier.Komersial
                ? "#1C4F12"
                : e.maturityTier == MaturityTier.Pilot
                    ? "#945905"
                    : "#B8281E";

            string nonRenewTag = e.isNonRenewableClean
                ? "   <color=#945905><b>[Bersih, bukan terbarukan]</b></color>"
                : "";

            string titleLine =
                $"{e.title}   <size=78%><color=#755E38>({e.category})</color>   " +
                $"<color={tierColor}><b>[{e.GetMaturityBadge()}]</b></color>{nonRenewTag}</size>";

            string body =
                $"{e.summary}\n" +
                $"<color=#1C4F12><b>Fakta Terverifikasi:</b></color> {e.verifiedFacts}\n" +
                $"<color=#1A5C8F><b>Konteks Indonesia:</b></color> {e.indonesiaContext}";

            CreateCard(titleLine, body, ThemeUI.Colors.CreamRow);
        }

        if (shown == 0)
        {
            CreateCard("Tidak ada entri", "Tidak ada teknologi pada kategori filter ini.", ThemeUI.Colors.CreamRow);
        }
    }

    GeneratorRecipe GetFallbackPltsRecipe()
    {
        if (fallbackPltsRecipe == null)
            fallbackPltsRecipe = BuildSiteController.CreatePltsSilikonRecipe();
        return fallbackPltsRecipe;
    }

    void BuildUi()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        ThemeUI.EnsureAssets();

        GameObject canvasGo = new GameObject("EnergyCodexCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        RectTransform overlay = ThemeUI.CreateOverlay("CodexOverlay", canvasGo.transform, ThemeUI.Colors.OverlayDim, true);
        panelRoot = overlay.gameObject;

        RectTransform card = ThemeUI.CreateRibbonCard("CodexWindow", overlay, "CODEX & PANDUAN RAKIT",
            new Vector2(1280f, 840f), 430f, () => SetOpen(false));

        // Kotak petunjuk navigasi menu yang jelas (memudahkan pengguna baru memahami menu Tab & pintasan lain)
        RectTransform guideBox = ThemeUI.CreateCard("TabGuideBanner", card, new Vector2(0.5f, 1f), new Vector2(0f, -54f),
            new Vector2(1216f, 64f), true);
        guideBox.pivot = new Vector2(0.5f, 1f);

        var guideLbl = ThemeUI.CreateLabel("GuideText", guideBox,
            "<b>Cara Pakai Menu [Tab / B]:</b>  Klik <b>[1] Panduan Rakit</b> untuk urutan komponen & mini-puzzle tapak aktif, atau <b>[2] Codex Energi</b> untuk ensiklopedia 12 teknologi.\n" +
            "<color=#755E38>Pintasan menu lain: <b>[T]</b> Tech Tree  •  <b>[K]</b> Kuis Energi  •  <b>[M]</b> Mitigasi Bencana  •  <b>[P]</b> Rebirth  •  <b>[U]</b> Upgrade  •  <b>[E]</b> Pak Kades / Interaksi  •  <b>[Esc]</b> Tutup</color>",
            13.5f, FontStyles.Normal, ThemeUI.ActiveTextColor, TextAlignmentOptions.MidlineLeft,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1184f, 54f));
        guideLbl.lineSpacing = 4f;

        // Tab Buttons
        tabPanduanBtn = ThemeUI.CreateGlossyButton("TabPanduan", card, "1. PANDUAN RAKIT",
            new Vector2(0f, 1f), new Vector2(32f, -128f), new Vector2(246f, 46f),
            ThemeUI.ButtonRole.Primary, () => SwitchTab(ActiveTab.PanduanRakit), 16f);
        tabPanduanBtn.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

        tabCodexBtn = ThemeUI.CreateGlossyButton("TabCodex", card, "2. CODEX ENERGI (12)",
            new Vector2(0f, 1f), new Vector2(290f, -128f), new Vector2(256f, 46f),
            ThemeUI.ButtonRole.Secondary, () => SwitchTab(ActiveTab.CodexEnergi), 16f);
        tabCodexBtn.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

        // Filter row (untuk tab Codex Energi)
        filterRow = new GameObject("FilterRow", typeof(RectTransform));
        RectTransform frt = filterRow.GetComponent<RectTransform>();
        frt.SetParent(card, false);
        frt.anchorMin = frt.anchorMax = frt.pivot = new Vector2(1f, 1f);
        frt.anchoredPosition = new Vector2(-32f, -128f);
        frt.sizeDelta = new Vector2(548f, 46f);

        string[] filterLabels = { "Semua", "Komersial", "Pilot", "Riset" };
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            Button fb = ThemeUI.CreateGlossyButton("Filter_" + filterLabels[i], frt, filterLabels[i],
                new Vector2(0f, 0.5f), new Vector2(i * 138f, 0f), new Vector2(130f, 40f),
                ThemeUI.ButtonRole.Secondary, () => SetCodexFilter(idx), 15f);
            fb.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            filterButtons[i] = fb;
        }

        // Subtitle status tab
        headerSubtitle = ThemeUI.CreateLabel("Subtitle", card, "", 15.5f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(34f, -182f), new Vector2(1212f, 28f));
        headerSubtitle.rectTransform.pivot = new Vector2(0f, 1f);

        // Scroll Area bertema Inset Krem
        RectTransform scrollRoot = ThemeUI.CreateCard("ScrollView", card, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
        scrollRoot.anchorMin = Vector2.zero;
        scrollRoot.anchorMax = Vector2.one;
        scrollRoot.offsetMin = new Vector2(32f, 58f);
        scrollRoot.offsetMax = new Vector2(-32f, -216f);
        scrollRoot.GetComponent<Image>().raycastTarget = true;

        GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        RectTransform vpRt = viewportGo.GetComponent<RectTransform>();
        vpRt.SetParent(scrollRoot, false);
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = new Vector2(10f, 10f);
        vpRt.offsetMax = new Vector2(-10f, -10f);

        GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        scrollContentRt = contentGo.GetComponent<RectTransform>();
        scrollContentRt.SetParent(vpRt, false);
        scrollContentRt.anchorMin = new Vector2(0f, 1f);
        scrollContentRt.anchorMax = new Vector2(1f, 1f);
        scrollContentRt.pivot = new Vector2(0.5f, 1f);
        scrollContentRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = scrollRoot.gameObject.AddComponent<ScrollRect>();
        sr.content = scrollContentRt;
        sr.viewport = vpRt;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 36f;

        // Footer
        var footer = ThemeUI.CreateLabel("Footer", card,
            $"{EnergyCodexData.FooterDisclaimer}   •   Tekan <b>[Tab]</b>, <b>[B]</b>, atau <b>[Esc]</b> untuk menutup.",
            14f, FontStyles.Italic, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(34f, 18f), new Vector2(1210f, 28f));
        footer.rectTransform.pivot = new Vector2(0f, 0f);
    }

    void CreateCard(string title, string body, Color bgColor)
    {
        GameObject card = new GameObject("CodexCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.SetParent(scrollContentRt, false);

        Image img = card.GetComponent<Image>();
        img.sprite = ThemeUI.CardSprite;
        img.type = Image.Type.Sliced;
        img.color = bgColor;
        img.raycastTarget = false;

        VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(22, 22, 16, 16);
        vlg.spacing = 6f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        AddLayoutText(rt, "CardTitle", title, 19f, FontStyles.Bold, ThemeUI.ActiveTextColor);
        AddLayoutText(rt, "CardBody", body, 15.5f, FontStyles.Normal, ThemeUI.ActiveTextColor);
    }

    void AddLayoutText(RectTransform parent, string name, string text, float fontSize, FontStyles style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        bool bold = (style & FontStyles.Bold) != 0;
        TMP_FontAsset font = bold ? ThemeUI.FontBold : ThemeUI.FontRegular;
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize * ThemeUI.FontScaleMultiplier;
        tmp.fontStyle = bold ? (style & ~FontStyles.Bold) : style;
        tmp.color = color;
        tmp.enableWordWrapping = true;
        tmp.lineSpacing = 4.5f;
        tmp.raycastTarget = false;
    }
}
