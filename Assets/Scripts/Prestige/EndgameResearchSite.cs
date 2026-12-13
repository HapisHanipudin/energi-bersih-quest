using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum EndgameSiteKind
{
    Otec,
    Sbsp,
    Fusi
}

/// <summary>
/// Tapak riset endgame. Tersembunyi di Demo Mode, aktif di Full Mode.
/// OTEC di Zona 4, SBSP dan Fusi di Zona 5.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public class EndgameResearchSite : MonoBehaviour
{
    public EndgameSiteKind kind = EndgameSiteKind.Otec;
    public GeneratorRecipe recipe;
    public int zoneId = 4;

    BoxCollider trigger;
    GameObject content;
    GameObject pad;
    TMP_Text label;
    BuildSiteController site;
    GeneratorRecipe runtimeRecipe;
    TycoonManager tycoon;
    ZoneManager zones;
    PrestigeManager prestige;
    bool bound;

    void Awake()
    {
        if (kind == EndgameSiteKind.Otec)
            zoneId = zoneId <= 0 ? 4 : zoneId;
        else if (zoneId <= 0)
            zoneId = 5;

        trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.enabled = false;
        trigger.size = new Vector3(4.2f, 1.6f, 4.2f);
        trigger.center = new Vector3(0f, 0.8f, 0f);
    }

    void Start()
    {
        Bind();
        RefreshMode();
    }

    void OnDestroy()
    {
        GameSettings.DemoModeChanged -= RefreshMode;
        if (tycoon != null) tycoon.OnStateChanged -= RefreshLabel;
        if (zones != null) zones.OnZoneUnlocked -= RefreshLabel;
        if (prestige != null) prestige.OnPrestigeChanged -= RefreshLabel;
        if (site != null) site.OnAssemblyCompleted -= OnCommissioned;
        if (runtimeRecipe != null) Destroy(runtimeRecipe);
    }

    void Bind()
    {
        if (bound) return;
        tycoon = TycoonManager.Instance;
        zones = ZoneManager.Instance;
        prestige = PrestigeManager.Instance;
        if (tycoon != null) tycoon.OnStateChanged += RefreshLabel;
        if (zones != null) zones.OnZoneUnlocked += RefreshLabel;
        if (prestige != null) prestige.OnPrestigeChanged += RefreshLabel;
        GameSettings.DemoModeChanged += RefreshMode;
        bound = true;
    }

    void RefreshMode()
    {
        if (StageZoneSpawnController.SuppressLegacyStandaloneSites)
        {
            if (content != null) content.SetActive(false);
            if (pad != null) pad.SetActive(false);
            if (trigger != null) trigger.enabled = false;
            return;
        }
        bool fullMode = !GameSettings.DemoMode;
        if (fullMode && content == null)
            CreatePad();
        if (content != null)
            content.SetActive(fullMode);
        if (pad != null)
            pad.SetActive(fullMode && site == null);
        if (trigger != null)
            trigger.enabled = fullMode && site == null;
        RefreshLabel();
    }

    void CreatePad()
    {
        ResolveRecipe();
        content = new GameObject("Tapak Riset");
        content.transform.SetParent(transform, false);
        Vector3 position = transform.position;
        if (kind != EndgameSiteKind.Otec && Terrain.activeTerrains != null && Terrain.activeTerrains.Length > 0)
        {
            position.y = StageZoneSpawnController.SampleTerrainHeight(position, position.y);
            content.transform.position = position;
        }
        trigger.center = transform.InverseTransformPoint(position) + Vector3.up * 0.8f;

        pad = new GameObject("Pad Riset");
        pad.transform.SetParent(content.transform, false);
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Landasan";
        disc.transform.SetParent(pad.transform, false);
        disc.transform.localPosition = Vector3.up * 0.08f;
        disc.transform.localScale = new Vector3(3.4f, 0.08f, 3.4f);
        Collider discCollider = disc.GetComponent<Collider>();
        if (discCollider != null) discCollider.enabled = false;
        Tint(disc, PadColor());
        label = AssemblyVisualBuilder.CreateFloatingLabel(pad.transform, "LabelRiset", Vector3.up * 2.3f, 2.6f);
    }

    void RefreshLabel()
    {
        if (label == null || site != null || GameSettings.DemoMode) return;
        GeneratorRecipe current = ResolveRecipe();
        if (current == null) return;
        string status = BuildStatus(current);
        string cleanNote = current.isNonRenewableClean ? "\nBersih, bukan terbarukan" : "";
        int coinCost = prestige != null ? prestige.ScaleCoinCost(current.coinCost) : current.coinCost;
        label.text =
            $"<b>{current.displayName}</b>\n{current.GetMaturityLabel()}{cleanNote}\n" +
            $"Level {current.requiredLevel}  |  {coinCost} EcoCoin  |  {current.researchPointCost} Poin Riset\n" +
            $"<size=78%>{status}</size>";
    }

    string BuildStatus(GeneratorRecipe current)
    {
        if (zones != null && !zones.IsUnlocked(zoneId))
            return $"[!] Zona {zoneId} terkunci";
        int level = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        if (level < current.requiredLevel)
            return $"[!] Butuh Level {current.requiredLevel}";
        int points = prestige != null ? prestige.PrestigeResearchPoints : 0;
        if (points < current.researchPointCost)
            return "[!] Poin Riset belum cukup";
        int coinCost = prestige != null ? prestige.ScaleCoinCost(current.coinCost) : current.coinCost;
        if (tycoon == null || tycoon.ecoCoins < coinCost)
            return "[!] Kumpulkan EcoCoin";
        return "[OK] Injak untuk mulai riset";
    }

    void OnTriggerEnter(Collider other)
    {
        if (GameSettings.DemoMode || site != null || !other.CompareTag("Player")) return;
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return;
        Bind();
        GeneratorRecipe current = ResolveRecipe();
        if (current == null || tycoon == null) return;

        if (zones != null && !zones.IsUnlocked(zoneId))
        {
            tycoon.hudManager?.ShowEducationToast($"Buka Zona {zoneId} sebelum merakit {current.displayName}.");
            return;
        }

        int level = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        if (level < current.requiredLevel)
        {
            tycoon.hudManager?.ShowEducationToast($"Butuh Level {current.requiredLevel}. Level kamu {level}.");
            return;
        }

        if (prestige == null)
            prestige = PrestigeManager.Instance;
        int points = prestige != null ? prestige.PrestigeResearchPoints : 0;
        if (points < current.researchPointCost)
        {
            tycoon.hudManager?.ShowEducationToast(
                $"Butuh {current.researchPointCost} Poin Riset. Saldo {points}. Dapatkan lewat Rebirth [P].");
            return;
        }

        string techNodeId = kind == EndgameSiteKind.Otec ? "otec" : (kind == EndgameSiteKind.Sbsp ? "sbsp_orbital" : "fusi_smr");
        if (TechTreeManager.Instance != null && !TechTreeManager.Instance.IsUnlocked(techNodeId))
        {
            tycoon.hudManager?.ShowEducationToast($"Buka node {current.displayName} di Tech Tree [T] terlebih dahulu.");
            return;
        }

        int coinCost = prestige != null ? prestige.ScaleCoinCost(current.coinCost) : current.coinCost;
        if (TechTreeManager.Instance != null)
            coinCost = TechTreeManager.Instance.GetDiscountedCoinCost(techNodeId, coinCost);
        if (tycoon.ecoCoins < coinCost)
        {
            tycoon.hudManager?.ShowEducationToast($"Kurang {coinCost - tycoon.ecoCoins} EcoCoin untuk tapak riset ini.");
            return;
        }

        if (prestige != null && !prestige.TrySpendResearchPoints(current.researchPointCost))
            return;
        if (!tycoon.TrySpendCoins(coinCost))
        {
            if (prestige != null)
                prestige.RefundResearchPoints(current.researchPointCost);
            return;
        }

        trigger.enabled = false;
        if (pad != null) pad.SetActive(false);
        SpawnBuild(current);
    }

    void SpawnBuild(GeneratorRecipe current)
    {
        PowerPlantController plant = CreateLandmark(current);
        GameObject build = new GameObject("Perakitan Riset");
        build.transform.SetParent(content.transform, false);
        site = build.AddComponent<BuildSiteController>();
        site.recipe = current;
        site.targetPowerPlant = plant;
        site.autoCreatePltsIfNoRecipe = false;
        site.buildSiteOnStart = true;
        site.registerWithTycoonOnComplete = true;
        site.nextObjectiveOnComplete = "Lanjutkan riset, atau capai 100% energi bersih untuk Rebirth.";
        site.OnAssemblyCompleted += OnCommissioned;
    }

    PowerPlantController CreateLandmark(GeneratorRecipe current)
    {
        GameObject plant = new GameObject(current.displayName);
        plant.transform.SetParent(content.transform, false);
        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(plant.transform, false);
        switch (kind)
        {
            case EndgameSiteKind.Sbsp:
                BuildSbspLandmark(visuals.transform);
                break;
            case EndgameSiteKind.Fusi:
                BuildFusiLandmark(visuals.transform);
                break;
            default:
                BuildOtecLandmark(visuals.transform);
                break;
        }

        plant.SetActive(false);
        PowerPlantController controller = plant.AddComponent<PowerPlantController>();
        controller.plantDisplayName = current.displayName;
        controller.energyType = current.energyType;
        controller.incomeContribution = current.baseOutput;
        controller.canBeDamaged = true;
        controller.isCoalPlant = false;
        return controller;
    }

    void OnCommissioned(BuildSiteController completed, int stars, int output)
    {
        if (completed == null) return;
        foreach (Transform child in completed.transform)
            child.gameObject.SetActive(false);
    }

    GeneratorRecipe ResolveRecipe()
    {
        if (recipe != null) return recipe;
        switch (kind)
        {
            case EndgameSiteKind.Sbsp:
                runtimeRecipe = CreateSbspRecipe();
                break;
            case EndgameSiteKind.Fusi:
                runtimeRecipe = CreateFusiRecipe();
                break;
            default:
                runtimeRecipe = CreateOtecRecipe();
                break;
        }
        recipe = runtimeRecipe;
        return recipe;
    }

    Color PadColor()
    {
        switch (kind)
        {
            case EndgameSiteKind.Sbsp: return new Color(0.20f, 0.38f, 0.72f);
            case EndgameSiteKind.Fusi: return new Color(0.72f, 0.46f, 0.16f);
            default: return new Color(0.08f, 0.45f, 0.52f);
        }
    }

    static void BuildOtecLandmark(Transform root)
    {
        Part(root, PrimitiveType.Cylinder, "Platform", new Vector3(0f, 0.16f, 0f), new Vector3(4.4f, 0.12f, 4.4f), new Color(0.12f, 0.42f, 0.50f));
        Part(root, PrimitiveType.Cylinder, "PipaDingin", new Vector3(-0.2f, 1.7f, 0.1f), new Vector3(0.28f, 1.6f, 0.28f), new Color(0.08f, 0.22f, 0.42f));
        Part(root, PrimitiveType.Cylinder, "IntakeHangat", new Vector3(0f, 0.42f, 0f), new Vector3(2.3f, 0.06f, 2.3f), new Color(0.93f, 0.52f, 0.18f));
        Part(root, PrimitiveType.Cube, "Evaporator", new Vector3(1.15f, 0.7f, 0f), new Vector3(1.15f, 0.72f, 0.82f), new Color(0.74f, 0.82f, 0.86f));
        Part(root, PrimitiveType.Sphere, "Turbin", new Vector3(0.15f, 0.95f, -0.15f), new Vector3(0.72f, 0.72f, 0.72f), new Color(0.18f, 0.82f, 0.68f));
    }

    static void BuildSbspLandmark(Transform root)
    {
        Part(root, PrimitiveType.Cylinder, "Tiang", new Vector3(0f, 1.3f, 0f), new Vector3(0.22f, 1.3f, 0.22f), new Color(0.82f, 0.86f, 0.9f));
        Part(root, PrimitiveType.Cylinder, "Rectenna", new Vector3(0f, 2.55f, 0f), new Vector3(3.1f, 0.06f, 3.1f), new Color(0.18f, 0.36f, 0.78f));
        Part(root, PrimitiveType.Sphere, "NodeOrbital", new Vector3(0f, 3.15f, 0f), new Vector3(0.42f, 0.42f, 0.42f), new Color(0.98f, 0.82f, 0.28f));
        Part(root, PrimitiveType.Cube, "KisiA", new Vector3(-0.7f, 2.62f, 0f), new Vector3(0.55f, 0.04f, 1.8f), new Color(0.55f, 0.78f, 0.95f));
        Part(root, PrimitiveType.Cube, "KisiB", new Vector3(0.7f, 2.62f, 0f), new Vector3(0.55f, 0.04f, 1.8f), new Color(0.55f, 0.78f, 0.95f));
    }

    static void BuildFusiLandmark(Transform root)
    {
        Part(root, PrimitiveType.Cube, "Landasan", new Vector3(0f, 0.12f, 0f), new Vector3(3.2f, 0.2f, 3.2f), new Color(0.28f, 0.30f, 0.34f));
        Part(root, PrimitiveType.Sphere, "Inti", new Vector3(0f, 1.15f, 0f), new Vector3(0.7f, 0.7f, 0.7f), new Color(0.98f, 0.72f, 0.22f));
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI * 2f / 8f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 1.05f, 1.15f, Mathf.Sin(angle) * 1.05f);
            Part(root, PrimitiveType.Cube, "Cincin" + i, pos, new Vector3(0.38f, 0.28f, 0.38f), new Color(0.62f, 0.72f, 0.78f));
        }
        Part(root, PrimitiveType.Cylinder, "Kontainmen", new Vector3(0f, 0.85f, 0f), new Vector3(0.9f, 0.7f, 0.9f), new Color(0.45f, 0.52f, 0.58f));
    }

    static void Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        Tint(go, color);
    }

    static void Tint(GameObject go, Color color)
    {
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer == null) return;
        var block = new MaterialPropertyBlock();
        block.SetColor("_Color", color);
        block.SetColor("_EmissionColor", color * 0.25f);
        renderer.SetPropertyBlock(block);
    }

    public static GeneratorRecipe CreateOtecRecipe()
    {
        GeneratorRecipe recipe = BaseRecipe(
            "otec_ocean", "OTEC Panas Laut", 4, EnergyType.Ocean, MaturityTier.Pilot, false,
            5, 2600, 40, 48, 12f, 150);
        Add(recipe, "pondasi", "Pondasi anjungan", "Pasang pondasi anjungan di perairan tenang.",
            "Anjungan menahan pipa air dingin dan modul penukar panas di atas laut.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f));
        Add(recipe, "intake_hangat", "Intake air hangat", "Pasang intake air laut permukaan yang hangat.",
            "Air permukaan tropis menjadi sumber panas siklus OTEC.", MiniPuzzleType.None, new Vector3(1.2f, 0.2f, 0.4f));
        Add(recipe, "pipa_dingin", "Pipa air laut dalam", "Pasang pipa air dingin dan atur kemiringannya.",
            "Pipa mencapai air laut dalam yang dingin agar selisih suhu cukup untuk siklus Rankine.", MiniPuzzleType.PipeSlope, new Vector3(-0.8f, 0.35f, 0.2f));
        Add(recipe, "evaporator", "Evaporator", "Pasang evaporator pada jalur air hangat.",
            "Evaporator mendidihkan fluida kerja memakai panas air permukaan.", MiniPuzzleType.None, new Vector3(0.4f, 0.45f, -0.6f));
        Add(recipe, "fluida_kerja", "Fluida kerja", "Isi fluida kerja dan atur tekanannya.",
            "Fluida bertitik didih rendah menguap pada suhu air laut permukaan.", MiniPuzzleType.PressureControl, new Vector3(-0.3f, 0.4f, -0.8f));
        Add(recipe, "turbin", "Turbin uap", "Dudukkan turbin pada jalur uap fluida kerja.",
            "Uap memutar turbin. OTEC dapat memasok listrik dasar 24 jam.", MiniPuzzleType.None, new Vector3(0f, 0.7f, 0f));
        Add(recipe, "generator", "Generator", "Sambungkan generator pada poros turbin.",
            "Generator mengubah putaran turbin menjadi listrik.", MiniPuzzleType.None, new Vector3(0.8f, 0.55f, 0.2f));
        Add(recipe, "kondensor", "Kondensor", "Pasang kondensor yang didinginkan air laut dalam.",
            "Air laut dalam mengembunkan fluida kerja supaya siklus tertutup berulang.", MiniPuzzleType.None, new Vector3(-1.1f, 0.35f, -0.4f));
        Add(recipe, "kabel", "Kabel ke pantai", "Cocokkan kabel daya dari anjungan ke pantai.",
            "Listrik OTEC dikirim ke gardu pantai. Potensi OTEC Indonesia ditaksir sekitar 57 GW, dengan pilot 5 MW di Bali Utara pada 2026.", MiniPuzzleType.WireColor, new Vector3(1.3f, 0.12f, -0.8f));
        Add(recipe, "saklar_uji", "Saklar uji nyala", "Pasang saklar uji lalu tekan [E] untuk uji nyala OTEC.",
            "Uji nyala memastikan siklus hangat-dingin siap sebelum desa menerima daya.", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.45f));
        return recipe;
    }

    public static GeneratorRecipe CreateSbspRecipe()
    {
        GeneratorRecipe recipe = BaseRecipe(
            "sbsp_orbital", "SBSP Antena Penerima (Riset)", 5, EnergyType.Solar, MaturityTier.Riset, false,
            4, 480, 120, 70, 15f, 160);
        Add(recipe, "pondasi", "Landasan Rectenna Bumi", "Pasang landasan penerima gelombang mikro (rectenna) di Bumi.",
            "SBSP menangkap sinar matahari di orbit tanpa gangguan awan maupun malam.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f));
        Add(recipe, "panel_rectenna", "Array Penerima Gelombang", "Pasang elemen antena penyearah (rectenna) pengubah RF ke DC.",
            "Caltech MAPLE dan uji di China (efisiensi 20,8% pada jarak 100 m) meneliti transmisi nirkabel ini.", MiniPuzzleType.None, new Vector3(0f, 0.55f, 0f));
        Add(recipe, "inverter", "Inverter Sinkronisasi Grid", "Pasang inverter dan cocokkan kabel distribusi daya.",
            "Status riset, belum komersial. Masih perlu peluncuran murah dan pancaran yang aman.", MiniPuzzleType.WireColor, new Vector3(-1.1f, 0.08f, -0.3f));
        Add(recipe, "saklar_uji", "Saklar Uji Riset SBSP", "Pasang saklar uji lalu tekan [E] untuk simulasi penerimaan daya orbital.",
            "Data per Desember 2026, teknologi SBSP masih dalam tahap riset eksperimental.", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.4f));
        return recipe;
    }

    public static GeneratorRecipe CreateFusiRecipe()
    {
        GeneratorRecipe recipe = BaseRecipe(
            "fusi_smr", "Fusi Nuklir / SMR (Riset)", 5, EnergyType.General, MaturityTier.Riset, true,
            4, 520, 150, 85, 15f, 180);
        Add(recipe, "pondasi", "Perisai Kontainmen Modular", "Pasang struktur perisai kontainmen berstandar keselamatan tinggi.",
            "Teknologi nuklir generasi baru dirancang sebagai sistem kompak rendah emisi karbon.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f));
        Add(recipe, "inti_reaktor", "Kontrol Tekanan dan Plasma", "Kalibrasi parameter operasi inti energi bersih.",
            "Helion menargetkan fusi 2028. SMR Linglong One menuju operasi akhir 2026.", MiniPuzzleType.PressureControl, new Vector3(0f, 0.5f, 0f));
        Add(recipe, "kabel", "Sistem Penyaluran Daya", "Pasang jalur daya berkapasitas tinggi ke gardu induk.",
            "Bersih, bukan terbarukan, karena memakai bahan bakar isotop.", MiniPuzzleType.None, new Vector3(1.1f, 0.08f, -0.3f));
        Add(recipe, "saklar_uji", "Saklar Uji Simulasi Fusi/SMR", "Pasang saklar uji lalu tekan [E] untuk uji pembangkit riset.",
            "Data per Desember 2026, fusi masih tahap riset dan belum komersial.", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.4f));
        return recipe;
    }

    static GeneratorRecipe BaseRecipe(
        string id, string title, int zone, EnergyType energy, MaturityTier maturity, bool nonRenewable,
        int level, int coins, int research, int output, float clean, int xp)
    {
        GeneratorRecipe recipe = ScriptableObject.CreateInstance<GeneratorRecipe>();
        recipe.name = "Recipe_" + id;
        recipe.recipeId = id;
        recipe.displayName = title;
        recipe.zoneIndex = zone;
        recipe.energyType = energy;
        recipe.maturityTier = maturity;
        recipe.isNonRenewableClean = nonRenewable;
        recipe.requiredLevel = level;
        recipe.coinCost = coins;
        recipe.researchPointCost = research;
        recipe.baseOutput = output;
        recipe.cleanEnergyPercent = clean;
        recipe.assemblyXP = xp;
        recipe.star1Factor = 0.8f;
        recipe.star2Factor = 1f;
        recipe.star3Factor = 1.15f;
        recipe.steps = new List<AssemblyStepData>();
        return recipe;
    }

    static void Add(
        GeneratorRecipe recipe, string id, string name, string instruction, string education,
        MiniPuzzleType puzzle, Vector3 offset)
    {
        recipe.steps.Add(new AssemblyStepData
        {
            stepIndex = recipe.steps.Count,
            componentId = id,
            componentName = name,
            instruction = instruction,
            educationText = education,
            miniPuzzle = puzzle,
            localOffset = offset
        });
    }
}
