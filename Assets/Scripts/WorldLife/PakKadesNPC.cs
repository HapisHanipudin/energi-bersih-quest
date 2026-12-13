using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pak Kades di plaza desa. Lima misi berurutan menuju SDG 7,
/// lengkap dengan papan nama kartun World-Space dan dialog bertema ThemeUI.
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
        public Image cardBg;
        public Image badgeCircle;
        public TMP_Text badgeNum;
        public TMP_Text title;
        public TMP_Text body;
        public TMP_Text status;
        public Button claim;
        public TMP_Text claimLabel;
    }

    readonly bool[] claimed = new bool[Quests.Length];
    readonly QuestRow[] rows = new QuestRow[Quests.Length];
    readonly System.Collections.Generic.List<Material> ownedMaterials = new System.Collections.Generic.List<Material>();

    Transform visualRoot;
    RectTransform signboardRoot;
    Image signPromptBg;
    TMP_Text signPromptText;
    Image signMarkerBadge;
    TMP_Text signMarkerGlyph;

    TMP_Text headerStats;
    TMP_Text feedbackText;
    GameObject panelRoot;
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
        position.y = StageZoneSpawnController.SampleTerrainHeight(position, position.y);
        return position;
    }

    public bool HasClaimableQuest()
    {
        for (int i = 0; i < Quests.Length; i++)
        {
            bool previous = i == 0 || claimed[i - 1];
            if (previous && !claimed[i] && GoalMet(i))
                return true;
        }
        return false;
    }

    public bool AllQuestsClaimed()
    {
        for (int i = 0; i < claimed.Length; i++)
            if (!claimed[i]) return false;
        return true;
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

    public static void ResetAllPrefs()
    {
        for (int i = 0; i < 10; i++)
            PlayerPrefs.DeleteKey(ClaimPrefix + i);
        PlayerPrefs.DeleteKey(WawasanKey);
        PlayerPrefs.Save();

        var npc = FindObjectOfType<PakKadesNPC>();
        if (npc != null) npc.LoadQuestState();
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
            Transform oldLabel = existing.Find("PakKadesLabel");
            if (oldLabel != null) Destroy(oldLabel.gameObject);
            BuildWorldSignboard(visualRoot);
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

        BuildWorldSignboard(visualRoot);
        visualsBuilt = true;
    }

    void BuildWorldSignboard(Transform parent)
    {
        Transform existingSign = parent.Find("PakKadesSignCanvas");
        if (existingSign != null) Destroy(existingSign.gameObject);

        ThemeUI.EnsureAssets();

        GameObject canvasGo = new GameObject("PakKadesSignCanvas", typeof(RectTransform), typeof(Canvas));
        canvasGo.transform.SetParent(parent, false);
        canvasGo.transform.localPosition = new Vector3(0f, 2.38f, 0f);
        canvasGo.transform.localScale = Vector3.one * 0.0046f;
        canvasGo.AddComponent<BillboardText>();

        Canvas worldCanvas = canvasGo.GetComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 10;

        RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
        canvasRt.sizeDelta = new Vector2(390f, 198f);
        signboardRoot = canvasRt;

        // Lencana status melayang di atas papan nama (! untuk klaim, ? untuk misi aktif, OK jika semua tuntas)
        signMarkerBadge = ThemeUI.CreateCircleBadge("QuestMarker", canvasRt, ThemeUI.Colors.GoldBanner,
            new Vector2(0.5f, 1f), new Vector2(0f, -6f), 46f);
        signMarkerBadge.rectTransform.pivot = new Vector2(0.5f, 1f);
        signMarkerGlyph = ThemeUI.CreateLabel("MarkerGlyph", signMarkerBadge.transform, "!", 24f, FontStyles.Bold,
            ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(40f, 40f));
        ThemeUI.AddTextShadow(signMarkerGlyph);

        // Kartu papan nama kartun krem dengan border putih/emas
        RectTransform card = ThemeUI.CreateCard("SignCard", canvasRt, new Vector2(0.5f, 0f), new Vector2(0f, 4f),
            new Vector2(368f, 118f), false);
        card.pivot = new Vector2(0.5f, 0f);

        // Pita hijau lime di sisi atas kartu
        RectTransform roleRibbon = ThemeUI.CreateSlicedBox("RoleRibbon", card, ThemeUI.RibbonSprite,
            ThemeUI.Colors.GreenRibbon, new Vector2(0.5f, 1f), new Vector2(0f, 12f), new Vector2(182f, 32f));
        roleRibbon.pivot = new Vector2(0.5f, 1f);
        var roleLbl = ThemeUI.CreateLabel("RoleText", roleRibbon, "KEPALA DESA", 14.5f, FontStyles.Bold,
            ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(170f, 28f));
        ThemeUI.AddTextShadow(roleLbl);

        // Nama tegas Pak Kades
        var nameLbl = ThemeUI.CreateLabel("NameText", card, "Pak Kades", 30f, FontStyles.Bold,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(336f, 40f));
        nameLbl.rectTransform.pivot = new Vector2(0.5f, 1f);

        // Pil interaksi [E] dinamis di bawah nama
        RectTransform promptPill = ThemeUI.CreateSlicedBox("PromptPill", card, ThemeUI.ButtonSprite,
            ThemeUI.Colors.CreamInset, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(320f, 36f));
        promptPill.pivot = new Vector2(0.5f, 0f);
        signPromptBg = promptPill.GetComponent<Image>();

        signPromptText = ThemeUI.CreateLabel("PromptText", promptPill, "[E] Misi Desa", 17f, FontStyles.Bold,
            ThemeUI.Colors.TextDark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(304f, 32f));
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

        UpdateSignboardState(near);
    }

    void UpdateSignboardState(bool near)
    {
        if (signPromptBg == null || signPromptText == null) return;

        bool claimable = HasClaimableQuest();
        bool allDone = AllQuestsClaimed();

        if (claimable)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f);
            signPromptBg.color = Color.Lerp(ThemeUI.Colors.GoldBanner, ThemeUI.Colors.BtnNormal, pulse * 0.45f);
            signPromptText.color = ThemeUI.Colors.TextDark;
            string actKey = GamepadInput.KeyInteract;
            signPromptText.text = near ? $"{actKey} KLAIM HADIAH" : $"MISI SIAP · {actKey}";
            if (signMarkerBadge != null)
            {
                signMarkerBadge.color = ThemeUI.Colors.GoldBanner;
                signMarkerBadge.rectTransform.anchoredPosition = new Vector2(0f, -4f + Mathf.Sin(Time.time * 5f) * 5f);
            }
            if (signMarkerGlyph != null) signMarkerGlyph.text = "!";
        }
        else if (allDone)
        {
            signPromptBg.color = near ? ThemeUI.Colors.BtnNormal : ThemeUI.Colors.CreamInset;
            signPromptText.color = near ? ThemeUI.Colors.TextWhite : ThemeUI.Colors.GreenDark;
            string actKey = GamepadInput.KeyInteract;
            signPromptText.text = near ? $"{actKey} Riwayat Misi" : "Semua Misi Tuntas";
            if (signMarkerBadge != null)
            {
                signMarkerBadge.color = ThemeUI.Colors.GreenRibbon;
                signMarkerBadge.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            }
            if (signMarkerGlyph != null) signMarkerGlyph.text = "OK";
        }
        else
        {
            signPromptBg.color = near ? ThemeUI.Colors.BtnNormal : ThemeUI.Colors.CreamInset;
            signPromptText.color = near ? ThemeUI.Colors.TextWhite : ThemeUI.Colors.TextDark;
            string actKey = GamepadInput.KeyInteract;
            signPromptText.text = near ? $"{actKey} Misi Desa" : $"Tekan {actKey} · Misi";
            if (signMarkerBadge != null)
            {
                signMarkerBadge.color = ThemeUI.Colors.BtnInfoNormal;
                signMarkerBadge.rectTransform.anchoredPosition = new Vector2(0f, -6f + Mathf.Sin(Time.time * 3f) * 3f);
            }
            if (signMarkerGlyph != null) signMarkerGlyph.text = "?";
        }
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
            if (feedbackText != null) feedbackText.text = "Selesaikan misi berurutan, lalu klik Klaim untuk menerima hadiah Pak Kades.";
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
            case 0: return "Progres: " + builds + "/1 pembangkit dibangun";
            case 1: return "Progres: " + clean.ToString("0") + "% / 35% energi bersih";
            case 2: return wawasanSeen ? "Progres: Codex atau Kuis sudah dibuka" : "Progres: buka Codex [Tab] atau Kuis [K]";
            case 3: return "Progres: " + clean.ToString("0") + "% / 75% energi bersih";
            default: return "Progres: " + clean.ToString("0") + "% / 100% energi bersih";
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
            feedbackText.text = "Hadiah masuk: +" + quest.coins + " EcoCoin, +" + quest.xp + " XP, +" + quest.rp + " RP!";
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
                $"<b>Level {level}</b> ({xp} XP)  •  <b>EcoCoin {coins}</b>  •  Energi Bersih <color=#1C4F12><b>{clean:0}%</b></color>  •  CO2 {co2:0} kg  •  Rumah {homes}  •  Lencana {badges}";
        }

        for (int i = 0; i < rows.Length; i++)
        {
            QuestRow row = rows[i];
            if (row == null || row.status == null) continue;
            bool previous = i == 0 || claimed[i - 1];
            bool done = claimed[i];
            bool ready = previous && !done && GoalMet(i);
            row.status.text = ProgressLine(i);
            row.status.color = done || ready ? ThemeUI.Colors.GreenDark : ThemeUI.Colors.TextMuted;

            if (row.cardBg != null)
            {
                row.cardBg.color = ready
                    ? new Color(0.86f, 0.94f, 0.76f, 1f)
                    : done
                        ? new Color(0.91f, 0.92f, 0.80f, 1f)
                        : ThemeUI.Colors.CreamRow;
            }
            if (row.badgeCircle != null)
            {
                row.badgeCircle.color = done
                    ? ThemeUI.Colors.GreenRibbon
                    : ready
                        ? ThemeUI.Colors.GoldBanner
                        : previous
                            ? ThemeUI.Colors.BtnInfoNormal
                            : ThemeUI.Colors.CreamDeep;
            }
            if (row.badgeNum != null)
                row.badgeNum.text = done ? "OK" : (i + 1).ToString();

            if (row.claim == null || row.claimLabel == null) continue;

            row.claim.interactable = ready;
            if (done)
            {
                row.claimLabel.text = "SELESAI";
                ThemeUI.ApplyGlossyButtonRole(row.claim, ThemeUI.ButtonRole.Secondary, false);
            }
            else if (!previous)
            {
                row.claimLabel.text = "TERKUNCI";
                ThemeUI.ApplyGlossyButtonRole(row.claim, ThemeUI.ButtonRole.Secondary, false);
            }
            else if (ready)
            {
                row.claimLabel.text = "KLAIM!";
                ThemeUI.ApplyGlossyButtonRole(row.claim, ThemeUI.ButtonRole.Primary, true);
            }
            else
            {
                row.claimLabel.text = "BERJALAN";
                ThemeUI.ApplyGlossyButtonRole(row.claim, ThemeUI.ButtonRole.Secondary, false);
            }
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

        ThemeUI.EnsureAssets();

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

        RectTransform overlay = ThemeUI.CreateOverlay("QuestOverlay", canvasGo.transform, ThemeUI.Colors.OverlayDim, true);
        panelRoot = overlay.gameObject;

        RectTransform card = ThemeUI.CreateRibbonCard("QuestWindow", overlay, "MISI PAK KADES",
            new Vector2(1040f, 796f), 360f, () =>
            {
                SetOpen(false, true);
                UndoAccidentalPause();
            });

        var sub = ThemeUI.CreateLabel("Subtitle", card, "Pak Kades mencatat langkah desa menuju kemandirian energi bersih (SDG 7).",
            15.5f, FontStyles.Normal, ThemeUI.Colors.TextMuted, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(960f, 26f));
        sub.rectTransform.pivot = new Vector2(0.5f, 1f);

        // Bar statistik inset krem
        RectTransform statsBox = ThemeUI.CreateCard("StatsBar", card, new Vector2(0.5f, 1f), new Vector2(0f, -86f),
            new Vector2(976f, 44f), true);
        statsBox.pivot = new Vector2(0.5f, 1f);
        headerStats = ThemeUI.CreateLabel("Stats", statsBox, "", 14.5f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(944f, 34f));

        // Container daftar 5 misi
        RectTransform listBox = ThemeUI.CreateCard("QuestListBox", card, new Vector2(0.5f, 1f), new Vector2(0f, -142f),
            new Vector2(976f, 588f), true);
        listBox.pivot = new Vector2(0.5f, 1f);

        GameObject list = new GameObject("QuestList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        RectTransform listRt = list.GetComponent<RectTransform>();
        listRt.SetParent(listBox, false);
        listRt.anchorMin = Vector2.zero;
        listRt.anchorMax = Vector2.one;
        listRt.offsetMin = new Vector2(12f, 12f);
        listRt.offsetMax = new Vector2(-12f, -12f);

        VerticalLayoutGroup layout = list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        for (int i = 0; i < Quests.Length; i++)
            rows[i] = CreateQuestRow(listRt, i);

        feedbackText = ThemeUI.CreateLabel("Feedback", card, "", 14.5f, FontStyles.Italic, ThemeUI.Colors.GreenDark,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(34f, 18f), new Vector2(960f, 30f));
        feedbackText.rectTransform.pivot = new Vector2(0f, 0f);
    }

    QuestRow CreateQuestRow(RectTransform parent, int index)
    {
        QuestSpec spec = Quests[index];
        QuestRow row = new QuestRow();

        GameObject go = new GameObject("Quest_" + index, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);

        Image bg = go.GetComponent<Image>();
        bg.sprite = ThemeUI.CardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = ThemeUI.Colors.CreamRow;
        row.cardBg = bg;

        LayoutElement rowLayout = go.GetComponent<LayoutElement>();
        rowLayout.minHeight = 102f;
        rowLayout.preferredHeight = 104f;

        HorizontalLayoutGroup h = go.GetComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(16, 16, 10, 10);
        h.spacing = 14f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        // Lencana nomor melingkar
        GameObject badgeHolder = new GameObject("BadgeHolder", typeof(RectTransform), typeof(LayoutElement));
        badgeHolder.transform.SetParent(rt, false);
        LayoutElement bhLe = badgeHolder.GetComponent<LayoutElement>();
        bhLe.minWidth = 46f;
        bhLe.preferredWidth = 46f;
        bhLe.minHeight = 46f;
        bhLe.preferredHeight = 46f;

        row.badgeCircle = ThemeUI.CreateCircleBadge("Badge", badgeHolder.transform, ThemeUI.Colors.BtnInfoNormal,
            new Vector2(0.5f, 0.5f), Vector2.zero, 44f);
        row.badgeNum = ThemeUI.CreateLabel("Num", row.badgeCircle.transform, (index + 1).ToString(), 17f, FontStyles.Bold,
            ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 36f));
        ThemeUI.AddTextShadow(row.badgeNum);

        // Kolom teks misi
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

        row.title = CreateLayoutText(textCol.GetComponent<RectTransform>(), "Title", (index + 1) + ". " + spec.title, 18f, FontStyles.Bold, ThemeUI.ActiveTextColor, 24f);
        row.body = CreateLayoutText(textCol.GetComponent<RectTransform>(), "Goal",
            $"{spec.goal}  <color=#945905><b>Hadiah: +{spec.coins} Coin, +{spec.xp} XP, +{spec.rp} RP</b></color>",
            14f, FontStyles.Normal, ThemeUI.ActiveTextColor, 34f);
        row.status = CreateLayoutText(textCol.GetComponent<RectTransform>(), "Status", "", 13.5f, FontStyles.Bold, ThemeUI.Colors.GreenDark, 22f);

        // Tombol klaim glossy bertema ThemeUI
        int captured = index;
        Button claimBtn = ThemeUI.CreateGlossyButton("Claim", rt, "BERJALAN", new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(154f, 44f), ThemeUI.ButtonRole.Secondary, () => Claim(captured), 15f);
        LayoutElement btnLe = claimBtn.gameObject.AddComponent<LayoutElement>();
        btnLe.minWidth = 154f;
        btnLe.preferredWidth = 154f;
        btnLe.minHeight = 44f;
        btnLe.preferredHeight = 44f;
        row.claim = claimBtn;
        row.claimLabel = claimBtn.GetComponentInChildren<TMP_Text>();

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
        bool bold = (style & FontStyles.Bold) != 0;
        TMP_FontAsset font = bold ? ThemeUI.FontBold : ThemeUI.FontRegular;
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size * ThemeUI.FontScaleMultiplier;
        tmp.fontStyle = bold ? (style & ~FontStyles.Bold) : style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.enableWordWrapping = true;
        tmp.raycastTarget = false;
        return tmp;
    }
}
