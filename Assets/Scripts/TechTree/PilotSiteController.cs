using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Tapak generator Pilot interaktif di pulau (otomatis disembunyikan pada Mode Demo).
/// Menampilkan label BillboardText status kunci/biaya terdiskon, memicu BuildSiteController saat [E],
/// lalu mengaktifkan Visuals model/primitif + PowerPlantController + XP setelah Uji Nyala.
/// </summary>
public class PilotSiteController : MonoBehaviour
{
    [Header("Konfigurasi Node & Zona")]
    public string techNodeId = "perovskite_tandem";
    public int requiredZoneId = 1;
    public GeneratorRecipe recipe;

    [Header("Visual Pembangkit Pilot")]
    public GameObject modelPrefab;
    public Vector3 modelScale = Vector3.one;
    public float interactRange = 4.8f;

    [Header("Fallback Data (Jika Recipe Belum Terpasang)")]
    public EnergyType fallbackEnergyType = EnergyType.Solar;
    public int fallbackCoinCost = 280;
    public int fallbackOutput = 45;
    public int fallbackXP = 120;

    private GameObject contentRoot;
    private GameObject padRoot;
    private Renderer padDiscRenderer;
    private Light padGlowLight;
    private TMP_Text statusLabel;
    private BuildSiteController activeBuildSite;
    private PowerPlantController activePowerPlant;
    private GeneratorRecipe runtimeFallbackRecipe;
    private MaterialPropertyBlock padPropBlock;

    private bool isBuilt = false;
    private bool isBuilding = false;
    private bool playerNear = false;
    private float incomeTimer = 0f;

    void Awake()
    {
        padPropBlock = new MaterialPropertyBlock();
    }

    void Start()
    {
        TechTreeManager.EnsureExists();
        SubscribeEvents();
        RefreshModeVisibility();
    }

    void OnEnable()
    {
        SubscribeEvents();
        RefreshModeVisibility();
    }

    void OnDisable()
    {
        UnsubscribeEvents();
    }

    void OnDestroy()
    {
        UnsubscribeEvents();
        if (activeBuildSite != null)
            activeBuildSite.OnAssemblyCompleted -= OnPilotAssemblyCompleted;
        if (runtimeFallbackRecipe != null)
            Destroy(runtimeFallbackRecipe);
    }

    void SubscribeEvents()
    {
        GameSettings.DemoModeChanged -= RefreshModeVisibility;
        GameSettings.DemoModeChanged += RefreshModeVisibility;

        if (TechTreeManager.Instance != null)
        {
            TechTreeManager.Instance.OnTechTreeChanged -= RefreshPadDisplay;
            TechTreeManager.Instance.OnTechTreeChanged += RefreshPadDisplay;
        }
        if (ZoneManager.Instance != null)
        {
            ZoneManager.Instance.OnZoneUnlocked -= RefreshPadDisplay;
            ZoneManager.Instance.OnZoneUnlocked += RefreshPadDisplay;
        }
        if (TycoonManager.Instance != null)
        {
            TycoonManager.Instance.OnStateChanged -= RefreshPadDisplay;
            TycoonManager.Instance.OnStateChanged += RefreshPadDisplay;
        }
    }

    void UnsubscribeEvents()
    {
        GameSettings.DemoModeChanged -= RefreshModeVisibility;

        if (TechTreeManager.Instance != null)
            TechTreeManager.Instance.OnTechTreeChanged -= RefreshPadDisplay;
        if (ZoneManager.Instance != null)
            ZoneManager.Instance.OnZoneUnlocked -= RefreshPadDisplay;
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.OnStateChanged -= RefreshPadDisplay;
    }

    void RefreshModeVisibility()
    {
        if (StageZoneSpawnController.SuppressLegacyStandaloneSites)
        {
            if (contentRoot != null) contentRoot.SetActive(false);
            return;
        }
        bool fullMode = !GameSettings.DemoMode;
        if (fullMode && contentRoot == null)
        {
            BuildSitePad();
        }
        if (contentRoot != null)
        {
            contentRoot.SetActive(fullMode);
        }
        RefreshPadDisplay();
    }

    void BuildSitePad()
    {
        contentRoot = new GameObject("PilotContent");
        contentRoot.transform.SetParent(transform, false);

        Vector3 worldPos = transform.position;
        if (Terrain.activeTerrains != null && Terrain.activeTerrains.Length > 0)
        {
            worldPos.y = StageZoneSpawnController.SampleTerrainHeight(worldPos, worldPos.y);
            contentRoot.transform.position = worldPos;
        }

        padRoot = new GameObject("PilotPad");
        padRoot.transform.SetParent(contentRoot.transform, false);

        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "PilotPadDisc";
        disc.transform.SetParent(padRoot.transform, false);
        disc.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        disc.transform.localScale = new Vector3(3.2f, 0.06f, 3.2f);
        Collider discCol = disc.GetComponent<Collider>();
        if (discCol != null) discCol.enabled = false;
        padDiscRenderer = disc.GetComponent<Renderer>();
        if (padDiscRenderer != null)
        {
            padDiscRenderer.sharedMaterial = AssemblyVisualBuilder.CreateLitMaterial(
                new Color(0.95f, 0.72f, 0.20f), 0.25f, 0.55f, new Color(0.35f, 0.24f, 0.04f));
        }

        GameObject lightGo = new GameObject("PilotPadLight");
        lightGo.transform.SetParent(padRoot.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        padGlowLight = lightGo.AddComponent<Light>();
        padGlowLight.type = LightType.Point;
        padGlowLight.range = 6f;
        padGlowLight.intensity = 1.8f;
        padGlowLight.shadows = LightShadows.None;

        statusLabel = AssemblyVisualBuilder.CreateFloatingLabel(
            padRoot.transform, "PilotBillboardLabel", new Vector3(0f, 2.35f, 0f), 3.1f);
    }

    void Update()
    {
        if (GameSettings.DemoMode || contentRoot == null || !contentRoot.activeInHierarchy)
            return;

        if (isBuilt)
        {
            TickActivePilotIncome();
            return;
        }

        if (isBuilding) return;
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay) return;

        Transform player = FindPlayerTransform();
        bool nearNow = player != null && Vector3.Distance(player.position, contentRoot.transform.position) <= interactRange;
        if (nearNow != playerNear)
        {
            playerNear = nearNow;
            RefreshPadDisplay();
        }

        if (!playerNear) return;
        if (EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen || TechTreeUI.IsOpen) return;
        if (AssemblyComponentItem.CurrentlyCarried != null) return;

        if (Input.GetKeyDown(KeyCode.E) || GamepadInput.GetInteractDown())
        {
            TryStartPilotAssembly();
        }
    }

    void TickActivePilotIncome()
    {
        if (activePowerPlant == null || !activePowerPlant.gameObject.activeInHierarchy || activePowerPlant.isBroken)
            return;
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || TycoonManager.Instance == null)
            return;

        incomeTimer += Time.deltaTime;
        if (incomeTimer >= 2f)
        {
            incomeTimer -= 2f;
            if (activePowerPlant.incomeContribution > 0)
            {
                TycoonManager.Instance.AddCoins(activePowerPlant.incomeContribution);
            }
        }
    }

    void RefreshPadDisplay()
    {
        if (GameSettings.DemoMode || statusLabel == null || isBuilt || isBuilding)
            return;

        TechTreeManager mgr = TechTreeManager.Instance;
        TechNodeDefinition node = mgr != null ? mgr.GetNode(techNodeId) : null;
        string displayName = recipe != null ? recipe.displayName : (node != null ? node.displayName : techNodeId);

        int baseCost = recipe != null ? recipe.coinCost : (node != null ? node.baseCoinCost : fallbackCoinCost);
        int discountedCost = mgr != null ? mgr.GetDiscountedCoinCost(techNodeId, baseCost) : baseCost;

        bool zoneOk = ZoneManager.Instance == null || requiredZoneId <= 1 || ZoneManager.Instance.IsUnlocked(requiredZoneId);
        bool nodeOk = mgr != null && mgr.IsUnlocked(techNodeId);
        int coins = TycoonManager.Instance != null ? TycoonManager.Instance.ecoCoins : 0;
        bool canAfford = coins >= discountedCost;

        string statusLine;
        Color padColor;
        if (!zoneOk)
        {
            statusLine = $"<color=#FF8566>[TERKUNCI] Buka Zona {requiredZoneId} terlebih dahulu</color>";
            padColor = new Color(0.65f, 0.24f, 0.20f);
        }
        else if (!nodeOk)
        {
            statusLine = "<color=#FF8566>[TERKUNCI] Buka node di Pohon Teknologi [T]</color>";
            padColor = new Color(0.72f, 0.34f, 0.22f);
        }
        else if (!canAfford)
        {
            statusLine = $"<color=#FFC93C>[OK] TERBUKA • Kurang EcoCoin ({discountedCost} Coin)</color>";
            padColor = new Color(0.88f, 0.66f, 0.16f);
        }
        else if (playerNear)
        {
            statusLine = $"<color=#3DDC84>[OK] TERBUKA • Tekan [E] Mulai Rakit ({discountedCost} Coin)</color>";
            padColor = new Color(0.20f, 0.90f, 0.48f);
        }
        else
        {
            statusLine = $"<color=#80FFAA>[OK] TERBUKA • {discountedCost} EcoCoin (Dekati & Tekan [E])</color>";
            padColor = new Color(0.20f, 0.84f, 0.50f);
        }

        string costTag = discountedCost < baseCost
            ? $"<color=#7CE8FF>{discountedCost} EcoCoin</color> <color=#94A3B8>(hemat {baseCost - discountedCost})</color>"
            : $"{discountedCost} EcoCoin";

        statusLabel.text =
            $"<b>{displayName}</b>  <size=72%><color=#FFC93C>[PILOT]</color></size>\n" +
            $"<size=72%>{costTag}  |  Zona {requiredZoneId}</size>\n" +
            $"<size=74%>{statusLine}</size>";

        if (padDiscRenderer != null)
        {
            padDiscRenderer.GetPropertyBlock(padPropBlock);
            padPropBlock.SetColor("_Color", padColor);
            padPropBlock.SetColor("_EmissionColor", padColor * (zoneOk && nodeOk ? 1.1f : 0.35f));
            padDiscRenderer.SetPropertyBlock(padPropBlock);
        }

        if (padGlowLight != null)
        {
            padGlowLight.color = padColor;
            padGlowLight.enabled = zoneOk && nodeOk;
        }
    }

    void TryStartPilotAssembly()
    {
        if (isBuilding || isBuilt || TycoonManager.Instance == null) return;

        TechTreeManager mgr = TechTreeManager.EnsureExists();
        if (ZoneManager.Instance != null && requiredZoneId > 1 && !ZoneManager.Instance.IsUnlocked(requiredZoneId))
        {
            TycoonManager.Instance.hudManager?.ShowEducationToast(
                $"[TERKUNCI] Buka Zona {requiredZoneId} sebelum merakit pembangkit Pilot ini.");
            PlayPadSfx(false);
            return;
        }

        if (mgr == null || !mgr.IsUnlocked(techNodeId))
        {
            TycoonManager.Instance.hudManager?.ShowEducationToast(
                "[TERKUNCI] Node Pilot ini belum dibuka. Tekan [T] untuk membuka di Pohon Teknologi.");
            PlayPadSfx(false);
            return;
        }

        GeneratorRecipe activeRecipe = ResolveRecipe();
        int discountedCost = mgr.GetDiscountedCoinCost(techNodeId, activeRecipe.coinCost);
        if (!TycoonManager.Instance.TrySpendCoins(discountedCost))
        {
            int kurang = discountedCost - TycoonManager.Instance.ecoCoins;
            TycoonManager.Instance.hudManager?.ShowEducationToast(
                $"[!] EcoCoin kurang {kurang} untuk memulai perakitan {activeRecipe.displayName}.");
            PlayPadSfx(false);
            return;
        }

        PlayPadSfx(true);
        isBuilding = true;
        if (padRoot != null) padRoot.SetActive(false);

        activePowerPlant = CreatePilotPowerPlant(activeRecipe);

        GameObject buildGo = new GameObject($"Perakitan_{activeRecipe.recipeId}");
        buildGo.transform.SetParent(contentRoot.transform, false);
        buildGo.transform.localPosition = Vector3.zero;

        activeBuildSite = buildGo.AddComponent<BuildSiteController>();
        activeBuildSite.recipe = activeRecipe;
        activeBuildSite.targetPowerPlant = activePowerPlant;
        activeBuildSite.autoCreatePltsIfNoRecipe = false;
        activeBuildSite.registerWithTycoonOnComplete = false;
        activeBuildSite.buildSiteOnStart = true;
        activeBuildSite.OnAssemblyCompleted += OnPilotAssemblyCompleted;

        TycoonManager.Instance.hudManager?.ShowEducationToast(
            $"[PILOT] Perakitan <b>{activeRecipe.displayName}</b> dimulai! Pasang komponen dengan [E], lalu Uji Nyala.");
    }

    void OnPilotAssemblyCompleted(BuildSiteController completed, int stars, int finalOutput)
    {
        isBuilding = false;
        isBuilt = true;

        if (completed != null)
        {
            completed.OnAssemblyCompleted -= OnPilotAssemblyCompleted;
            foreach (Transform child in completed.transform)
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    PowerPlantController CreatePilotPowerPlant(GeneratorRecipe activeRecipe)
    {
        GameObject plantGo = new GameObject($"PilotPlant_{activeRecipe.recipeId}");
        plantGo.SetActive(false);
        plantGo.transform.SetParent(contentRoot.transform, false);
        plantGo.transform.localPosition = Vector3.zero;

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(plantGo.transform, false);

        if (modelPrefab != null)
        {
            GameObject instance = Instantiate(modelPrefab, visuals.transform, false);
            instance.transform.localScale = modelScale;
            foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
            GroundVisualsToLocalZero(instance.transform);
        }
        else
        {
            BuildFallbackPilotVisuals(visuals.transform, techNodeId);
        }

        PowerPlantController ctrl = plantGo.AddComponent<PowerPlantController>();
        ctrl.plantDisplayName = $"{activeRecipe.displayName} [PILOT]";
        ctrl.energyType = activeRecipe.energyType;
        ctrl.incomeContribution = activeRecipe.baseOutput;
        ctrl.canBeDamaged = true;
        ctrl.isCoalPlant = false;
        return ctrl;
    }

    static void GroundVisualsToLocalZero(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);

        float deltaY = root.position.y - b.min.y;
        root.position += Vector3.up * deltaY;
    }

    static void BuildFallbackPilotVisuals(Transform visuals, string nodeId)
    {
        string id = (nodeId ?? "").ToLowerInvariant();
        if (id.Contains("awe"))
        {
            // Stasiun winch darat + kabel tambat miring + layang-layang sayap udara
            Material baseMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.24f, 0.28f, 0.34f), 0.5f, 0.4f);
            Material drumMat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.92f, 0.62f, 0.14f), 0.4f, 0.6f);
            Material wingMat = AssemblyVisualBuilder.CreateLitMaterial(
                new Color(0.18f, 0.82f, 0.72f), 0.2f, 0.7f, new Color(0.06f, 0.35f, 0.30f));

            AddVisualPrimitive(PrimitiveType.Cube, "WinchBase", visuals, new Vector3(0f, 0.3f, 0f), new Vector3(2.0f, 0.6f, 1.6f), Vector3.zero, baseMat);
            AddVisualPrimitive(PrimitiveType.Cylinder, "WinchDrum", visuals, new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 0.6f, 0.7f), new Vector3(0f, 0f, 90f), drumMat);
            AddVisualPrimitive(PrimitiveType.Cylinder, "TetherLine", visuals, new Vector3(0f, 3.0f, 0.35f), new Vector3(0.06f, 2.3f, 0.06f), new Vector3(12f, 0f, 0f), baseMat);

            GameObject kitePivot = new GameObject("KitePivot");
            kitePivot.transform.SetParent(visuals, false);
            kitePivot.transform.localPosition = new Vector3(0f, 5.2f, 0.85f);
            AddVisualPrimitive(PrimitiveType.Cube, "MainWing", kitePivot.transform, Vector3.zero, new Vector3(3.4f, 0.14f, 1.1f), new Vector3(-18f, 0f, 0f), wingMat);
            AddVisualPrimitive(PrimitiveType.Cube, "TailFin", kitePivot.transform, new Vector3(0f, 0.25f, -0.7f), new Vector3(1.1f, 0.10f, 0.45f), new Vector3(-12f, 0f, 0f), drumMat);
            Rotate rot = kitePivot.AddComponent<Rotate>();
            rot.rotationAxis = Vector3.up;
            rot.rotationSpeed = 28f;
        }
        else if (id.Contains("osmotik"))
        {
            // Dua tangki air tawar/laut + modul membran PRO tengah + hidroturbin
            Material concrete = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.55f, 0.58f, 0.62f), 0.1f, 0.2f);
            Material freshTank = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.24f, 0.76f, 0.94f), 0.25f, 0.7f);
            Material seaTank = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.08f, 0.34f, 0.72f), 0.25f, 0.7f);
            Material membrane = AssemblyVisualBuilder.CreateLitMaterial(
                new Color(0.20f, 0.88f, 0.56f), 0.4f, 0.75f, new Color(0.06f, 0.35f, 0.20f));

            AddVisualPrimitive(PrimitiveType.Cube, "Foundation", visuals, new Vector3(0f, 0.15f, 0f), new Vector3(3.8f, 0.3f, 2.2f), Vector3.zero, concrete);
            AddVisualPrimitive(PrimitiveType.Cylinder, "FreshWaterTank", visuals, new Vector3(-1.2f, 1.15f, 0f), new Vector3(1.1f, 0.95f, 1.1f), Vector3.zero, freshTank);
            AddVisualPrimitive(PrimitiveType.Cylinder, "SeaWaterTank", visuals, new Vector3(1.2f, 1.15f, 0f), new Vector3(1.1f, 0.95f, 1.1f), Vector3.zero, seaTank);
            AddVisualPrimitive(PrimitiveType.Cylinder, "MembranePRO", visuals, new Vector3(0f, 1.05f, 0f), new Vector3(0.65f, 0.95f, 0.65f), new Vector3(0f, 0f, 90f), membrane);
            AddVisualPrimitive(PrimitiveType.Cube, "HydroTurbineBox", visuals, new Vector3(0f, 0.65f, -0.75f), new Vector3(0.8f, 0.7f, 0.6f), Vector3.zero, concrete);
        }
        else
        {
            Material mat = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.24f, 0.74f, 0.62f), 0.4f, 0.6f);
            AddVisualPrimitive(PrimitiveType.Cube, "PilotGeneratorBody", visuals, new Vector3(0f, 0.8f, 0f), new Vector3(2.2f, 1.6f, 2.2f), Vector3.zero, mat);
        }
    }

    static void AddVisualPrimitive(
        PrimitiveType type, string name, Transform parent,
        Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
    }

    GeneratorRecipe ResolveRecipe()
    {
        if (recipe != null) return recipe;
        if (runtimeFallbackRecipe != null) return runtimeFallbackRecipe;

        GeneratorRecipe r = ScriptableObject.CreateInstance<GeneratorRecipe>();
        r.name = "Runtime_" + techNodeId;
        r.recipeId = techNodeId;
        TechNodeDefinition node = TechTreeManager.Instance != null ? TechTreeManager.Instance.GetNode(techNodeId) : null;
        r.displayName = node != null ? node.displayName : techNodeId;
        r.zoneIndex = Mathf.Max(0, requiredZoneId - 1);
        r.energyType = fallbackEnergyType;
        r.maturityTier = MaturityTier.Pilot;
        r.coinCost = node != null ? node.baseCoinCost : fallbackCoinCost;
        r.baseOutput = fallbackOutput;
        r.cleanEnergyPercent = 0f;
        r.assemblyXP = fallbackXP;
        r.steps = new List<AssemblyStepData>
        {
            new AssemblyStepData
            {
                stepIndex = 0,
                componentId = "pondasi",
                componentName = "Pondasi Pilot",
                instruction = "Pasang pondasi tapak pembangkit pilot.",
                educationText = "Pondasi kokoh menjaga kestabilan perangkat uji coba.",
                localOffset = new Vector3(0f, 0.05f, 0f)
            },
            new AssemblyStepData
            {
                stepIndex = 1,
                componentId = "kabel",
                componentName = "Kabel Daya Pilot",
                instruction = "Pasang kabel penyalur daya ke gardu zona.",
                educationText = "Koneksi terstandar menjaga keselamatan penyaluran daya.",
                localOffset = new Vector3(0.9f, 0.08f, -0.3f)
            },
            new AssemblyStepData
            {
                stepIndex = 2,
                componentId = "saklar_uji",
                componentName = "Saklar Uji Pilot",
                instruction = "Pasang saklar uji lalu tekan [E] untuk Uji Nyala.",
                educationText = "Uji nyala memvalidasi performa teknologi pilot.",
                localOffset = new Vector3(0f, 0.08f, -1.35f)
            }
        };

        runtimeFallbackRecipe = r;
        return runtimeFallbackRecipe;
    }

    void PlayPadSfx(bool positive)
    {
        if (TycoonManager.Instance == null) return;
        TycoonBuyPad anyPad = FindObjectOfType<TycoonBuyPad>(true);
        if (anyPad == null) return;
        AudioClip clip = positive ? anyPad.purchaseClip : anyPad.denyClip;
        if (clip != null) TycoonManager.Instance.PlaySfx(clip, 0.85f);
    }

    static Transform FindPlayerTransform()
    {
        if (TycoonManager.Instance != null && TycoonManager.Instance.playerController != null)
            return TycoonManager.Instance.playerController.transform;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }
}
