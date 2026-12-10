using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Overlay Energy Codex & Panduan Rakit yang dibangun otomatis saat runtime.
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
    private TMP_FontAsset uiFont;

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

            // Jika ada BuildSite aktif, buka Panduan Rakit secara default; jika tidak, buka Codex Energi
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

        LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContentRt);
    }

    void UpdateTabButtonStyles()
    {
        StyleTabButton(tabPanduanBtn, activeTab == ActiveTab.PanduanRakit);
        StyleTabButton(tabCodexBtn, activeTab == ActiveTab.CodexEnergi);

        for (int i = 0; i < filterButtons.Length; i++)
        {
            if (filterButtons[i] != null)
            {
                Image img = filterButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.color = (i == codexFilterIndex)
                        ? new Color(0.24f, 0.86f, 0.52f, 0.92f)
                        : new Color(1f, 1f, 1f, 0.12f);
                }
                TMP_Text t = filterButtons[i].GetComponentInChildren<TMP_Text>();
                if (t != null)
                {
                    t.color = (i == codexFilterIndex) ? new Color(0.03f, 0.18f, 0.10f) : Color.white;
                }
            }
        }
    }

    static void StyleTabButton(Button btn, bool selected)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.color = selected ? new Color(0.24f, 0.86f, 0.52f, 1f) : new Color(1f, 1f, 1f, 0.12f);
        }
        TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
        if (txt != null)
        {
            txt.color = selected ? new Color(0.03f, 0.18f, 0.10f) : new Color(0.90f, 0.95f, 0.96f);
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
            ? "Menampilkan panduan referensi PLTS Silikon (7 langkah). Dekati Build Site untuk melihat progres live."
            : siteDone
                ? $"Build Site aktif: <b>{recipe.displayName}</b> — <color=#3DDC84>SELESAI ({site.LastEarnedStars}/3 Bintang)</color>"
                : $"Build Site aktif: <b>{recipe.displayName}</b> • Langkah {Mathf.Min(currentIdx + 1, recipe.steps.Count)}/{recipe.steps.Count} • Kesalahan: {site.ErrorCount}";

        headerSubtitle.text = statusLine;

        // Diagram alur ringkas antar langkah
        string diagram = BuildStepFlowDiagram(recipe, currentIdx, siteDone, hasLiveSite);
        CreateInfoBanner(
            "DIAGRAM URUTAN PERAKITAN",
            diagram,
            new Color(0.10f, 0.20f, 0.27f, 0.95f));

        // Kartu tiap langkah: nomor, nama komponen, instruksi fungsi, mini-puzzle & status
        for (int i = 0; i < recipe.steps.Count; i++)
        {
            AssemblyStepData step = recipe.steps[i];
            bool done = hasLiveSite && (siteDone || i < currentIdx);
            bool active = hasLiveSite && !siteDone && i == currentIdx;

            string stateBadge = done
                ? "<color=#3DDC84>[OK] TERPASANG</color>"
                : active
                    ? "<color=#7CE8FF>[>] LANGKAH AKTIF</color>"
                    : "<color=#94A3B8>[ ] MENUNGGU</color>";

            string puzzleNote = step.miniPuzzle != MiniPuzzleType.None
                ? $"  •  <color=#FFD24D>Mini-Puzzle: {step.miniPuzzle}</color>"
                : "";

            string cardTitle = $"Langkah {i + 1}: {step.componentName}   <size=78%>{stateBadge}{puzzleNote}</size>";
            string cardBody =
                $"<b>Cara Rakit:</b> {step.instruction}\n" +
                $"<b>Fungsi Komponen:</b> {step.educationText}";

            Color cardBg = active
                ? new Color(0.10f, 0.24f, 0.22f, 0.96f)
                : done
                    ? new Color(0.08f, 0.16f, 0.15f, 0.90f)
                    : new Color(0.08f, 0.13f, 0.17f, 0.90f);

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

            if (done) sb.Append($"<color=#3DDC84><b>[{i + 1}. {st.componentName}]</b></color>");
            else if (active) sb.Append($"<color=#7CE8FF><b>[{i + 1}. {st.componentName}]</b></color>");
            else sb.Append($"<color=#A9BCC4>[{i + 1}. {st.componentName}]</color>");

            if (i < recipe.steps.Count - 1) sb.Append("  →  ");
        }
        sb.Append("  ->  <color=#FFD24D><b>[Uji Nyala & Skor Bintang]</b></color>");
        return sb.ToString();
    }

    void RenderCodexEnergi()
    {
        headerSubtitle.text = "Ensiklopedia teknologi energi bersih & terbarukan — status kematangan dan fakta terverifikasi.";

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
                ? "#3DDC84"
                : e.maturityTier == MaturityTier.Pilot
                    ? "#FFC93C"
                    : "#FF8566";

            string nonRenewTag = e.isNonRenewableClean
                ? "   <color=#FFB84D><b>[Bersih, bukan terbarukan]</b></color>"
                : "";

            string titleLine =
                $"{e.title}   <size=76%><color=#94A3B8>({e.category})</color>   " +
                $"<color={tierColor}><b>[{e.GetMaturityBadge()}]</b></color>{nonRenewTag}</size>";

            string body =
                $"{e.summary}\n" +
                $"<color=#D8F3E5><b>Fakta Terverifikasi:</b></color> {e.verifiedFacts}\n" +
                $"<color=#A9BCC4><b>Konteks Indonesia:</b> {e.indonesiaContext}</color>";

            CreateCard(titleLine, body, new Color(0.08f, 0.14f, 0.18f, 0.94f));
        }

        if (shown == 0)
        {
            CreateInfoBanner("Tidak ada entri", "Tidak ada teknologi pada kategori filter ini.", new Color(0.08f, 0.13f, 0.17f, 0.90f));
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

        uiFont = AssemblyVisualBuilder.ResolveProjectFont();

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

        panelRoot = new GameObject("CodexOverlay", typeof(RectTransform), typeof(Image));
        RectTransform ort = panelRoot.GetComponent<RectTransform>();
        ort.SetParent(canvasGo.transform, false);
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;
        panelRoot.GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.07f, 0.78f);

        GameObject window = new GameObject("CodexWindow", typeof(RectTransform), typeof(Image));
        RectTransform wrt = window.GetComponent<RectTransform>();
        wrt.SetParent(ort, false);
        wrt.anchorMin = wrt.anchorMax = wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.sizeDelta = new Vector2(1240f, 820f);
        window.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.14f, 0.97f);

        // Header
        CreateSimpleText("Title", wrt, "CODEX ENERGI & PANDUAN RAKIT", 28f, FontStyles.Bold, Color.white,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(36f, -24f), new Vector2(720f, 40f));

        headerSubtitle = CreateSimpleText("Subtitle", wrt, "", 16f, FontStyles.Normal, new Color(0.74f, 0.84f, 0.88f),
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(36f, -64f), new Vector2(900f, 28f));

        // Tombol Tutup
        Button closeBtn = CreateSimpleButton("CloseBtn", wrt, "Tutup [Tab / B]",
            new Vector2(1f, 1f), new Vector2(-32f, -26f), new Vector2(190f, 44f),
            new Color(1f, 1f, 1f, 0.16f), Color.white);
        closeBtn.onClick.AddListener(() => SetOpen(false));

        // Tab Buttons
        tabPanduanBtn = CreateSimpleButton("TabPanduan", wrt, "Panduan Rakit",
            new Vector2(0f, 1f), new Vector2(36f, -104f), new Vector2(240f, 46f),
            new Color(0.24f, 0.86f, 0.52f), new Color(0.03f, 0.18f, 0.10f));
        tabPanduanBtn.onClick.AddListener(() => SwitchTab(ActiveTab.PanduanRakit));

        tabCodexBtn = CreateSimpleButton("TabCodex", wrt, "Codex Energi (12)",
            new Vector2(0f, 1f), new Vector2(290f, -104f), new Vector2(240f, 46f),
            new Color(1f, 1f, 1f, 0.12f), Color.white);
        tabCodexBtn.onClick.AddListener(() => SwitchTab(ActiveTab.CodexEnergi));

        // Filter row (untuk tab Codex Energi)
        filterRow = new GameObject("FilterRow", typeof(RectTransform));
        RectTransform frt = filterRow.GetComponent<RectTransform>();
        frt.SetParent(wrt, false);
        frt.anchorMin = frt.anchorMax = frt.pivot = new Vector2(1f, 1f);
        frt.anchoredPosition = new Vector2(-32f, -104f);
        frt.sizeDelta = new Vector2(540f, 46f);

        string[] filterLabels = { "Semua", "Komersial", "Pilot", "Riset" };
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            Button fb = CreateSimpleButton("Filter_" + filterLabels[i], frt, filterLabels[i],
                new Vector2(0f, 0.5f), new Vector2(i * 136f, 0f), new Vector2(126f, 38f),
                new Color(1f, 1f, 1f, 0.12f), Color.white);
            fb.onClick.AddListener(() => SetCodexFilter(idx));
            filterButtons[i] = fb;
        }

        // Scroll Area
        GameObject scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        RectTransform srt = scrollGo.GetComponent<RectTransform>();
        srt.SetParent(wrt, false);
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(32f, 56f);
        srt.offsetMax = new Vector2(-32f, -166f);
        scrollGo.GetComponent<Image>().color = new Color(0.03f, 0.07f, 0.09f, 0.72f);

        GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        scrollContentRt = contentGo.GetComponent<RectTransform>();
        scrollContentRt.SetParent(srt, false);
        scrollContentRt.anchorMin = new Vector2(0f, 1f);
        scrollContentRt.anchorMax = new Vector2(1f, 1f);
        scrollContentRt.pivot = new Vector2(0.5f, 1f);
        scrollContentRt.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(18, 18, 18, 18);
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
        sr.content = scrollContentRt;
        sr.viewport = srt;
        sr.horizontal = false;
        sr.vertical = true;
        sr.scrollSensitivity = 36f;

        // Footer wajib per Desember 2026
        CreateSimpleText("Footer", wrt,
            $"{EnergyCodexData.FooterDisclaimer}   •   Tekan <b>[Tab]</b> atau <b>[B]</b> untuk menutup.",
            15f, FontStyles.Italic, new Color(0.66f, 0.74f, 0.77f),
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(36f, 16f), new Vector2(1160f, 28f));
    }

    void CreateInfoBanner(string heading, string body, Color bgColor)
    {
        CreateCard($"<b><color=#7CE8FF>{heading}</color></b>", body, bgColor);
    }

    void CreateCard(string title, string body, Color bgColor)
    {
        GameObject card = new GameObject("CodexCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.SetParent(scrollContentRt, false);
        card.GetComponent<Image>().color = bgColor;

        VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(20, 20, 14, 14);
        vlg.spacing = 6f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        AddLayoutText(rt, "CardTitle", title, 20f, FontStyles.Bold, Color.white);
        AddLayoutText(rt, "CardBody", body, 16f, FontStyles.Normal, new Color(0.86f, 0.91f, 0.93f));
    }

    void AddLayoutText(RectTransform parent, string name, string text, float fontSize, FontStyles style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.enableWordWrapping = true;
        tmp.lineSpacing = 4f;
        tmp.raycastTarget = false;
    }

    TMP_Text CreateSimpleText(
        string name, RectTransform parent, string text, float fontSize, FontStyles style,
        Color color, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    Button CreateSimpleButton(
        string name, RectTransform parent, string label,
        Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, Color textColor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = bgColor;

        Button btn = go.GetComponent<Button>();
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        CreateSimpleText("Label", rt, label, 18f, FontStyles.Bold, textColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return btn;
    }
}
