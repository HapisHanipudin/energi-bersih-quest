using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pak Kades di plaza desa. Lima misi berurutan menuju SDG 7, dengan dialog kaca gelap-teal.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(180)]
public class PakKadesNPC : MonoBehaviour
{
    public const float InteractRange = 4.5f;
    public const float PlazaX = 6f;
    public const float PlazaZ = -5f;

    public static PakKadesNPC Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    const string ClaimPrefix = "ebq_kades_quest_";
    const string WawasanKey = "ebq_kades_wawasan";

    readonly struct QuestSpec
    {
        public readonly string title;
        public readonly string goal;
        public readonly int coins;
        public readonly int xp;
        public readonly int rp;

        public QuestSpec(string title, string goal, int coins, int xp, int rp)
        {
            this.title = title;
            this.goal = goal;
            this.coins = coins;
            this.xp = xp;
            this.rp = rp;
        }
    }

    static readonly QuestSpec[] Quests =
    {
        new QuestSpec("Langkah Awal Bersih", "Bangun minimal 1 pembangkit.", 60, 50, 5),
        new QuestSpec("Energi Untuk Warga", "Capai 35% energi bersih desa.", 90, 80, 8),
        new QuestSpec("Wawasan Transisi", "Buka Codex Energi [Tab] atau Kuis Energi [K].", 70, 60, 10),
        new QuestSpec("Desa Tangguh", "Capai 75% energi bersih desa.", 140, 120, 12),
        new QuestSpec("Desa Mandiri SDG 7", "Capai 100% energi bersih desa.", 200, 200, 20)
    };

    sealed class QuestRow
    {
        public TMP_Text title;
        public TMP_Text body;
        public TMP_Text status;
        public Button claim;
        public Image claimImage;
        public TMP_Text claimLabel;
    }

    readonly bool[] claimed = new bool[Quests.Length];
    readonly QuestRow[] rows = new QuestRow[Quests.Length];
    readonly System.Collections.Generic.List<Material> ownedMaterials = new System.Collections.Generic.List<Material>();

    Transform visualRoot;
    TMP_Text nameLabel;
    TMP_Text headerStats;
    TMP_Text feedbackText;
    GameObject panelRoot;
    TMP_FontAsset uiFont;
    PlayerController cachedPlayer;
    bool wasCursorLocked;
    bool wawasanSeen;
    bool visualsBuilt;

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

    public static PakKadesNPC EnsureExists()
    {
        if (Instance != null) return Instance;

        PakKadesNPC existing = FindObjectOfType<PakKadesNPC>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        if (!Application.isPlaying) return null;

        GameObject go = new GameObject("PakKades");
        go.transform.position = PlazaWorldPosition();
        return go.AddComponent<PakKadesNPC>();
    }

    public static Vector3 PlazaWorldPosition()
    {
        return SnapToTerrain(new Vector3(PlazaX, 0f, PlazaZ));
    }

    public static Vector3 SnapToTerrain(Vector3 position)
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        return position;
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
        transform.position = SnapToTerrain(transform.position.sqrMagnitude < 0.01f
            ? new Vector3(PlazaX, 0f, PlazaZ)
            : transform.position);

        LoadQuestState();
        EnsureBodyCollider();
        BuildVillager();
        BuildUi();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        for (int i = 0; i < ownedMaterials.Count; i++)
        {
            if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
        }
        ownedMaterials.Clear();
        IsOpen = false;
        Instance = null;
    }

    void Update()
    {
        WatchLearning();
        AnimateVillager();

        if (IsOpen)
        {
            if (HomeScreenManager.IsAtHome || ExclusiveOverlayOpen())
            {
                SetOpen(false, false);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetCancelDown())
            {
                SetOpen(false, true);
                UndoAccidentalPause();
                return;
            }

            if (PauseMenu.IsPaused)
            {
                SetOpen(false, false);
                return;
            }

            RefreshQuests();
            return;
        }

        if (!Input.GetKeyDown(KeyCode.E) && !GamepadInput.GetInteractDown()) return;
        if (!IsPlayerInRange()) return;
        if (!CanOpenDialog()) return;
        SetOpen(true, true);
    }

    void LoadQuestState()
    {
        for (int i = 0; i < claimed.Length; i++)
            claimed[i] = PlayerPrefs.GetInt(ClaimPrefix + i, 0) == 1;
        wawasanSeen = PlayerPrefs.GetInt(WawasanKey, 0) == 1;
    }

    void WatchLearning()
    {
        if (wawasanSeen) return;
        if (!EnergyCodexUI.IsOpen && !EnergyQuizUI.IsOpen) return;
        wawasanSeen = true;
        PlayerPrefs.SetInt(WawasanKey, 1);
        PlayerPrefs.Save();
    }

    void EnsureBodyCollider()
    {
        CapsuleCollider body = GetComponent<CapsuleCollider>();
        if (body == null) body = gameObject.AddComponent<CapsuleCollider>();
        body.height = 1.72f;
        body.radius = 0.28f;
        body.center = new Vector3(0f, 0.86f, 0f);
        body.direction = 1;
    }

    void BuildVillager()
    {
        if (visualsBuilt) return;
        Transform existing = transform.Find("PakKadesVisual");
        if (existing != null)
        {
            visualRoot = existing;
            Transform label = existing.Find("PakKadesLabel");
            if (label != null) nameLabel = label.GetComponent<TMP_Text>();
            visualsBuilt = true;
            return;
        }

        GameObject root = new GameObject("PakKadesVisual");
        root.transform.SetParent(transform, false);
        visualRoot = root.transform;

        Material skin = Lit(new Color(0.92f, 0.74f, 0.58f), 0f, 0.2f);
        Material shirt = Lit(new Color(0.10f, 0.28f, 0.34f), 0.08f, 0.28f);
        Material batik = Lit(new Color(0.86f, 0.62f, 0.18f), 0.15f, 0.42f, new Color(0.35f, 0.22f, 0.04f));
        Material sarong = Lit(new Color(0.36f, 0.16f, 0.14f), 0.05f, 0.18f);
        Material peci = Lit(new Color(0.08f, 0.08f, 0.09f), 0.2f, 0.35f);
        Material sandal = Lit(new Color(0.16f, 0.12f, 0.10f), 0.05f, 0.2f);

        AddPart(PrimitiveType.Cube, "Torso", visualRoot, new Vector3(0f, 1.05f, 0f), new Vector3(0.48f, 0.58f, 0.28f), Vector3.zero, shirt);
        AddPart(PrimitiveType.Cube, "BatikSash", visualRoot, new Vector3(0.02f, 1.08f, 0.08f), new Vector3(0.50f, 0.10f, 0.30f), new Vector3(0f, 0f, -18f), batik);
        AddPart(PrimitiveType.Cube, "BatikHem", visualRoot, new Vector3(0f, 0.80f, 0f), new Vector3(0.50f, 0.08f, 0.30f), Vector3.zero, batik);
        AddPart(PrimitiveType.Sphere, "Head", visualRoot, new Vector3(0f, 1.55f, 0f), new Vector3(0.34f, 0.36f, 0.34f), Vector3.zero, skin);
        AddPart(PrimitiveType.Cylinder, "Peci", visualRoot, new Vector3(0f, 1.74f, 0f), new Vector3(0.30f, 0.045f, 0.30f), Vector3.zero, peci);
        AddPart(PrimitiveType.Cube, "Sarong", visualRoot, new Vector3(0f, 0.58f, 0f), new Vector3(0.42f, 0.42f, 0.26f), Vector3.zero, sarong);
        AddPart(PrimitiveType.Cube, "LegL", visualRoot, new Vector3(-0.12f, 0.28f, 0f), new Vector3(0.14f, 0.36f, 0.16f), Vector3.zero, sarong);
        AddPart(PrimitiveType.Cube, "LegR", visualRoot, new Vector3(0.12f, 0.28f, 0f), new Vector3(0.14f, 0.36f, 0.16f), Vector3.zero, sarong);
        AddPart(PrimitiveType.Cube, "SandalL", visualRoot, new Vector3(-0.12f, 0.06f, 0.04f), new Vector3(0.16f, 0.06f, 0.24f), Vector3.zero, sandal);
        AddPart(PrimitiveType.Cube, "SandalR", visualRoot, new Vector3(0.12f, 0.06f, 0.04f), new Vector3(0.16f, 0.06f, 0.24f), Vector3.zero, sandal);
        AddPart(PrimitiveType.Cube, "ArmL", visualRoot, new Vector3(-0.32f, 1.02f, 0f), new Vector3(0.12f, 0.42f, 0.14f), new Vector3(0f, 0f, 8f), shirt);
        AddPart(PrimitiveType.Cube, "ArmR", visualRoot, new Vector3(0.32f, 1.02f, 0f), new Vector3(0.12f, 0.42f, 0.14f), new Vector3(0f, 0f, -8f), shirt);
        AddPart(PrimitiveType.Sphere, "HandL", visualRoot, new Vector3(-0.36f, 0.78f, 0.02f), Vector3.one * 0.12f, Vector3.zero, skin);
        AddPart(PrimitiveType.Sphere, "HandR", visualRoot, new Vector3(0.36f, 0.78f, 0.02f), Vector3.one * 0.12f, Vector3.zero, skin);

        nameLabel = AssemblyVisualBuilder.CreateFloatingLabel(visualRoot, "PakKadesLabel", new Vector3(0f, 2.18f, 0f), 3.3f);
        nameLabel.text = "Pak Kades | [E] Misi Desa";
        nameLabel.color = new Color(0.93f, 0.98f, 0.94f);
        RectTransform labelRect = nameLabel.GetComponent<RectTransform>();
        if (labelRect != null) labelRect.sizeDelta = new Vector2(8.5f, 1.4f);
        visualsBuilt = true;
    }

    Material Lit(Color albedo, float metallic, float smoothness, Color emission = default)
    {
        Material mat = AssemblyVisualBuilder.CreateLitMaterial(albedo, metallic, smoothness, emission);
        ownedMaterials.Add(mat);
        return mat;
    }

    static void AddPart(
        PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null && mat != null)
        {
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    void AnimateVillager()
    {
        if (visualRoot == null) return;
        bool show = !HomeScreenManager.IsAtHome;
        if (visualRoot.gameObject.activeSelf != show)
            visualRoot.gameObject.SetActive(show);
        if (!show) return;

        float bob = Mathf.Sin(Time.time * 1.7f) * 0.03f;
        visualRoot.localPosition = new Vector3(0f, bob, 0f);

        PlayerController player = ResolvePlayer();
        bool near = false;
        if (player != null)
        {
            Vector3 flat = player.transform.position - transform.position;
            flat.y = 0f;
            near = flat.sqrMagnitude <= InteractRange * InteractRange;
            if (flat.sqrMagnitude > 0.04f && flat.sqrMagnitude < 64f)
            {
                Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 4.5f);
            }
        }

        if (nameLabel != null)
            nameLabel.color = near ? new Color(0.62f, 1f, 0.78f) : new Color(0.93f, 0.98f, 0.94f);
    }

    bool IsPlayerInRange()
    {
        PlayerController player = ResolvePlayer();
        if (player == null) return false;
        Vector3 flat = player.transform.position - transform.position;
        flat.y = 0f;
        return flat.sqrMagnitude <= InteractRange * InteractRange;
    }

    bool CanOpenDialog()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return false;
        if (ExclusiveOverlayOpen() || ExtendedDisasterManager.IsMitigationOpen) return false;
        PlayerController player = ResolvePlayer();
        if (player == null) return false;
        if (PowerPlantController.FindNearestBroken(player.transform.position, player.repairRange) != null)
            return false;
        return true;
    }

    static bool ExclusiveOverlayOpen()
    {
        return FeatureUIManager.IsBlockingGameplay
            || EnergyCodexUI.IsOpen
            || TechTreeUI.IsOpen
            || PrestigeUI.IsOpen
            || EnergyQuizUI.IsOpen
            || AssemblyMiniPuzzleUI.IsOpen;
    }

    PlayerController ResolvePlayer()
    {
        if (TycoonManager.Instance != null && TycoonManager.Instance.playerController != null)
            return TycoonManager.Instance.playerController;
        return FindObjectOfType<PlayerController>();
    }

    void SetOpen(bool open, bool restoreControl)
    {
        if (IsOpen == open) return;
        if (panelRoot == null) BuildUi();
        if (panelRoot == null) return;

        if (open)
        {
            cachedPlayer = ResolvePlayer();
            wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            if (cachedPlayer != null) cachedPlayer.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsOpen = true;
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
            if (feedbackText != null) feedbackText.text = "Selesaikan misi berurutan, lalu klaim hadiah Pak Kades.";
            RefreshQuests();
            return;
        }

        IsOpen = false;
        panelRoot.SetActive(false);
        if (!restoreControl || HomeScreenManager.IsAtHome) return;
        if (ExclusiveOverlayOpen() || ExtendedDisasterManager.IsMitigationOpen) return;

        if (cachedPlayer != null)
        {
            cachedPlayer.SetInputEnabled(true);
            cachedPlayer.SetCursorLocked(wasCursorLocked);
        }
        else
        {
            Cursor.lockState = wasCursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !wasCursorLocked;
        }
    }

    static void UndoAccidentalPause()
    {
        if (!PauseMenu.IsPaused) return;
        PauseMenu menu = FindObjectOfType<PauseMenu>();
        if (menu != null) menu.Resume();
    }

    bool GoalMet(int index)
    {
        TycoonManager tycoon = TycoonManager.Instance;
        float clean = tycoon != null ? tycoon.cleanEnergyPercent : 0f;
        int builds = tycoon != null ? tycoon.completedBuilds : 0;
        switch (index)
        {
            case 0: return builds >= 1;
            case 1: return clean >= 35f;
            case 2: return wawasanSeen;
            case 3: return clean >= 75f;
            default:
                return clean >= 100f || (tycoon != null && tycoon.IsCompleted);
        }
    }

    string ProgressLine(int index)
    {
        TycoonManager tycoon = TycoonManager.Instance;
        float clean = tycoon != null ? tycoon.cleanEnergyPercent : 0f;
        int builds = tycoon != null ? tycoon.completedBuilds : 0;
        switch (index)
        {
            case 0: return "Progres: " + builds + "/1 pembangkit";
            case 1: return "Progres: " + clean.ToString("0") + "% / 35%";
            case 2: return wawasanSeen ? "Progres: Codex atau Kuis sudah dibuka" : "Progres: belum membuka Codex atau Kuis";
            case 3: return "Progres: " + clean.ToString("0") + "% / 75%";
            default: return "Progres: " + clean.ToString("0") + "% / 100%";
        }
    }

    void Claim(int index)
    {
        if (index < 0 || index >= Quests.Length) return;
        if (claimed[index]) return;
        if (index > 0 && !claimed[index - 1]) return;
        if (!GoalMet(index)) return;

        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null)
        {
            if (feedbackText != null) feedbackText.text = "Desa belum siap. Coba lagi saat permainan berjalan.";
            return;
        }

        claimed[index] = true;
        PlayerPrefs.SetInt(ClaimPrefix + index, 1);
        PlayerPrefs.Save();

        QuestSpec quest = Quests[index];
        tycoon.AddCoins(quest.coins);
        PlayerProgressionManager.Instance?.AddXP(quest.xp, "Misi Pak Kades");
        TechTreeManager tech = TechTreeManager.Instance != null ? TechTreeManager.Instance : TechTreeManager.EnsureExists();
        if (tech != null) tech.AddResearchPoints(quest.rp);

        TycoonBuyPad pad = FindObjectOfType<TycoonBuyPad>();
        AudioClip clip = pad != null ? pad.purchaseClip : tycoon.victoryClip;
        tycoon.PlaySfx(clip, 0.9f);
        if (tycoon.hudManager != null)
            tycoon.hudManager.ShowEducationToast("[MISI] Hadiah Pak Kades diterima!");
        if (feedbackText != null)
            feedbackText.text = "Hadiah masuk: +" + quest.coins + " EcoCoin, +" + quest.xp + " XP, +" + quest.rp + " RP.";
        RefreshQuests();
    }

    void RefreshQuests()
    {
        if (headerStats != null)
        {
            int level = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
            int xp = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.CurrentXP : 0;
            int coins = TycoonManager.Instance != null ? TycoonManager.Instance.ecoCoins : 0;
            float clean = TycoonManager.Instance != null ? TycoonManager.Instance.cleanEnergyPercent : 0f;
            float co2 = ImpactAndAchievementsManager.Instance != null ? ImpactAndAchievementsManager.Instance.CO2AvoidedKg : 0f;
            int homes = ImpactAndAchievementsManager.Instance != null ? ImpactAndAchievementsManager.Instance.PoweredHomesCount : 0;
            int badges = ImpactAndAchievementsManager.Instance != null ? ImpactAndAchievementsManager.Instance.UnlockedCount : 0;
            headerStats.text =
                "Level " + level + " (" + xp + " XP) | EcoCoin " + coins +
                " | Energi bersih " + clean.ToString("0") + "% | CO2 " + co2.ToString("0") +
                " kg | Rumah " + homes + " | Lencana " + badges;
        }

        for (int i = 0; i < rows.Length; i++)
        {
            QuestRow row = rows[i];
            if (row == null || row.status == null) continue;
            bool previous = i == 0 || claimed[i - 1];
            bool done = claimed[i];
            bool ready = previous && !done && GoalMet(i);
            row.status.text = ProgressLine(i);
            if (row.claim == null || row.claimLabel == null || row.claimImage == null) continue;

            row.claim.interactable = ready;
            if (done)
            {
                row.claimLabel.text = "Selesai";
                row.claimImage.color = new Color(0.12f, 0.32f, 0.24f, 0.9f);
            }
            else if (!previous)
            {
                row.claimLabel.text = "Terkunci";
                row.claimImage.color = new Color(1f, 1f, 1f, 0.08f);
            }
            else if (ready)
            {
                row.claimLabel.text = "Klaim";
                row.claimImage.color = new Color(0.24f, 0.86f, 0.52f, 0.95f);
                row.claimLabel.color = new Color(0.04f, 0.16f, 0.10f);
            }
            else
            {
                row.claimLabel.text = "Berjalan";
                row.claimImage.color = new Color(1f, 1f, 1f, 0.12f);
                row.claimLabel.color = Color.white;
            }

            if (done || !ready)
                row.claimLabel.color = new Color(0.82f, 0.90f, 0.88f);
        }
    }

    void BuildUi()
    {
        if (panelRoot != null) return;
        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        uiFont = AssemblyVisualBuilder.ResolveProjectFont();

        GameObject canvasGo = new GameObject("PakKadesQuestCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 62;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        panelRoot = new GameObject("QuestOverlay", typeof(RectTransform), typeof(Image));
        RectTransform overlay = panelRoot.GetComponent<RectTransform>();
        overlay.SetParent(canvasGo.transform, false);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = Vector2.zero;
        overlay.offsetMax = Vector2.zero;
        panelRoot.GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.07f, 0.78f);

        GameObject window = new GameObject("QuestWindow", typeof(RectTransform), typeof(Image));
        RectTransform windowRt = window.GetComponent<RectTransform>();
        windowRt.SetParent(overlay, false);
        windowRt.anchorMin = windowRt.anchorMax = windowRt.pivot = new Vector2(0.5f, 0.5f);
        windowRt.sizeDelta = new Vector2(980f, 760f);
        window.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.14f, 0.97f);

        CreateText("Title", windowRt, "MISI DESA", 30f, FontStyles.Bold, Color.white,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(32f, -22f), new Vector2(640f, 40f));
        CreateText("Subtitle", windowRt, "Pak Kades mencatat langkah desa menuju SDG 7.", 16f, FontStyles.Normal,
            new Color(0.74f, 0.86f, 0.88f), TextAlignmentOptions.TopLeft, new Vector2(0f, 1f),
            new Vector2(32f, -60f), new Vector2(700f, 28f));
        headerStats = CreateText("Stats", windowRt, "", 15f, FontStyles.Normal, new Color(0.84f, 0.93f, 0.90f),
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(32f, -92f), new Vector2(760f, 28f));

        Button closeBtn = CreateButton("CloseBtn", windowRt, "Tutup [Esc]",
            new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(168f, 44f),
            new Color(1f, 1f, 1f, 0.14f), Color.white);
        closeBtn.onClick.AddListener(() =>
        {
            SetOpen(false, true);
            UndoAccidentalPause();
        });

        GameObject list = new GameObject("QuestList", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        RectTransform listRt = list.GetComponent<RectTransform>();
        listRt.SetParent(windowRt, false);
        listRt.anchorMin = new Vector2(0f, 1f);
        listRt.anchorMax = new Vector2(1f, 1f);
        listRt.pivot = new Vector2(0.5f, 1f);
        listRt.anchoredPosition = new Vector2(0f, -132f);
        listRt.sizeDelta = new Vector2(-48f, 0f);
        VerticalLayoutGroup layout = list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = list.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        for (int i = 0; i < Quests.Length; i++)
            rows[i] = CreateQuestRow(listRt, i);

        feedbackText = CreateText("Feedback", windowRt, "", 15f, FontStyles.Italic, new Color(0.70f, 0.86f, 0.78f),
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(32f, 18f), new Vector2(900f, 32f));
    }

    QuestRow CreateQuestRow(RectTransform parent, int index)
    {
        QuestSpec spec = Quests[index];
        QuestRow row = new QuestRow();
        GameObject go = new GameObject("Quest_" + index, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0.04f, 0.09f, 0.11f, 0.94f);
        LayoutElement rowLayout = go.GetComponent<LayoutElement>();
        rowLayout.minHeight = 104f;
        rowLayout.preferredHeight = 104f;
        HorizontalLayoutGroup h = go.GetComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(16, 16, 10, 10);
        h.spacing = 12f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        GameObject textCol = new GameObject("Text", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        textCol.transform.SetParent(rt, false);
        LayoutElement textLayout = textCol.GetComponent<LayoutElement>();
        textLayout.flexibleWidth = 1f;
        textLayout.minWidth = 520f;
        VerticalLayoutGroup v = textCol.GetComponent<VerticalLayoutGroup>();
        v.spacing = 2f;
        v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        row.title = CreateLayoutText(textCol.GetComponent<RectTransform>(), "Title", (index + 1) + ". " + spec.title, 18f, FontStyles.Bold, Color.white, 24f);
        row.body = CreateLayoutText(textCol.GetComponent<RectTransform>(), "Goal", spec.goal + " Hadiah: +" + spec.coins + " EcoCoin, +" + spec.xp + " XP, +" + spec.rp + " RP.", 14f, FontStyles.Normal, new Color(0.78f, 0.88f, 0.86f), 36f);
        row.status = CreateLayoutText(textCol.GetComponent<RectTransform>(), "Status", "", 14f, FontStyles.Normal, new Color(0.55f, 0.86f, 0.74f), 22f);

        GameObject buttonGo = new GameObject("Claim", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonGo.transform.SetParent(rt, false);
        row.claimImage = buttonGo.GetComponent<Image>();
        row.claimImage.color = new Color(1f, 1f, 1f, 0.12f);
        LayoutElement buttonLayout = buttonGo.GetComponent<LayoutElement>();
        buttonLayout.minWidth = 150f;
        buttonLayout.preferredWidth = 150f;
        buttonLayout.minHeight = 42f;
        buttonLayout.preferredHeight = 42f;
        row.claim = buttonGo.GetComponent<Button>();
        row.claim.targetGraphic = row.claimImage;
        Navigation nav = row.claim.navigation;
        nav.mode = Navigation.Mode.None;
        row.claim.navigation = nav;
        int captured = index;
        row.claim.onClick.AddListener(() => Claim(captured));
        row.claimLabel = CreateText("Label", buttonGo.GetComponent<RectTransform>(), "Berjalan", 16f, FontStyles.Bold, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 36f));
        return row;
    }

    TMP_Text CreateLayoutText(RectTransform parent, string name, string text, float size, FontStyles style, Color color, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.enableWordWrapping = true;
        tmp.raycastTarget = false;
        return tmp;
    }

    TMP_Text CreateText(
        string name, RectTransform parent, string text, float size, FontStyles style, Color color,
        TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = true;
        tmp.raycastTarget = false;
        return tmp;
    }

    Button CreateButton(
        string name, RectTransform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color textColor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = bg;
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
        CreateText("Label", rt, label, 16f, FontStyles.Bold, textColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return button;
    }
}
