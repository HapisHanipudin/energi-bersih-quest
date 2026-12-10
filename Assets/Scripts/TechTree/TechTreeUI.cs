using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Antarmuka Pohon Teknologi Energi Bersih bergaya kartun (ThemeUI).
/// Dibuka/ditutup dengan tombol [T] dan aman terhadap HomeScreen, PauseMenu, Codex, serta Mini-Puzzle.
/// </summary>
public class TechTreeUI : MonoBehaviour
{
    public static TechTreeUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    private GameObject panelRoot;
    private RectTransform scrollContentRt;
    private TMP_Text headerStatsText;
    private TMP_Text feedbackBannerText;
    private readonly Button[] filterButtons = new Button[4];

    private int filterIndex = 0; // 0 = Semua (3 Kolom), 1 = Komersial, 2 = Pilot, 3 = Riset
    private bool wasCursorLocked;
    private PlayerController cachedPlayer;
    private string lastFeedbackMessage = "";
    private bool lastFeedbackIsError = false;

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

    public static TechTreeUI EnsureExists()
    {
        if (Instance != null) return Instance;

        TechTreeUI existing = FindObjectOfType<TechTreeUI>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("TechTreeUI");
        Instance = go.AddComponent<TechTreeUI>();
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
        UnsubscribeEvents();
        if (Instance == this) Instance = null;
        IsOpen = false;
    }

    void Update()
    {
        if (IsOpen && (PauseMenu.IsPaused || HomeScreenManager.IsAtHome || FeatureUIManager.IsBlockingGameplay || EnergyCodexUI.IsOpen
            || AssemblyMiniPuzzleUI.IsOpen || PrestigeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen
            || Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetCancelDown()))
        {
            SetOpen(false);
            return;
        }

        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay || EnergyCodexUI.IsOpen
            || AssemblyMiniPuzzleUI.IsOpen || PrestigeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen)
            return;

        if (Input.GetKeyDown(KeyCode.T))
        {
            SetOpen(!IsOpen);
        }
    }

    public void Toggle()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay || EnergyCodexUI.IsOpen
            || AssemblyMiniPuzzleUI.IsOpen || PrestigeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen)
            return;
        SetOpen(!IsOpen);
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open || (open && FeatureUIManager.IsBlockingGameplay)) return;

        if (open)
        {
            TechTreeManager.EnsureExists();

            cachedPlayer = FindObjectOfType<PlayerController>();
            wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            if (cachedPlayer != null) cachedPlayer.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            IsOpen = true;
            if (panelRoot == null) BuildUi();
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();

            lastFeedbackMessage = "";
            SubscribeEvents();
            RefreshContent();
        }
        else
        {
            IsOpen = false;
            UnsubscribeEvents();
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

    void SubscribeEvents()
    {
        if (TechTreeManager.Instance != null)
            TechTreeManager.Instance.OnTechTreeChanged += RefreshContent;
        if (PlayerProgressionManager.Instance != null)
            PlayerProgressionManager.Instance.OnProgressionChanged += RefreshContent;
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.OnStateChanged += RefreshContent;
        if (ZoneManager.Instance != null)
            ZoneManager.Instance.OnZoneUnlocked += RefreshContent;
    }

    void UnsubscribeEvents()
    {
        if (TechTreeManager.Instance != null)
            TechTreeManager.Instance.OnTechTreeChanged -= RefreshContent;
        if (PlayerProgressionManager.Instance != null)
            PlayerProgressionManager.Instance.OnProgressionChanged -= RefreshContent;
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.OnStateChanged -= RefreshContent;
        if (ZoneManager.Instance != null)
            ZoneManager.Instance.OnZoneUnlocked -= RefreshContent;
    }

    void SetFilter(int idx)
    {
        filterIndex = idx;
        RefreshContent();
    }

    void RefreshContent()
    {
        if (!IsOpen || scrollContentRt == null) return;

        TechTreeManager mgr = TechTreeManager.EnsureExists();
        int level = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        int coins = TycoonManager.Instance != null ? TycoonManager.Instance.ecoCoins : 0;
        int rp = mgr != null ? mgr.ResearchPoints : 0;

        if (headerStatsText != null)
        {
            headerStatsText.text =
                $"<b>Level {level}</b>   •   <color=#1A5C8F><b>Research Points: {rp} RP</b></color>   •   " +
                $"<color=#945905><b>EcoCoin: {coins}</b></color>";
        }

        if (feedbackBannerText != null)
        {
            if (string.IsNullOrEmpty(lastFeedbackMessage))
            {
                feedbackBannerText.text =
                    "<color=#755E38>Pilih node untuk membuka teknologi atau klik <b>Danai Riset</b> (-8% biaya, -10% risiko bencana per tingkat).</color>";
            }
            else
            {
                string color = lastFeedbackIsError ? "#B8281E" : "#1C4F12";
                feedbackBannerText.text = $"<color={color}><b>{lastFeedbackMessage}</b></color>";
            }
        }

        UpdateFilterButtonStyles();

        for (int i = scrollContentRt.childCount - 1; i >= 0; i--)
        {
            Destroy(scrollContentRt.GetChild(i).gameObject);
        }

        if (mgr == null) return;

        if (filterIndex == 0)
        {
            RenderThreeColumns(mgr);
        }
        else
        {
            MaturityTier targetTier = filterIndex == 1
                ? MaturityTier.Komersial
                : filterIndex == 2 ? MaturityTier.Pilot : MaturityTier.Riset;
            RenderSingleTierColumn(mgr, targetTier);
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContentRt);
    }

    void RenderThreeColumns(TechTreeManager mgr)
    {
        GameObject rowGo = new GameObject("ColumnsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        RectTransform rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.SetParent(scrollContentRt, false);

        HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.UpperLeft;

        CreateTierColumn(rowRt, mgr, MaturityTier.Komersial, "KOMERSIAL (4)", ThemeUI.Colors.GreenRibbon);
        CreateTierColumn(rowRt, mgr, MaturityTier.Pilot, "PILOT (5)", ThemeUI.Colors.GoldBanner);
        CreateTierColumn(rowRt, mgr, MaturityTier.Riset, "RISET — BELUM KOMERSIAL (3)", ThemeUI.Colors.BtnDangerNormal);
    }

    void RenderSingleTierColumn(TechTreeManager mgr, MaturityTier tier)
    {
        string heading = tier == MaturityTier.Komersial
            ? "KOMERSIAL (4)"
            : tier == MaturityTier.Pilot ? "PILOT (5)" : "RISET — BELUM KOMERSIAL (3)";
        Color ribbonColor = tier == MaturityTier.Komersial
            ? ThemeUI.Colors.GreenRibbon
            : tier == MaturityTier.Pilot ? ThemeUI.Colors.GoldBanner : ThemeUI.Colors.BtnDangerNormal;
        CreateTierColumn(scrollContentRt, mgr, tier, heading, ribbonColor);
    }

    void CreateTierColumn(RectTransform parent, TechTreeManager mgr, MaturityTier tier, string heading, Color ribbonColor)
    {
        GameObject colGo = new GameObject("TierCol_" + tier, typeof(RectTransform), typeof(VerticalLayoutGroup));
        RectTransform colRt = colGo.GetComponent<RectTransform>();
        colRt.SetParent(parent, false);

        VerticalLayoutGroup vlg = colGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Header kolom berbentuk pita glossy kartun
        GameObject hdr = new GameObject("ColumnHeader", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        RectTransform hdrRt = hdr.GetComponent<RectTransform>();
        hdrRt.SetParent(colRt, false);
        Image hdrImg = hdr.GetComponent<Image>();
        hdrImg.sprite = ThemeUI.RibbonSprite;
        hdrImg.type = Image.Type.Sliced;
        hdrImg.color = ribbonColor;
        hdrImg.raycastTarget = false;

        VerticalLayoutGroup hdrVlg = hdr.GetComponent<VerticalLayoutGroup>();
        hdrVlg.padding = new RectOffset(14, 14, 10, 10);
        hdrVlg.childControlWidth = true;
        hdrVlg.childControlHeight = true;
        hdrVlg.childForceExpandWidth = true;
        hdrVlg.childForceExpandHeight = false;

        var titleTxt = AddLayoutText(hdrRt, "ColTitle", heading, 17.5f, FontStyles.Bold, ThemeUI.Colors.TextWhite);
        titleTxt.alignment = TextAlignmentOptions.Center;
        ThemeUI.AddTextShadow(titleTxt);

        IReadOnlyList<TechNodeDefinition> all = mgr.AllNodes;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].maturityTier == tier)
            {
                CreateNodeCard(colRt, mgr, all[i]);
            }
        }
    }

    void CreateNodeCard(RectTransform parent, TechTreeManager mgr, TechNodeDefinition node)
    {
        bool unlocked = mgr.IsUnlocked(node.id);
        int fundTier = mgr.GetFundingTier(node.id);
        float costMult = mgr.GetCostMultiplier(node.id);
        float riskMult = mgr.GetBreakdownRiskMultiplier(node.id);
        int costDiscPct = Mathf.RoundToInt((1f - costMult) * 100f);
        int riskDiscPct = Mathf.RoundToInt((1f - riskMult) * 100f);
        int discountedCoinCost = mgr.GetDiscountedCoinCost(node.id, node.baseCoinCost);

        Color cardBg = unlocked
            ? new Color(0.89f, 0.94f, 0.78f, 1f)
            : ThemeUI.Colors.CreamRow;

        GameObject card = new GameObject("Node_" + node.id, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Image img = card.GetComponent<Image>();
        img.sprite = ThemeUI.CardSprite;
        img.type = Image.Type.Sliced;
        img.color = cardBg;
        img.raycastTarget = false;

        VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(18, 18, 14, 14);
        vlg.spacing = 6f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        string tierHex = node.maturityTier == MaturityTier.Komersial
            ? "#1C4F12"
            : node.maturityTier == MaturityTier.Pilot ? "#945905" : "#B8281E";
        string statusTag = unlocked
            ? "<color=#1C4F12><b>[TERBUKA]</b></color>"
            : "<color=#B8281E><b>[TERKUNCI]</b></color>";
        string nonRenewTag = node.isNonRenewableClean
            ? "\n<color=#945905><b>[Bersih, bukan terbarukan]</b></color>"
            : "";

        string titleText =
            $"<b>{node.displayName}</b>   <size=78%>{statusTag}</size>\n" +
            $"<size=76%><color={tierHex}><b>[{node.GetMaturityLabel()}]</b></color></size>{nonRenewTag}";
        AddLayoutText(rt, "Title", titleText, 17.5f, FontStyles.Bold, ThemeUI.ActiveTextColor);

        int currentLevel = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        bool levelOk = currentLevel >= node.requiredLevel;
        bool rpOk = mgr.ResearchPoints >= node.researchPointCost;
        bool zoneOk = mgr.IsZoneRequirementMet(node, out _);

        string lvStr = $"<color={(levelOk ? "#1C4F12" : "#B8281E")}><b>Lv {node.requiredLevel}</b></color>";
        string rpStr = $"<color={(rpOk || unlocked ? "#1A5C8F" : "#B8281E")}><b>{node.researchPointCost} RP</b></color>";
        string znStr = $"<color={(zoneOk ? "#1C4F12" : "#B8281E")}><b>{node.zoneLabel}</b></color>";

        string bodyText =
            $"<b>Syarat:</b> {lvStr}  •  {rpStr}  •  {znStr}\n" +
            $"<color=#755E38>{node.dec2026Note}</color>\n" +
            $"<color=#1C4F12><b>Kurva Belajar:</b> Lv {fundTier}/{TechTreeManager.MaxFundingTier}  •  " +
            $"Biaya: <b>-{costDiscPct}%</b> ({discountedCoinCost} Coin)  •  " +
            $"Risiko: <b>-{riskDiscPct}%</b></color>";
        AddLayoutText(rt, "Body", bodyText, 14f, FontStyles.Normal, ThemeUI.ActiveTextColor);

        string nodeId = node.id;
        if (!unlocked)
        {
            bool canUnlock = mgr.CanUnlockNode(nodeId, out string unlockFail);
            string btnLabel = node.researchPointCost > 0
                ? $"Buka Node ({node.researchPointCost} RP)"
                : "Buka Node (0 RP)";

            Button unlockBtn = CreateLayoutButton(rt, "UnlockBtn", btnLabel,
                canUnlock ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary, 40f);
            unlockBtn.onClick.AddListener(() =>
            {
                if (mgr.TryUnlockNode(nodeId))
                {
                    SetFeedback($"[OK] {node.displayName} berhasil dibuka!", false);
                    TycoonManager.Instance?.hudManager?.ShowEducationToast($"[OK] Node <b>{node.displayName}</b> dibuka!");
                }
                else
                {
                    SetFeedback($"[TERKUNCI] {unlockFail}", true);
                }
            });
        }
        else
        {
            bool canFund = mgr.CanFundResearch(nodeId, out int nextCoin, out int nextRp, out string fundFail);
            bool isMaxed = fundTier >= TechTreeManager.MaxFundingTier;

            string btnLabel = isMaxed
                ? $"Riset Maksimal (Lv {fundTier}/{TechTreeManager.MaxFundingTier})"
                : $"Danai Riset (Lv {fundTier}/{TechTreeManager.MaxFundingTier}) • {nextCoin} Coin + {nextRp} RP";

            Button fundBtn = CreateLayoutButton(rt, "FundBtn", btnLabel,
                isMaxed ? ThemeUI.ButtonRole.Secondary : (canFund ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary), 40f);
            fundBtn.interactable = !isMaxed;
            if (!isMaxed)
            {
                fundBtn.onClick.AddListener(() =>
                {
                    if (mgr.TryFundResearch(nodeId))
                    {
                        int newTier = mgr.GetFundingTier(nodeId);
                        int newCostPct = Mathf.RoundToInt((1f - mgr.GetCostMultiplier(nodeId)) * 100f);
                        int newRiskPct = Mathf.RoundToInt((1f - mgr.GetBreakdownRiskMultiplier(nodeId)) * 100f);
                        SetFeedback($"[OK] Riset {node.displayName} naik ke Lv {newTier}/3 (-{newCostPct}% biaya, -{newRiskPct}% risiko)!", false);
                    }
                    else
                    {
                        SetFeedback($"[!] {fundFail}", true);
                    }
                });
            }
        }
    }

    void SetFeedback(string message, bool isError)
    {
        lastFeedbackMessage = message;
        lastFeedbackIsError = isError;
        RefreshContent();
    }

    void UpdateFilterButtonStyles()
    {
        for (int i = 0; i < filterButtons.Length; i++)
        {
            if (filterButtons[i] != null)
            {
                ThemeUI.ApplyGlossyButtonRole(filterButtons[i],
                    i == filterIndex ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary);
            }
        }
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

        GameObject canvasGo = new GameObject("TechTreeCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 56;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        RectTransform overlay = ThemeUI.CreateOverlay("TechTreeOverlay", canvasGo.transform, ThemeUI.Colors.OverlayDim, true);
        panelRoot = overlay.gameObject;

        RectTransform card = ThemeUI.CreateRibbonCard("TechTreeWindow", overlay, "POHON TEKNOLOGI ENERGI",
            new Vector2(1540f, 900f), 460f, () => SetOpen(false));

        // Bar statistik inset krem
        RectTransform statsBar = ThemeUI.CreateCard("StatsBar", card, new Vector2(0.5f, 1f), new Vector2(0f, -56f),
            new Vector2(1476f, 44f), true);
        statsBar.pivot = new Vector2(0.5f, 1f);
        headerStatsText = ThemeUI.CreateLabel("HeaderStats", statsBar, "", 16.5f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1440f, 34f));

        // Baris filter tier
        string[] filterLabels = { "Semua (3 Kolom)", "Komersial (4)", "Pilot (5)", "Riset (3)" };
        float xCursor = 32f;
        for (int i = 0; i < filterLabels.Length; i++)
        {
            int idx = i;
            float width = i == 0 ? 210f : 168f;
            Button fb = ThemeUI.CreateGlossyButton("Filter_" + i, card, filterLabels[i],
                new Vector2(0f, 1f), new Vector2(xCursor, -112f), new Vector2(width, 42f),
                i == 0 ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary, () => SetFilter(idx), 15.5f);
            fb.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            filterButtons[i] = fb;
            xCursor += width + 10f;
        }

        // Banner feedback aksi
        feedbackBannerText = ThemeUI.CreateLabel("FeedbackBanner", card, "", 14.5f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.MidlineRight, new Vector2(1f, 1f), new Vector2(-32f, -112f), new Vector2(710f, 42f));
        feedbackBannerText.rectTransform.pivot = new Vector2(1f, 1f);

        // Area Scroll bertema Inset Krem
        RectTransform scrollRoot = ThemeUI.CreateCard("ScrollView", card, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
        scrollRoot.anchorMin = Vector2.zero;
        scrollRoot.anchorMax = Vector2.one;
        scrollRoot.offsetMin = new Vector2(32f, 56f);
        scrollRoot.offsetMax = new Vector2(-32f, -166f);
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

        // Footer wajib
        var footer = ThemeUI.CreateLabel("Footer", card,
            "Data per Desember 2026, dapat berubah.  •  Tekan <b>[T]</b> atau <b>[Esc]</b> untuk menutup.",
            14f, FontStyles.Italic, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(34f, 18f), new Vector2(1200f, 28f));
        footer.rectTransform.pivot = new Vector2(0f, 0f);
    }

    TMP_Text AddLayoutText(RectTransform parent, string name, string text, float fontSize, FontStyles style, Color color)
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
        tmp.lineSpacing = 3.5f;
        tmp.raycastTarget = false;
        return tmp;
    }

    Button CreateLayoutButton(RectTransform parent, string name, string label, ThemeUI.ButtonRole role, float height)
    {
        Button btn = ThemeUI.CreateGlossyButton(name, parent, label, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(200f, height), role, null, 14.5f);
        LayoutElement le = btn.gameObject.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
        TMP_Text lbl = btn.GetComponentInChildren<TMP_Text>();
        if (lbl != null)
        {
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = Vector2.one;
            lbl.rectTransform.offsetMin = new Vector2(10f, 2f);
            lbl.rectTransform.offsetMax = new Vector2(-10f, -2f);
            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = 11.5f;
            lbl.fontSizeMax = 14.5f;
        }
        return btn;
    }
}
