using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Antarmuka Pohon Teknologi Energi Bersih bergaya dark-teal glass (konsisten dengan EnergyCodexUI).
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
    private TMP_FontAsset uiFont;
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
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen || Input.GetKeyDown(KeyCode.Escape)))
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
                $"<b>Level {level}</b>   •   <color=#7CE8FF><b>Research Points: {rp} RP</b></color>   •   " +
                $"<color=#FFD24D><b>EcoCoin: {coins}</b></color>";
        }

        if (feedbackBannerText != null)
        {
            if (string.IsNullOrEmpty(lastFeedbackMessage))
            {
                feedbackBannerText.text =
                    "<color=#A9BCC4>Pilih node untuk membuka teknologi atau klik [Danai Riset] untuk kurva belajar (-8% biaya, -10% risiko bencana per tingkat).</color>";
            }
            else
            {
                string color = lastFeedbackIsError ? "#FF8080" : "#80FFAA";
                feedbackBannerText.text = $"<color={color}>{lastFeedbackMessage}</color>";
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

        CreateTierColumn(rowRt, mgr, MaturityTier.Komersial, "KOMERSIAL (4)", "#3DDC84");
        CreateTierColumn(rowRt, mgr, MaturityTier.Pilot, "PILOT (5)", "#FFC93C");
        CreateTierColumn(rowRt, mgr, MaturityTier.Riset, "RISET — BELUM KOMERSIAL (3)", "#FF8566");
    }

    void RenderSingleTierColumn(TechTreeManager mgr, MaturityTier tier)
    {
        string heading = tier == MaturityTier.Komersial
            ? "KOMERSIAL (4)"
            : tier == MaturityTier.Pilot ? "PILOT (5)" : "RISET — BELUM KOMERSIAL (3)";
        string hex = tier == MaturityTier.Komersial
            ? "#3DDC84"
            : tier == MaturityTier.Pilot ? "#FFC93C" : "#FF8566";
        CreateTierColumn(scrollContentRt, mgr, tier, heading, hex);
    }

    void CreateTierColumn(RectTransform parent, TechTreeManager mgr, MaturityTier tier, string heading, string hexColor)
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

        // Header kolom
        GameObject hdr = new GameObject("ColumnHeader", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        RectTransform hdrRt = hdr.GetComponent<RectTransform>();
        hdrRt.SetParent(colRt, false);
        hdr.GetComponent<Image>().color = new Color(0.10f, 0.19f, 0.24f, 0.96f);
        VerticalLayoutGroup hdrVlg = hdr.GetComponent<VerticalLayoutGroup>();
        hdrVlg.padding = new RectOffset(14, 14, 10, 10);
        hdrVlg.childControlWidth = true;
        hdrVlg.childControlHeight = true;
        hdrVlg.childForceExpandWidth = true;
        hdrVlg.childForceExpandHeight = false;

        AddLayoutText(hdrRt, "ColTitle", $"<color={hexColor}><b>{heading}</b></color>", 18f, FontStyles.Bold, Color.white);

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
            ? new Color(0.09f, 0.19f, 0.19f, 0.96f)
            : new Color(0.07f, 0.12f, 0.16f, 0.92f);

        GameObject card = new GameObject("Node_" + node.id, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        card.GetComponent<Image>().color = cardBg;

        VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 12, 12);
        vlg.spacing = 6f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        string tierHex = node.maturityTier == MaturityTier.Komersial
            ? "#3DDC84"
            : node.maturityTier == MaturityTier.Pilot ? "#FFC93C" : "#FF8566";
        string statusTag = unlocked
            ? "<color=#3DDC84><b>[OK] TERBUKA</b></color>"
            : "<color=#FF8566><b>[TERKUNCI]</b></color>";
        string nonRenewTag = node.isNonRenewableClean
            ? "\n<color=#FFB84D><b>[Bersih, bukan terbarukan]</b></color>"
            : "";

        string titleText =
            $"<b>{node.displayName}</b>   <size=78%>{statusTag}</size>\n" +
            $"<size=76%><color={tierHex}>[{node.GetMaturityLabel()}]</color></size>{nonRenewTag}";
        AddLayoutText(rt, "Title", titleText, 18f, FontStyles.Bold, Color.white);

        int currentLevel = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        bool levelOk = currentLevel >= node.requiredLevel;
        bool rpOk = mgr.ResearchPoints >= node.researchPointCost;
        bool zoneOk = mgr.IsZoneRequirementMet(node, out _);

        string lvStr = $"<color={(levelOk ? "#80FFAA" : "#FF9999")}>Lv {node.requiredLevel}</color>";
        string rpStr = $"<color={(rpOk || unlocked ? "#7CE8FF" : "#FF9999")}>{node.researchPointCost} RP</color>";
        string znStr = $"<color={(zoneOk ? "#80FFAA" : "#FF9999")}>{node.zoneLabel}</color>";

        string bodyText =
            $"<b>Syarat:</b> {lvStr}  •  {rpStr}  •  {znStr}\n" +
            $"<color=#CBD5E1>{node.dec2026Note}</color>\n" +
            $"<color=#D8F3E5><b>Kurva Belajar:</b> Lv {fundTier}/{TechTreeManager.MaxFundingTier}  •  " +
            $"Biaya Bangun: <b>-{costDiscPct}%</b> ({discountedCoinCost} Coin)  •  " +
            $"Risiko Bencana: <b>-{riskDiscPct}%</b></color>";
        AddLayoutText(rt, "Body", bodyText, 14.5f, FontStyles.Normal, new Color(0.88f, 0.93f, 0.95f));

        // Tombol aksi node
        string nodeId = node.id;
        if (!unlocked)
        {
            bool canUnlock = mgr.CanUnlockNode(nodeId, out string unlockFail);
            string btnLabel = node.researchPointCost > 0
                ? $"Buka Node ({node.researchPointCost} RP)"
                : "Buka Node (0 RP)";
            Color btnColor = canUnlock
                ? new Color(0.24f, 0.86f, 0.52f, 1f)
                : new Color(1f, 1f, 1f, 0.14f);
            Color txtColor = canUnlock ? new Color(0.03f, 0.18f, 0.10f) : new Color(0.75f, 0.82f, 0.85f);

            Button unlockBtn = CreateLayoutButton(rt, "UnlockBtn", btnLabel, btnColor, txtColor, 38f);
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
                ? $"Danai Riset (Lv {fundTier}/{TechTreeManager.MaxFundingTier} - Maksimal)"
                : $"Danai Riset (Lv {fundTier}/{TechTreeManager.MaxFundingTier}) • {nextCoin} Coin + {nextRp} RP";

            Color btnColor = isMaxed
                ? new Color(0.16f, 0.34f, 0.30f, 0.85f)
                : canFund
                    ? new Color(0.29f, 0.66f, 0.91f, 1f)
                    : new Color(1f, 1f, 1f, 0.14f);
            Color txtColor = isMaxed
                ? new Color(0.70f, 0.92f, 0.82f)
                : canFund ? new Color(0.03f, 0.12f, 0.20f) : new Color(0.75f, 0.82f, 0.85f);

            Button fundBtn = CreateLayoutButton(rt, "FundBtn", btnLabel, btnColor, txtColor, 38f);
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
            Button btn = filterButtons[i];
            if (btn == null) continue;
            bool selected = i == filterIndex;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = selected
                    ? new Color(0.24f, 0.86f, 0.52f, 0.95f)
                    : new Color(1f, 1f, 1f, 0.12f);
            }
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt != null)
            {
                txt.color = selected ? new Color(0.03f, 0.18f, 0.10f) : Color.white;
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

        uiFont = AssemblyVisualBuilder.ResolveProjectFont();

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

        panelRoot = new GameObject("TechTreeOverlay", typeof(RectTransform), typeof(Image));
        RectTransform ort = panelRoot.GetComponent<RectTransform>();
        ort.SetParent(canvasGo.transform, false);
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;
        panelRoot.GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.07f, 0.78f);

        GameObject window = new GameObject("TechTreeWindow", typeof(RectTransform), typeof(Image));
        RectTransform wrt = window.GetComponent<RectTransform>();
        wrt.SetParent(ort, false);
        wrt.anchorMin = wrt.anchorMax = wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.sizeDelta = new Vector2(1540f, 900f);
        window.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.14f, 0.97f);

        // Header
        CreateSimpleText("Title", wrt, "POHON TEKNOLOGI ENERGI BERSIH", 28f, FontStyles.Bold, Color.white,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(36f, -24f), new Vector2(780f, 40f));

        headerStatsText = CreateSimpleText("HeaderStats", wrt, "", 17f, FontStyles.Normal, new Color(0.84f, 0.92f, 0.95f),
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(36f, -64f), new Vector2(960f, 28f));

        Button closeBtn = CreateSimpleButton("CloseBtn", wrt, "Tutup [T]",
            new Vector2(1f, 1f), new Vector2(-32f, -26f), new Vector2(160f, 44f),
            new Color(1f, 1f, 1f, 0.16f), Color.white);
        closeBtn.onClick.AddListener(() => SetOpen(false));

        // Baris filter tier
        string[] filterLabels = { "Semua (3 Kolom)", "Komersial (4)", "Pilot (5)", "Riset (3)" };
        float xCursor = 36f;
        for (int i = 0; i < filterLabels.Length; i++)
        {
            int idx = i;
            float width = i == 0 ? 210f : 170f;
            Button fb = CreateSimpleButton("Filter_" + i, wrt, filterLabels[i],
                new Vector2(0f, 1f), new Vector2(xCursor, -104f), new Vector2(width, 42f),
                new Color(1f, 1f, 1f, 0.12f), Color.white);
            fb.onClick.AddListener(() => SetFilter(idx));
            filterButtons[i] = fb;
            xCursor += width + 12f;
        }

        // Banner feedback aksi
        feedbackBannerText = CreateSimpleText("FeedbackBanner", wrt, "", 15f, FontStyles.Normal, new Color(0.74f, 0.84f, 0.88f),
            TextAlignmentOptions.MidlineRight, new Vector2(1f, 1f), new Vector2(-32f, -104f), new Vector2(720f, 42f));

        // Area Scroll
        GameObject scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        RectTransform srt = scrollGo.GetComponent<RectTransform>();
        srt.SetParent(wrt, false);
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(32f, 56f);
        srt.offsetMax = new Vector2(-32f, -162f);
        scrollGo.GetComponent<Image>().color = new Color(0.03f, 0.07f, 0.09f, 0.72f);

        GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        scrollContentRt = contentGo.GetComponent<RectTransform>();
        scrollContentRt.SetParent(srt, false);
        scrollContentRt.anchorMin = new Vector2(0f, 1f);
        scrollContentRt.anchorMax = new Vector2(1f, 1f);
        scrollContentRt.pivot = new Vector2(0.5f, 1f);
        scrollContentRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 16, 16);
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

        // Footer wajib
        CreateSimpleText("Footer", wrt,
            "Data per Desember 2026, dapat berubah. • Tekan [T] untuk menutup.",
            15f, FontStyles.Italic, new Color(0.66f, 0.74f, 0.77f),
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(36f, 16f), new Vector2(1200f, 28f));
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
        tmp.lineSpacing = 3.5f;
        tmp.raycastTarget = false;
    }

    Button CreateLayoutButton(RectTransform parent, string name, string label, Color bgColor, Color textColor, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        go.GetComponent<Image>().color = bgColor;

        LayoutElement le = go.GetComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;

        Button btn = go.GetComponent<Button>();
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform lrt = lblGo.GetComponent<RectTransform>();
        lrt.SetParent(rt, false);
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(10f, 2f);
        lrt.offsetMax = new Vector2(-10f, -2f);

        TextMeshProUGUI tmp = lblGo.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = label;
        tmp.fontSize = 15.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return btn;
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

        CreateSimpleText("Label", rt, label, 17f, FontStyles.Bold, textColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return btn;
    }
}
