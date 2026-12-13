using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Antarmuka Pohon Teknologi (Skill Tree bercabang) Energi Bersih bergaya kartun (ThemeUI).
/// Menampilkan 12 node dalam 3 kolom tier (Komersial -> Pilot -> Riset Endgame) dengan garis konektor
/// antar cabang rumpun energi serta panel inspektor detail (Buka Node & Danai Riset 0/3..3/3).
/// Dibuka/ditutup dengan [T], [Esc], atau Circle PS4.
/// </summary>
public class TechTreeUI : MonoBehaviour
{
    public static TechTreeUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    struct NodeLayout
    {
        public string id;
        public string shortName;
        public int col;       // 0 = Komersial, 1 = Pilot, 2 = Riset Endgame
        public float row;     // 0..4 (top to bottom)
        public ThemeIcons.IconKind icon;
        public Color accent;
    }

    static readonly NodeLayout[] TreeLayout =
    {
        // Jalur Surya (Row 0)
        new NodeLayout { id = "plts_silikon",      shortName = "PLTS Silikon",     col = 0, row = 0.0f, icon = ThemeIcons.IconKind.Sun,  accent = new Color(0.95f, 0.70f, 0.14f) },
        new NodeLayout { id = "perovskite_tandem", shortName = "Tandem Perovskit", col = 1, row = 0.0f, icon = ThemeIcons.IconKind.Sun,  accent = new Color(0.96f, 0.56f, 0.14f) },
        new NodeLayout { id = "sbsp_orbital",      shortName = "Surya Orbital\n(SBSP)", col = 2, row = 0.35f, icon = ThemeIcons.IconKind.Star, accent = new Color(0.54f, 0.34f, 0.86f) },

        // Jalur Angin (Row 1)
        new NodeLayout { id = "pltb_angin",        shortName = "PLTB Angin",       col = 0, row = 1.0f, icon = ThemeIcons.IconKind.Wind, accent = new Color(0.18f, 0.66f, 0.88f) },
        new NodeLayout { id = "awe_skykite",       shortName = "Layang AWE",       col = 1, row = 1.0f, icon = ThemeIcons.IconKind.Wind, accent = new Color(0.14f, 0.54f, 0.86f) },

        // Jalur Air & Laut (Row 2..3)
        new NodeLayout { id = "pltmh_mikrohidro",  shortName = "PLTMH Hidro",      col = 0, row = 2.5f, icon = ThemeIcons.IconKind.Drop, accent = new Color(0.14f, 0.64f, 0.72f) },
        new NodeLayout { id = "gelombang_laut",    shortName = "Gelombang Laut",   col = 1, row = 2.0f, icon = ThemeIcons.IconKind.Drop, accent = new Color(0.16f, 0.56f, 0.82f) },
        new NodeLayout { id = "osmotik",           shortName = "Osmotik (RED)",    col = 1, row = 3.0f, icon = ThemeIcons.IconKind.Drop, accent = new Color(0.14f, 0.68f, 0.64f) },
        new NodeLayout { id = "otec",              shortName = "OTEC Laut Dalam",  col = 2, row = 2.5f, icon = ThemeIcons.IconKind.Drop, accent = new Color(0.24f, 0.44f, 0.86f) },

        // Jalur Panas Bumi & Masa Depan (Row 4)
        new NodeLayout { id = "pltp_konvensional", shortName = "PLTP Panas Bumi",  col = 0, row = 4.0f, icon = ThemeIcons.IconKind.Bolt, accent = new Color(0.86f, 0.38f, 0.16f) },
        new NodeLayout { id = "egs_geothermal",    shortName = "EGS Geotermal",    col = 1, row = 4.0f, icon = ThemeIcons.IconKind.Bolt, accent = new Color(0.90f, 0.30f, 0.16f) },
        new NodeLayout { id = "fusi_smr",          shortName = "Fusi / SMR",       col = 2, row = 4.0f, icon = ThemeIcons.IconKind.Bolt, accent = new Color(0.70f, 0.24f, 0.78f) },
    };

    static readonly (string fromId, string toId)[] TreeEdges =
    {
        ("plts_silikon", "perovskite_tandem"),
        ("perovskite_tandem", "sbsp_orbital"),
        ("pltb_angin", "awe_skykite"),
        ("awe_skykite", "sbsp_orbital"),
        ("pltmh_mikrohidro", "gelombang_laut"),
        ("pltmh_mikrohidro", "osmotik"),
        ("gelombang_laut", "otec"),
        ("osmotik", "otec"),
        ("pltp_konvensional", "egs_geothermal"),
        ("egs_geothermal", "fusi_smr"),
    };

    private GameObject panelRoot;
    private RectTransform graphContainer;
    private RectTransform inspectorContainer;
    private TMP_Text headerStatsText;
    private TMP_Text feedbackBannerText;

    private string selectedNodeId = "plts_silikon";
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
            || OnboardingUI.IsOpen
            || Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetCancelDown()))
        {
            SetOpen(false);
            return;
        }

        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay || EnergyCodexUI.IsOpen
            || AssemblyMiniPuzzleUI.IsOpen || PrestigeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen || OnboardingUI.IsOpen)
            return;

        if (Input.GetKeyDown(KeyCode.T) || GamepadInput.GetTechTreeToggleDown())
        {
            SetOpen(!IsOpen);
        }
    }

    public void Toggle()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay || EnergyCodexUI.IsOpen
            || AssemblyMiniPuzzleUI.IsOpen || PrestigeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen || OnboardingUI.IsOpen)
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

    void SelectNode(string id)
    {
        selectedNodeId = id;
        lastFeedbackMessage = "";
        RefreshContent();
    }

    void RefreshContent()
    {
        if (!IsOpen || graphContainer == null || inspectorContainer == null) return;

        TechTreeManager mgr = TechTreeManager.EnsureExists();
        int level = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        int coins = TycoonManager.Instance != null ? TycoonManager.Instance.ecoCoins : 0;
        int rp = mgr != null ? mgr.ResearchPoints : 0;

        if (headerStatsText != null)
        {
            headerStatsText.text =
                $"<b>Level {level}</b>   •   <color=#1A5C8F><b>Research Points: {rp} RP</b></color>   •   " +
                $"<color=#945905><b>EcoCoin: {coins}</b></color>   •   <color=#5D4D2F>Klik node pada pohon untuk detail & riset</color>";
        }

        if (feedbackBannerText != null)
        {
            if (string.IsNullOrEmpty(lastFeedbackMessage))
            {
                feedbackBannerText.text =
                    "<color=#1C4F12><b>Jalur Skill Tree:</b></color> Tier 1 Komersial  ▶  Tier 2 Pilot  ▶  Tier 3 Riset Endgame  |  <b>Danai Riset</b> menurunkan biaya -8% & risiko -10% per tingkat (maks 3/3).";
            }
            else
            {
                string colorHex = lastFeedbackIsError ? "#B5382B" : "#1C4F12";
                feedbackBannerText.text = $"<color={colorHex}><b>{lastFeedbackMessage}</b></color>";
            }
        }

        ClearChildren(graphContainer);
        ClearChildren(inspectorContainer);

        BuildSkillTreeGraph(mgr);
        BuildInspectorPanel(mgr);
    }

    void BuildSkillTreeGraph(TechTreeManager mgr)
    {
        // Header 3 Kolom Tier
        string[] tierTitles = { "TIER 1 • KOMERSIAL", "TIER 2 • PILOT", "TIER 3 • RISET ENDGAME" };
        Color[] tierCols =
        {
            new Color(0.20f, 0.58f, 0.24f),
            new Color(0.84f, 0.56f, 0.14f),
            new Color(0.48f, 0.30f, 0.78f)
        };
        float[] colX = { -255f, 0f, 255f };

        for (int c = 0; c < 3; c++)
        {
            RectTransform hdr = ThemeUI.CreateSlicedBox($"TierHdr_{c}", graphContainer, ThemeUI.RibbonSprite, tierCols[c],
                new Vector2(0.5f, 1f), new Vector2(colX[c], -26f), new Vector2(216f, 34f));
            var lbl = ThemeUI.CreateLabel("Lbl", hdr, tierTitles[c], 13f, FontStyles.Bold, ThemeUI.Colors.TextWhite,
                TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(204f, 28f));
            ThemeUI.AddTextShadow(lbl);
        }

        // Hitung posisi setiap node (koordinat lokal terhadap center graphContainer)
        var posMap = new Dictionary<string, Vector2>();
        const float topY = 178f;
        const float rowStep = 98f;
        for (int i = 0; i < TreeLayout.Length; i++)
        {
            NodeLayout n = TreeLayout[i];
            posMap[n.id] = new Vector2(colX[n.col], topY - n.row * rowStep);
        }

        // Layer garis konektor di belakang node
        GameObject edgeLayer = new GameObject("EdgesLayer", typeof(RectTransform));
        RectTransform edgeRt = edgeLayer.GetComponent<RectTransform>();
        edgeRt.SetParent(graphContainer, false);
        edgeRt.anchorMin = edgeRt.anchorMax = new Vector2(0.5f, 0.5f);
        edgeRt.sizeDelta = graphContainer.sizeDelta;

        for (int i = 0; i < TreeEdges.Length; i++)
        {
            string aId = TreeEdges[i].fromId;
            string bId = TreeEdges[i].toId;
            if (!posMap.TryGetValue(aId, out Vector2 a) || !posMap.TryGetValue(bId, out Vector2 b)) continue;

            bool aUnlocked = mgr != null && mgr.IsUnlocked(aId);
            bool bUnlocked = mgr != null && mgr.IsUnlocked(bId);
            bool bReady = mgr != null && !bUnlocked && mgr.CanUnlockNode(bId, out _);

            Color lineColor = (aUnlocked && bUnlocked)
                ? new Color(0.24f, 0.72f, 0.28f, 0.95f)
                : (bReady ? new Color(0.92f, 0.68f, 0.14f, 0.95f) : new Color(0.62f, 0.54f, 0.40f, 0.55f));
            float thickness = (aUnlocked && bUnlocked) ? 6f : (bReady ? 5f : 4f);

            DrawConnector(edgeRt, a + new Vector2(96f, 0f), b + new Vector2(-96f, 0f), lineColor, thickness);
        }

        // Layer kartu node skill tree
        for (int i = 0; i < TreeLayout.Length; i++)
        {
            NodeLayout layout = TreeLayout[i];
            TechNodeDefinition def = mgr != null ? mgr.GetNode(layout.id) : null;
            if (def == null) continue;
            CreateSkillNodeButton(graphContainer, layout, def, mgr, posMap[layout.id]);
        }
    }

    static void DrawConnector(RectTransform parent, Vector2 start, Vector2 end, Color color, float thickness)
    {
        // Garis ortogonal rapi (horizontal -> vertikal -> horizontal) ala Skill Tree klasik
        float midX = (start.x + end.x) * 0.5f;
        CreateSegment(parent, start, new Vector2(midX, start.y), color, thickness);
        if (Mathf.Abs(start.y - end.y) > 1f)
            CreateSegment(parent, new Vector2(midX, start.y), new Vector2(midX, end.y), color, thickness);
        CreateSegment(parent, new Vector2(midX, end.y), end, color, thickness);

        // Panah kecil di ujung target
        GameObject arrow = new GameObject("ArrowTip", typeof(RectTransform), typeof(Image));
        RectTransform art = arrow.GetComponent<RectTransform>();
        art.SetParent(parent, false);
        art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
        art.anchoredPosition = end + new Vector2(-3f, 0f);
        art.sizeDelta = new Vector2(10f, 10f);
        art.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image aimg = arrow.GetComponent<Image>();
        aimg.color = color;
        aimg.raycastTarget = false;
    }

    static void CreateSegment(RectTransform parent, Vector2 a, Vector2 b, Color color, float thickness)
    {
        Vector2 delta = b - a;
        float len = delta.magnitude;
        if (len < 0.5f) return;

        GameObject go = new GameObject("EdgeSeg", typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = (a + b) * 0.5f;
        rt.sizeDelta = new Vector2(len + thickness * 0.5f, thickness);
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);

        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    void CreateSkillNodeButton(RectTransform parent, NodeLayout layout, TechNodeDefinition def, TechTreeManager mgr, Vector2 pos)
    {
        bool unlocked = mgr.IsUnlocked(def.id);
        bool canUnlock = !unlocked && mgr.CanUnlockNode(def.id, out _);
        int fundTier = mgr.GetFundingTier(def.id);
        bool selected = selectedNodeId == def.id;

        Color bgColor = unlocked
            ? new Color(0.90f, 0.96f, 0.80f, 1f)
            : (canUnlock ? new Color(1.00f, 0.94f, 0.72f, 1f) : new Color(0.91f, 0.86f, 0.76f, 0.94f));

        GameObject cardGo = new GameObject($"Node_{def.id}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        RectTransform rt = cardGo.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(198f, 78f);

        Image bg = cardGo.GetComponent<Image>();
        bg.sprite = ThemeUI.CardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor;

        Outline outline = cardGo.GetComponent<Outline>();
        outline.effectColor = selected
            ? new Color(0.96f, 0.62f, 0.06f, 1f)
            : (unlocked ? new Color(0.22f, 0.62f, 0.22f, 0.85f) : new Color(0.45f, 0.36f, 0.22f, 0.45f));
        outline.effectDistance = selected ? new Vector2(3.5f, -3.5f) : new Vector2(2f, -2f);

        Button btn = cardGo.GetComponent<Button>();
        btn.targetGraphic = bg;
        string capturedId = def.id;
        btn.onClick.AddListener(() => SelectNode(capturedId));

        // Ikon lingkaran rumpun energi di kiri
        Color badgeBg = unlocked ? layout.accent : (canUnlock ? new Color(0.86f, 0.60f, 0.14f) : new Color(0.55f, 0.50f, 0.44f));
        Image badge = ThemeUI.CreateCircleBadge("IconBadge", rt, badgeBg, new Vector2(0f, 0.5f), new Vector2(30f, 0f), 42f);
        ThemeUI.CreateIcon("Icon", badge.transform, layout.icon, ThemeUI.Colors.TextWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));

        // Nama singkat node
        TMP_Text nameLbl = ThemeUI.CreateLabel("Title", rt, layout.shortName, 13.5f, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(58f, -10f), new Vector2(132f, 36f));
        nameLbl.rectTransform.pivot = new Vector2(0f, 1f);
        nameLbl.enableAutoSizing = true;
        nameLbl.fontSizeMin = 11f;
        nameLbl.fontSizeMax = 13.5f;

        // Status + 3 pips Danai Riset di bawah
        string statusLine;
        if (unlocked)
        {
            string pips = "";
            for (int p = 0; p < TechTreeManager.MaxFundingTier; p++)
                pips += p < fundTier ? "<color=#D48206>★</color>" : "<color=#A69A82>☆</color>";
            statusLine = $"<color=#1C5E18><b>TERBUKA</b></color>  {pips}";
        }
        else if (canUnlock)
        {
            statusLine = $"<color=#945905><b>SIAP • {def.researchPointCost} RP</b></color>";
        }
        else
        {
            statusLine = $"<color=#7A5B44>Lv {def.requiredLevel} • {def.researchPointCost} RP</color>";
        }

        TMP_Text stLbl = ThemeUI.CreateLabel("Status", rt, statusLine, 12f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.BottomLeft, new Vector2(0f, 0f), new Vector2(58f, 10f), new Vector2(132f, 22f));
        stLbl.rectTransform.pivot = new Vector2(0f, 0f);
    }

    void BuildInspectorPanel(TechTreeManager mgr)
    {
        TechNodeDefinition node = mgr != null ? mgr.GetNode(selectedNodeId) : null;
        if (node == null && mgr != null && mgr.AllNodes.Count > 0)
        {
            node = mgr.AllNodes[0];
            selectedNodeId = node.id;
        }
        if (node == null) return;

        bool unlocked = mgr.IsUnlocked(node.id);
        int fundTier = mgr.GetFundingTier(node.id);
        string unlockReason = "";
        bool canUnlock = !unlocked && mgr.CanUnlockNode(node.id, out unlockReason);
        string fundReason = "";
        int fundCoins = 0, fundRp = 0;
        bool canFund = unlocked && mgr.CanFundResearch(node.id, out fundCoins, out fundRp, out fundReason);
        int discountPct = Mathf.RoundToInt((1f - mgr.GetCostMultiplier(node.id)) * 100f);
        int riskPct = Mathf.RoundToInt((1f - mgr.GetBreakdownRiskMultiplier(node.id)) * 100f);
        int currentLevel = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        bool zoneOk = mgr.IsZoneRequirementMet(node, out string zoneFail);

        // Badge kategori atas
        Color tierColor = node.maturityTier == MaturityTier.Komersial
            ? new Color(0.20f, 0.58f, 0.24f)
            : (node.maturityTier == MaturityTier.Pilot ? new Color(0.84f, 0.56f, 0.14f) : new Color(0.48f, 0.30f, 0.78f));

        RectTransform badgeRt = ThemeUI.CreateSlicedBox("CatBadge", inspectorContainer, ThemeUI.RibbonSprite, tierColor,
            new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(280f, 32f));
        var badgeTxt = ThemeUI.CreateLabel("Txt", badgeRt, node.GetMaturityLabel().ToUpperInvariant(), 13f, FontStyles.Bold,
            ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(264f, 26f));
        ThemeUI.AddTextShadow(badgeTxt);

        // Judul Node
        TMP_Text title = ThemeUI.CreateLabel("NodeTitle", inspectorContainer, node.displayName, 21f, FontStyles.Bold,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(18f, -52f), new Vector2(294f, 54f));
        title.rectTransform.pivot = new Vector2(0f, 1f);
        title.enableAutoSizing = true;
        title.fontSizeMin = 16f;
        title.fontSizeMax = 21f;

        // Lokasi Zona + Harga Dasar
        int discountedCoin = mgr.GetDiscountedCoinCost(node.id, node.baseCoinCost);
        string metaStr = $"<b>Lokasi:</b> {node.zoneLabel}\n<b>Biaya Bangun:</b> {discountedCoin} EcoCoin";
        if (discountPct > 0) metaStr += $" <color=#1C5E18>(-{discountPct}%)</color>";
        if (node.isNonRenewableClean) metaStr += "\n<color=#8C2D19><i>*Energi rendah karbon non-terbarukan</i></color>";

        TMP_Text meta = ThemeUI.CreateLabel("Meta", inspectorContainer, metaStr, 14f, FontStyles.Normal,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(18f, -108f), new Vector2(294f, 68f));
        meta.rectTransform.pivot = new Vector2(0f, 1f);
        meta.lineSpacing = 4f;

        // Catatan Edukasi Dunia Nyata
        RectTransform noteBox = ThemeUI.CreateCard("NoteBox", inspectorContainer, new Vector2(0.5f, 1f), new Vector2(0f, -180f),
            new Vector2(296f, 128f), true);
        noteBox.pivot = new Vector2(0.5f, 1f);
        noteBox.GetComponent<Image>().color = ThemeUI.Colors.CreamRow;
        TMP_Text noteTxt = ThemeUI.CreateLabel("NoteTxt", noteBox,
            $"<b>Wawasan Energi (2026):</b>\n{node.dec2026Note}", 13.5f, FontStyles.Normal,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(268f, 106f));
        noteTxt.rectTransform.pivot = new Vector2(0f, 1f);
        noteTxt.enableAutoSizing = true;
        noteTxt.fontSizeMin = 11.5f;
        noteTxt.fontSizeMax = 13.5f;
        noteTxt.lineSpacing = 3f;

        // Syarat & Status Kurva Belajar
        string lvMark = currentLevel >= node.requiredLevel ? "<color=#1C5E18>[OK]</color>" : "<color=#B5382B>[X]</color>";
        string znMark = zoneOk ? "<color=#1C5E18>[OK]</color>" : "<color=#B5382B>[X]</color>";
        string rpMark = mgr.ResearchPoints >= node.researchPointCost ? "<color=#1C5E18>[OK]</color>" : "<color=#B5382B>[X]</color>";

        string reqStr = unlocked
            ? $"<color=#1C5E18><b>STATUS: NODE TERBUKA</b></color>\n" +
              $"• Pendanaan Riset: <b>{fundTier} / {TechTreeManager.MaxFundingTier}</b>\n" +
              $"• Diskon Biaya Bangun: <b>-{discountPct}%</b>\n" +
              $"• Penurunan Risiko Rusak: <b>-{riskPct}%</b>"
            : $"<b>SYARAT MEMBUKA NODE:</b>\n" +
              $"{lvMark} Level pemain ≥ {node.requiredLevel} (kini Lv {currentLevel})\n" +
              $"{znMark} {(zoneOk ? "Zona terbuka" : zoneFail)}\n" +
              $"{rpMark} Biaya riset: {node.researchPointCost} RP (kini {mgr.ResearchPoints} RP)";

        TMP_Text reqTxt = ThemeUI.CreateLabel("ReqTxt", inspectorContainer, reqStr, 13.5f, FontStyles.Normal,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(18f, -318f), new Vector2(294f, 104f));
        reqTxt.rectTransform.pivot = new Vector2(0f, 1f);
        reqTxt.lineSpacing = 5f;

        // Tombol Aksi Utama di bawah Inspektor
        if (!unlocked)
        {
            string btnLabel = canUnlock ? $"BUKA NODE ({node.researchPointCost} RP)" : "TERKUNCI";
            Button unlockBtn = ThemeUI.CreateGlossyButton("UnlockBtn", inspectorContainer, btnLabel,
                new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(288f, 50f),
                canUnlock ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary,
                () => HandleUnlockClick(node.id), 15.5f);
            unlockBtn.interactable = canUnlock;
            ThemeUI.ApplyGlossyButtonRole(unlockBtn, canUnlock ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary, canUnlock);

            if (!canUnlock && !string.IsNullOrEmpty(unlockReason))
            {
                TMP_Text hint = ThemeUI.CreateLabel("LockHint", inspectorContainer, unlockReason, 12f, FontStyles.Italic,
                    new Color(0.68f, 0.22f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(294f, 24f));
                hint.enableAutoSizing = true;
                hint.fontSizeMin = 10.5f;
                hint.fontSizeMax = 12f;
            }
        }
        else if (fundTier < TechTreeManager.MaxFundingTier)
        {
            mgr.GetNextFundingCost(node.id, out int nextCoins, out int nextRp);
            string btnLabel = $"DANAI RISET ({nextCoins} Coin + {nextRp} RP)";
            Button fundBtn = ThemeUI.CreateGlossyButton("FundBtn", inspectorContainer, btnLabel,
                new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(288f, 50f),
                canFund ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary,
                () => HandleFundClick(node.id), 14f);
            fundBtn.interactable = canFund;
            ThemeUI.ApplyGlossyButtonRole(fundBtn, canFund ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary, canFund);

            if (!canFund && !string.IsNullOrEmpty(fundReason))
            {
                TMP_Text hint = ThemeUI.CreateLabel("FundHint", inspectorContainer, fundReason, 12f, FontStyles.Italic,
                    new Color(0.68f, 0.22f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(294f, 24f));
                hint.enableAutoSizing = true;
                hint.fontSizeMin = 10.5f;
                hint.fontSizeMax = 12f;
            }
        }
        else
        {
            Button maxBtn = ThemeUI.CreateGlossyButton("MaxBtn", inspectorContainer, "RISET MAKSIMAL (3/3) ★",
                new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(288f, 50f),
                ThemeUI.ButtonRole.Secondary, null, 15f);
            maxBtn.interactable = false;
            ThemeUI.ApplyGlossyButtonRole(maxBtn, ThemeUI.ButtonRole.Secondary, false);
        }
    }

    void HandleUnlockClick(string nodeId)
    {
        TechTreeManager mgr = TechTreeManager.EnsureExists();
        if (mgr == null) return;
        if (mgr.CanUnlockNode(nodeId, out string failReason) && mgr.TryUnlockNode(nodeId))
        {
            TechNodeDefinition node = mgr.GetNode(nodeId);
            lastFeedbackMessage = $"Berhasil membuka {node.displayName}! Situs terkait kini siap dibangun di {node.zoneLabel}.";
            lastFeedbackIsError = false;
        }
        else
        {
            lastFeedbackMessage = string.IsNullOrEmpty(failReason) ? "Syarat pembukaan node belum terpenuhi." : failReason;
            lastFeedbackIsError = true;
        }
        RefreshContent();
    }

    void HandleFundClick(string nodeId)
    {
        TechTreeManager mgr = TechTreeManager.EnsureExists();
        if (mgr == null) return;
        if (mgr.CanFundResearch(nodeId, out _, out _, out string failReason) && mgr.TryFundResearch(nodeId))
        {
            TechNodeDefinition node = mgr.GetNode(nodeId);
            int tier = mgr.GetFundingTier(nodeId);
            lastFeedbackMessage = $"Pendanaan riset {node.displayName} naik ke Tingkat {tier}/{TechTreeManager.MaxFundingTier}!";
            lastFeedbackIsError = false;
        }
        else
        {
            lastFeedbackMessage = string.IsNullOrEmpty(failReason) ? "Dana EcoCoin atau RP belum mencukupi." : failReason;
            lastFeedbackIsError = true;
        }
        RefreshContent();
    }

    void BuildUi()
    {
        ThemeUI.EnsureAssets();
        EnsureEventSystemExists();

        Canvas canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 140;

        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (gameObject.GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        RectTransform overlay = ThemeUI.CreateOverlay("TechTreeOverlay", transform, ThemeUI.Colors.OverlayDim, true);
        panelRoot = overlay.gameObject;

        RectTransform windowRt = ThemeUI.CreateRibbonCard("TechTreeWindow", overlay, "SKILL TREE • ENERGI BERSIH",
            new Vector2(1180f, 740f), 460f, () => SetOpen(false));

        // Stats Bar
        RectTransform statsBar = ThemeUI.CreateCard("StatsBar", windowRt, new Vector2(0.5f, 1f), new Vector2(0f, -54f),
            new Vector2(1120f, 44f), true);
        statsBar.pivot = new Vector2(0.5f, 1f);
        headerStatsText = ThemeUI.CreateLabel("HeaderStats", statsBar, "", 16f, FontStyles.Normal,
            ThemeUI.ActiveTextColor, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 34f));

        // Area Kiri: Visual Skill Tree Graph (760 x 540)
        RectTransform graphCard = ThemeUI.CreateCard("GraphCard", windowRt, new Vector2(0f, 1f), new Vector2(30f, -110f),
            new Vector2(760f, 540f), true);
        graphCard.pivot = new Vector2(0f, 1f);
        graphCard.GetComponent<Image>().color = new Color(0.96f, 0.92f, 0.82f, 1f);
        graphContainer = graphCard;

        // Area Kanan: Detail Inspector (330 x 540)
        RectTransform inspCard = ThemeUI.CreateCard("InspectorCard", windowRt, new Vector2(1f, 1f), new Vector2(-30f, -110f),
            new Vector2(330f, 540f), true);
        inspCard.pivot = new Vector2(1f, 1f);
        inspCard.GetComponent<Image>().color = ThemeUI.Colors.CreamPanel;
        inspectorContainer = inspCard;

        // Banner Bawah
        RectTransform feedbackBox = ThemeUI.CreateCard("FeedbackBar", windowRt, new Vector2(0.5f, 0f), new Vector2(0f, 22f),
            new Vector2(1120f, 46f), true);
        feedbackBox.pivot = new Vector2(0.5f, 0f);
        feedbackBox.GetComponent<Image>().color = ThemeUI.Colors.CreamRow;
        feedbackBannerText = ThemeUI.CreateLabel("FeedbackText", feedbackBox, "", 14f, FontStyles.Normal,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 34f));
    }

    static void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    static void EnsureEventSystemExists()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }
}
