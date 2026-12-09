using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengelola upgrade pembangkit Lv 1 -> Lv 2 -> Lv 3, prompt interaksi [U],
/// visual cincin & lencana level pada pembangkit, serta bonus EcoCoin periodik.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(85)]
public class PowerPlantUpgradeManager : MonoBehaviour
{
    public const int MinLevel = 1;
    public const int MaxLevel = 3;
    public const int Lv2Cost = 140;
    public const int Lv3Cost = 260;
    public const int UpgradeXP = 40;
    public const float InteractRange = 6.5f;
    public const float BonusTickInterval = 2f;

    public static PowerPlantUpgradeManager Instance { get; private set; }

    sealed class PlantVisualState
    {
        public Renderer ringRenderer;
        public Material ringMaterial;
        public TMP_Text levelBadge;
    }

    private readonly Dictionary<int, int> plantLevels = new Dictionary<int, int>();
    private readonly Dictionary<int, PlantVisualState> plantVisuals = new Dictionary<int, PlantVisualState>();

    private GameObject promptRoot;
    private TMP_Text promptLabel;
    private Transform cachedPlayer;
    private AudioClip upgradeClip;
    private AudioClip denyClip;
    private float bonusTimer;
    private Mesh cachedRingMesh;
    private string lastPromptText;

    static readonly Color PromptGlass = new Color(0.06f, 0.11f, 0.14f, 0.92f);
    static readonly Color Lv2RingColor = new Color(0.22f, 0.88f, 0.65f, 0.55f);
    static readonly Color Lv3RingColor = new Color(1.00f, 0.80f, 0.24f, 0.65f);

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

    public static PowerPlantUpgradeManager EnsureExists()
    {
        if (Instance != null) return Instance;

        PowerPlantUpgradeManager existing = FindObjectOfType<PowerPlantUpgradeManager>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject host = GameObject.Find("GameManager");
        if (host == null && TycoonManager.Instance != null)
            host = TycoonManager.Instance.gameObject;
        if (host == null)
        {
            TycoonManager tycoon = FindObjectOfType<TycoonManager>(true);
            if (tycoon != null) host = tycoon.gameObject;
        }
        if (host == null) return null;

        return host.AddComponent<PowerPlantUpgradeManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        ResolveAudioClips();
        EnsurePromptUi();
        SetPromptVisible(false);
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        foreach (var kv in plantVisuals)
        {
            if (kv.Value != null && kv.Value.ringMaterial != null)
                Destroy(kv.Value.ringMaterial);
        }
        if (cachedRingMesh != null)
            Destroy(cachedRingMesh);
        Instance = null;
    }

    void Update()
    {
        TickBonusIncome();

        if (IsInteractionBlocked())
        {
            SetPromptVisible(false);
            return;
        }

        PowerPlantController candidate = FindNearestUpgradeablePlant();
        if (candidate == null)
        {
            SetPromptVisible(false);
            return;
        }

        int currentLevel = GetPlantLevel(candidate);
        int nextLevel = currentLevel + 1;
        int cost = GetUpgradeCost(currentLevel);

        ShowUpgradePrompt(candidate, nextLevel, cost);

        if (Input.GetKeyDown(GameSettings.KeyUpgrades))
        {
            TryUpgradePlant(candidate);
        }
    }

    public int GetPlantLevel(PowerPlantController plant)
    {
        if (plant == null) return MinLevel;
        int id = plant.GetInstanceID();
        return plantLevels.TryGetValue(id, out int lvl) ? Mathf.Clamp(lvl, MinLevel, MaxLevel) : MinLevel;
    }

    public float GetOutputMultiplier(PowerPlantController plant)
    {
        int lvl = GetPlantLevel(plant);
        return 1f + 0.25f * (lvl - 1);
    }

    public static int GetUpgradeCost(int currentLevel)
    {
        switch (currentLevel)
        {
            case 1: return Lv2Cost;
            case 2: return Lv3Cost;
            default: return 0;
        }
    }

    bool TryUpgradePlant(PowerPlantController plant)
    {
        if (plant == null || plant.isBroken || plant.isCoalPlant || !plant.gameObject.activeInHierarchy)
            return false;

        int currentLevel = GetPlantLevel(plant);
        if (currentLevel >= MaxLevel)
            return false;

        int cost = GetUpgradeCost(currentLevel);
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null || cost <= 0)
            return false;

        ResolveAudioClips();
        if (!tycoon.TrySpendCoins(cost))
        {
            tycoon.PlaySfx(denyClip, 0.85f);
            int missing = Mathf.Max(0, cost - tycoon.ecoCoins);
            tycoon.hudManager?.ShowEducationToast(
                $"EcoCoin belum cukup! Kurang {missing} EcoCoin untuk upgrade {plant.plantDisplayName} ke Lv {currentLevel + 1}.");
            return false;
        }

        int newLevel = currentLevel + 1;
        plantLevels[plant.GetInstanceID()] = newLevel;

        ApplyUpgradeVisuals(plant, newLevel);
        plant.EmitRepairSparks(18);
        tycoon.PlaySfx(upgradeClip, 1f);

        PlayerProgressionManager.Instance?.AddXP(UpgradeXP, "Upgrade Pembangkit");
        PowerGridManager.Instance?.RecalculateGridNow();

        tycoon.hudManager?.ShowEducationToast(
            $"[UPGRADE] {plant.plantDisplayName} ditingkatkan ke Lv {newLevel}! (+25% Daya Grid & Income)");

        return true;
    }

    void TickBonusIncome()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return;
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null || tycoon.IsCompleted) return;

        bonusTimer += Time.deltaTime;
        if (bonusTimer < BonusTickInterval) return;
        bonusTimer -= BonusTickInterval;

        float totalBonus = 0f;
        List<PowerPlantController> plants = PowerPlantController.AllPlants;
        for (int i = 0; i < plants.Count; i++)
        {
            PowerPlantController plant = plants[i];
            if (plant == null || !plant.gameObject.activeInHierarchy || plant.isBroken || plant.isCoalPlant)
                continue;

            int level = GetPlantLevel(plant);
            if (level <= 1) continue;

            int baseIncome = plant.incomeContribution > 0 ? plant.incomeContribution : 20;
            totalBonus += baseIncome * 0.25f * (level - 1);
        }

        if (PowerGridManager.Instance != null && PowerGridManager.Instance.IsBlackout)
            totalBonus *= 0.5f;

        int coins = Mathf.RoundToInt(totalBonus);
        if (coins > 0)
            tycoon.AddCoins(coins);
    }

    static bool IsInteractionBlocked()
    {
        return HomeScreenManager.IsAtHome
            || PauseMenu.IsPaused
            || FeatureUIManager.IsBlockingGameplay
            || EnergyCodexUI.IsOpen
            || TechTreeUI.IsOpen
            || PrestigeUI.IsOpen
            || EnergyQuizUI.IsOpen
            || AssemblyMiniPuzzleUI.IsOpen
            || PakKadesNPC.IsOpen
            || ExtendedDisasterManager.IsMitigationOpen;
    }

    internal bool HasNearbyUpgradeablePlant() => !IsInteractionBlocked() && FindNearestUpgradeablePlant() != null;

    PowerPlantController FindNearestUpgradeablePlant()
    {
        Transform player = ResolvePlayerTransform();
        if (player == null) return null;

        Vector3 playerPos = player.position;
        Vector3 flatPlayer = new Vector3(playerPos.x, 0f, playerPos.z);

        PowerPlantController best = null;
        float bestDist = InteractRange;

        List<PowerPlantController> plants = PowerPlantController.AllPlants;
        for (int i = 0; i < plants.Count; i++)
        {
            PowerPlantController plant = plants[i];
            if (plant == null || !plant.gameObject.activeInHierarchy || plant.isBroken || plant.isCoalPlant)
                continue;
            if (GetPlantLevel(plant) >= MaxLevel)
                continue;

            Vector3 plantPos = plant.transform.position;
            if (Mathf.Abs(playerPos.y - plantPos.y) > 6.0f)
                continue;

            float dist = Vector3.Distance(flatPlayer, new Vector3(plantPos.x, 0f, plantPos.z));
            if (dist <= bestDist)
            {
                bestDist = dist;
                best = plant;
            }
        }

        return best;
    }

    Transform ResolvePlayerTransform()
    {
        if (cachedPlayer != null && cachedPlayer.gameObject.activeInHierarchy)
            return cachedPlayer;

        if (TycoonManager.Instance != null && TycoonManager.Instance.playerController != null)
        {
            cachedPlayer = TycoonManager.Instance.playerController.transform;
            return cachedPlayer;
        }

        GameObject playerGo = GameObject.FindGameObjectWithTag("Player");
        if (playerGo != null) cachedPlayer = playerGo.transform;
        return cachedPlayer;
    }

    void ApplyUpgradeVisuals(PowerPlantController plant, int level)
    {
        if (plant == null) return;
        int id = plant.GetInstanceID();

        if (!plantVisuals.TryGetValue(id, out PlantVisualState state) || state == null)
        {
            state = CreatePlantVisuals(plant);
            plantVisuals[id] = state;
        }

        Color ringCol = level >= 3 ? Lv3RingColor : Lv2RingColor;
        if (state.ringMaterial != null)
        {
            state.ringMaterial.color = ringCol;
            state.ringMaterial.SetColor("_EmissionColor", new Color(ringCol.r, ringCol.g, ringCol.b, 1f) * (level >= 3 ? 2.1f : 1.5f));
        }

        if (state.levelBadge != null)
        {
            string badgeHex = level >= 3 ? "#FFD24D" : "#7CE8FF";
            state.levelBadge.text = $"<color={badgeHex}><b>[Lv {level}]</b></color>";
        }
    }

    PlantVisualState CreatePlantVisuals(PowerPlantController plant)
    {
        PlantVisualState state = new PlantVisualState();

        // Hitung radius dasar pembangkit dari renderer aktif
        Bounds bounds = new Bounds(plant.transform.position + Vector3.up, new Vector3(3f, 2f, 3f));
        bool hasBounds = false;
        foreach (Renderer r in plant.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r is ParticleSystemRenderer || r.GetComponent<TMP_Text>() != null) continue;
            if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
            else bounds.Encapsulate(r.bounds);
        }
        float outerRadius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z) * 1.15f, 2.2f, 5.2f);

        // Cincin bercahaya di dasar pembangkit
        GameObject ringGo = new GameObject("UpgradeGlowRing");
        ringGo.transform.SetParent(plant.transform, false);
        ringGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        ringGo.transform.localScale = new Vector3(outerRadius, 1f, outerRadius);

        MeshFilter mf = ringGo.AddComponent<MeshFilter>();
        mf.sharedMesh = GetOrCreateAnnulusMesh();
        MeshRenderer mr = ringGo.AddComponent<MeshRenderer>();
        Material ringMat = CreateRingMaterial(Lv2RingColor);
        mr.sharedMaterial = ringMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        state.ringRenderer = mr;
        state.ringMaterial = ringMat;

        // Lencana level mengambang di atas papan nama pembangkit
        float badgeY = plant.nameLabel != null
            ? plant.nameLabel.transform.localPosition.y + 0.95f
            : Mathf.Min(7.4f, Mathf.Max(4.5f, (bounds.max.y - plant.transform.position.y) + 2.4f));

        TMP_Text badge = AssemblyVisualBuilder.CreateFloatingLabel(
            plant.transform,
            "UpgradeLevelBadge",
            new Vector3(0f, badgeY, 0f),
            3.6f);
        state.levelBadge = badge;

        return state;
    }

    Mesh GetOrCreateAnnulusMesh()
    {
        if (cachedRingMesh != null) return cachedRingMesh;

        const int segments = 40;
        const float innerR = 0.86f;
        const float outerR = 1.0f;

        Vector3[] verts = new Vector3[(segments + 1) * 2];
        int[] tris = new int[segments * 6];

        for (int i = 0; i <= segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            verts[i * 2] = new Vector3(cos * innerR, 0f, sin * innerR);
            verts[i * 2 + 1] = new Vector3(cos * outerR, 0f, sin * outerR);
        }

        for (int i = 0; i < segments; i++)
        {
            int idx = i * 6;
            int v = i * 2;
            tris[idx] = v;
            tris[idx + 1] = v + 1;
            tris[idx + 2] = v + 2;
            tris[idx + 3] = v + 1;
            tris[idx + 4] = v + 3;
            tris[idx + 5] = v + 2;
        }

        cachedRingMesh = new Mesh { name = "UpgradeAnnulusMesh" };
        cachedRingMesh.vertices = verts;
        cachedRingMesh.triangles = tris;
        cachedRingMesh.RecalculateNormals();
        return cachedRingMesh;
    }

    static Material CreateRingMaterial(Color color)
    {
        Shader sh = Shader.Find("Standard");
        Material m = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        if (m.HasProperty("_Mode"))
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
        }
        m.color = color;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(color.r, color.g, color.b, 1f) * 1.5f);
        return m;
    }

    void ResolveAudioClips()
    {
        if (upgradeClip != null && denyClip != null) return;

        TycoonBuyPad anyPad = FindObjectOfType<TycoonBuyPad>(true);
        if (anyPad != null)
        {
            if (upgradeClip == null) upgradeClip = anyPad.purchaseClip;
            if (denyClip == null) denyClip = anyPad.denyClip;
        }
        if (upgradeClip == null && TycoonManager.Instance != null)
            upgradeClip = TycoonManager.Instance.victoryClip;
    }

    void EnsurePromptUi()
    {
        if (promptRoot != null) return;

        HUDManager hud = TycoonManager.Instance != null ? TycoonManager.Instance.hudManager : null;
        if (hud == null) hud = FindObjectOfType<HUDManager>();
        Canvas canvas = hud != null ? hud.GetComponent<Canvas>() : FindObjectOfType<Canvas>();
        if (canvas == null) return;

        promptRoot = new GameObject("PlantUpgradePromptPill", typeof(RectTransform), typeof(Image));
        RectTransform rt = promptRoot.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 46f);
        rt.sizeDelta = new Vector2(680f, 44f);

        Image bg = promptRoot.GetComponent<Image>();
        bg.color = PromptGlass;
        bg.raycastTarget = false;

        GameObject txtGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.SetParent(rt, false);
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(18f, 4f);
        txtRt.offsetMax = new Vector2(-18f, -4f);

        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = hud != null && hud.coinsText != null
            ? hud.coinsText.font
            : AssemblyVisualBuilder.ResolveProjectFont();
        if (font != null) tmp.font = font;
        tmp.fontSize = 16.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.95f, 0.97f, 0.96f, 1f);
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
        promptLabel = tmp;
    }

    void ShowUpgradePrompt(PowerPlantController plant, int nextLevel, int cost)
    {
        EnsurePromptUi();
        if (promptRoot == null || promptLabel == null) return;

        bool canAfford = TycoonManager.Instance != null && TycoonManager.Instance.ecoCoins >= cost;
        string costColor = canAfford ? "#80FFAA" : "#FFC93C";
        string text =
            $"<color=#7CE8FF>[{GameSettings.KeyUpgrades}]</color> Upgrade {plant.plantDisplayName} ke Lv {nextLevel} " +
            $"(<color={costColor}>{cost} EcoCoin</color>) | +25% Daya & Income";

        if (text != lastPromptText)
        {
            lastPromptText = text;
            promptLabel.text = text;
        }
        SetPromptVisible(true);
    }

    void SetPromptVisible(bool visible)
    {
        if (promptRoot != null && promptRoot.activeSelf != visible)
            promptRoot.SetActive(visible);
    }
}
