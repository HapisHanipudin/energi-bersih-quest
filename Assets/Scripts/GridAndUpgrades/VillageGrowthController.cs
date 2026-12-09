using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menumbuhkan detail kehidupan desa secara bertahap pada milestone energi bersih
/// 25%, 50%, 75%, dan 100% di titik aman yang tidak menghalangi jalur maupun pad.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(95)]
public class VillageGrowthController : MonoBehaviour
{
    public static VillageGrowthController Instance { get; private set; }

    private readonly List<Light> growthLights = new List<Light>();
    private readonly List<Material> createdMaterials = new List<Material>();

    private GameObject growthRoot;
    private TycoonManager boundTycoon;
    private int unlockedTier;
    private bool lastBlackout;

    private Material matWood;
    private Material matDarkMetal;
    private Material matWhiteTrim;
    private Material matLeafGreen;
    private Material matFlowerWarm;
    private Material matSolarBlue;
    private Material matGlowCyan;
    private Material matGlowWarm;
    private Material matBannerGreen;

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

    public static VillageGrowthController EnsureExists()
    {
        if (Instance != null) return Instance;

        VillageGrowthController existing = FindObjectOfType<VillageGrowthController>(true);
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

        return host.AddComponent<VillageGrowthController>();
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
        BindTycoon();
        EvaluateGrowth(notifyToast: false);
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        if (boundTycoon != null)
            boundTycoon.OnStateChanged -= HandleTycoonStateChanged;

        for (int i = 0; i < createdMaterials.Count; i++)
        {
            if (createdMaterials[i] != null)
                Destroy(createdMaterials[i]);
        }
        createdMaterials.Clear();
        Instance = null;
    }

    void Update()
    {
        BindTycoon();

        if (growthRoot != null)
        {
            bool visible = !HomeScreenManager.IsAtHome;
            if (growthRoot.activeSelf != visible)
                growthRoot.SetActive(visible);
        }

        bool blackout = PowerGridManager.Instance != null && PowerGridManager.Instance.IsBlackout;
        if (blackout != lastBlackout)
        {
            lastBlackout = blackout;
            RefreshGrowthLights(blackout);
        }
    }

    void BindTycoon()
    {
        TycoonManager current = TycoonManager.Instance;
        if (current == boundTycoon) return;

        if (boundTycoon != null)
            boundTycoon.OnStateChanged -= HandleTycoonStateChanged;

        boundTycoon = current;
        if (boundTycoon != null)
            boundTycoon.OnStateChanged += HandleTycoonStateChanged;
    }

    void HandleTycoonStateChanged()
    {
        EvaluateGrowth(notifyToast: true);
    }

    void EvaluateGrowth(bool notifyToast)
    {
        if (boundTycoon == null) return;
        float pct = boundTycoon.cleanEnergyPercent;

        if (unlockedTier < 1 && pct >= 25f)
        {
            unlockedTier = 1;
            SpawnTier25();
            if (notifyToast && !HomeScreenManager.IsAtHome)
                boundTycoon.hudManager?.ShowEducationToast("[DESA 25%] Taman bunga & lampu taman surya mulai menghiasi desa!");
        }
        if (unlockedTier < 2 && pct >= 50f)
        {
            unlockedTier = 2;
            SpawnTier50();
            if (notifyToast && !HomeScreenManager.IsAtHome)
                boundTycoon.hudManager?.ShowEducationToast("[DESA 50%] Gazebo warga, bangku surya, & spanduk energi bersih hadir!");
        }
        if (unlockedTier < 3 && pct >= 75f)
        {
            unlockedTier = 3;
            SpawnTier75();
            if (notifyToast && !HomeScreenManager.IsAtHome)
                boundTycoon.hudManager?.ShowEducationToast("[DESA 75%] Kios pengisian kendaraan listrik & lentera desa aktif!");
        }
        if (unlockedTier < 4 && pct >= 100f)
        {
            unlockedTier = 4;
            SpawnTier100();
        }
    }

    void EnsureRootAndMaterials()
    {
        if (growthRoot == null)
        {
            growthRoot = new GameObject("Village_GrowthProps");
            growthRoot.SetActive(!HomeScreenManager.IsAtHome);
        }

        if (matWood != null) return;
        matWood = CreateMat(new Color(0.50f, 0.33f, 0.19f), 0.05f, 0.25f);
        matDarkMetal = CreateMat(new Color(0.20f, 0.24f, 0.28f), 0.55f, 0.50f);
        matWhiteTrim = CreateMat(new Color(0.92f, 0.94f, 0.92f), 0.10f, 0.35f);
        matLeafGreen = CreateMat(new Color(0.22f, 0.64f, 0.28f), 0.0f, 0.20f);
        matFlowerWarm = CreateMat(new Color(0.98f, 0.72f, 0.22f), 0.05f, 0.35f);
        matSolarBlue = CreateMat(new Color(0.08f, 0.24f, 0.56f), 0.75f, 0.85f);
        matGlowCyan = CreateMat(new Color(0.24f, 0.92f, 0.68f), 0.20f, 0.85f, new Color(0.18f, 0.85f, 0.60f) * 1.6f);
        matGlowWarm = CreateMat(new Color(1.00f, 0.88f, 0.54f), 0.10f, 0.80f, new Color(1.00f, 0.82f, 0.42f) * 1.7f);
        matBannerGreen = CreateMat(new Color(0.14f, 0.70f, 0.44f), 0.05f, 0.30f);
    }

    Material CreateMat(Color albedo, float metallic, float smoothness, Color emission = default)
    {
        Shader sh = Shader.Find("Standard");
        Material m = new Material(sh != null ? sh : Shader.Find("Diffuse"));
        m.color = albedo;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (emission.maxColorComponent > 0.01f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
        }
        createdMaterials.Add(m);
        return m;
    }

    void SpawnTier25()
    {
        EnsureRootAndMaterials();
        Vector2[] lampSpots =
        {
            new Vector2(-4.8f, -3.5f),
            new Vector2(4.8f, -3.5f),
            new Vector2(-5.2f, 9.8f),
            new Vector2(5.2f, 9.8f)
        };
        for (int i = 0; i < lampSpots.Length; i++)
        {
            Vector2 p = lampSpots[i];
            BuildPlanterBox($"Planter_25_{i + 1}", p + new Vector2(p.x < 0f ? -0.9f : 0.9f, 0f));
            BuildSolarGardenLamp($"GardenLamp_25_{i + 1}", p);
        }

        BuildPlanterBox("Planter_25_HouseA", new Vector2(13.2f, 15.0f));
        BuildPlanterBox("Planter_25_HouseB", new Vector2(-8.8f, 15.2f));
    }

    void SpawnTier50()
    {
        EnsureRootAndMaterials();
        BuildSolarBench("SolarBench_50_East", new Vector2(6.0f, 0.2f), -90f);
        BuildSolarBench("SolarBench_50_West", new Vector2(-6.0f, 0.2f), 90f);
        BuildVillageGazebo("VillageGazebo_50", new Vector2(-6.6f, -11.5f), 35f);
        BuildCleanBanner("CleanBanner_50_E", new Vector2(3.8f, 12.2f), -18f);
        BuildCleanBanner("CleanBanner_50_W", new Vector2(-3.8f, 12.2f), 18f);
    }

    void SpawnTier75()
    {
        EnsureRootAndMaterials();
        BuildEvChargingKiosk("EvChargingKiosk_75", new Vector2(8.4f, -6.8f), -135f);

        Vector2[] lanternSpots =
        {
            new Vector2(11.2f, 2.8f),
            new Vector2(-8.4f, 3.6f),
            new Vector2(7.8f, -13.2f),
            new Vector2(-5.4f, 16.2f)
        };
        for (int i = 0; i < lanternSpots.Length; i++)
        {
            BuildGlowingLantern($"VillageLantern_75_{i + 1}", lanternSpots[i]);
        }
    }

    void SpawnTier100()
    {
        EnsureRootAndMaterials();
        BuildCelebrationArch("CleanEnergyArch_100", new Vector2(0f, -4.4f));

        Vector2[] festLights =
        {
            new Vector2(-3.6f, 2.8f),
            new Vector2(3.6f, 2.8f)
        };
        for (int i = 0; i < festLights.Length; i++)
        {
            BuildGlowingLantern($"CelebrationLantern_100_{i + 1}", festLights[i]);
        }
    }

    GameObject CreatePropRoot(string name, Vector2 xz, float yawDeg = 0f)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(growthRoot.transform, false);
        root.transform.position = SampleGround(xz.x, xz.y);
        root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
        return root;
    }

    static Vector3 SampleGround(float x, float z)
    {
        float y = 0f;
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
            y = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        return new Vector3(x, y, z);
    }

    static void AddPart(
        PrimitiveType type,
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 localScale,
        Vector3 localEuler,
        Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;

        // Properti dekoratif tidak memakai collider agar tidak menghalangi jalur pemain
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    void AddGrowthLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
    {
        GameObject lgo = new GameObject("GrowthLight");
        lgo.transform.SetParent(parent, false);
        lgo.transform.localPosition = localPos;
        Light lt = lgo.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.color = color;
        lt.intensity = intensity;
        lt.range = range;
        lt.shadows = LightShadows.None;
        lt.enabled = !(PowerGridManager.Instance != null && PowerGridManager.Instance.IsBlackout);
        growthLights.Add(lt);
    }

    void RefreshGrowthLights(bool blackout)
    {
        for (int i = growthLights.Count - 1; i >= 0; i--)
        {
            if (growthLights[i] == null)
            {
                growthLights.RemoveAt(i);
                continue;
            }
            growthLights[i].enabled = !blackout;
        }
    }

    void BuildPlanterBox(string name, Vector2 xz)
    {
        GameObject root = CreatePropRoot(name, xz);
        AddPart(PrimitiveType.Cube, "Box", root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.1f, 0.44f, 0.65f), Vector3.zero, matWood);
        AddPart(PrimitiveType.Sphere, "BushL", root.transform, new Vector3(-0.26f, 0.54f, 0f), new Vector3(0.42f, 0.34f, 0.42f), Vector3.zero, matLeafGreen);
        AddPart(PrimitiveType.Sphere, "BushR", root.transform, new Vector3(0.26f, 0.54f, 0f), new Vector3(0.42f, 0.34f, 0.42f), Vector3.zero, matLeafGreen);
        AddPart(PrimitiveType.Sphere, "FlowerCenter", root.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.24f, 0.20f, 0.24f), Vector3.zero, matFlowerWarm);
    }

    void BuildSolarGardenLamp(string name, Vector2 xz)
    {
        GameObject root = CreatePropRoot(name, xz);
        AddPart(PrimitiveType.Cylinder, "Post", root.transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.10f, 0.75f, 0.10f), Vector3.zero, matDarkMetal);
        AddPart(PrimitiveType.Sphere, "LampHead", root.transform, new Vector3(0f, 1.54f, 0f), new Vector3(0.28f, 0.22f, 0.28f), Vector3.zero, matGlowWarm);
        AddPart(PrimitiveType.Cube, "MiniSolar", root.transform, new Vector3(0f, 1.70f, 0f), new Vector3(0.38f, 0.04f, 0.28f), new Vector3(16f, 0f, 0f), matSolarBlue);
        AddGrowthLight(root.transform, new Vector3(0f, 1.52f, 0f), new Color(1f, 0.88f, 0.56f), 1.15f, 6.5f);
    }

    void BuildSolarBench(string name, Vector2 xz, float yawDeg)
    {
        GameObject root = CreatePropRoot(name, xz, yawDeg);
        AddPart(PrimitiveType.Cube, "Seat", root.transform, new Vector3(0f, 0.46f, 0f), new Vector3(1.8f, 0.10f, 0.55f), Vector3.zero, matWood);
        AddPart(PrimitiveType.Cube, "Backrest", root.transform, new Vector3(0f, 0.82f, -0.22f), new Vector3(1.8f, 0.46f, 0.08f), new Vector3(-10f, 0f, 0f), matWood);
        AddPart(PrimitiveType.Cube, "LegL", root.transform, new Vector3(-0.72f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.46f), Vector3.zero, matDarkMetal);
        AddPart(PrimitiveType.Cube, "LegR", root.transform, new Vector3(0.72f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.46f), Vector3.zero, matDarkMetal);
        AddPart(PrimitiveType.Cube, "SolarCanopy", root.transform, new Vector3(0f, 1.38f, -0.10f), new Vector3(1.9f, 0.06f, 0.75f), new Vector3(14f, 0f, 0f), matSolarBlue);
        AddPart(PrimitiveType.Cube, "CanopyPoleL", root.transform, new Vector3(-0.76f, 0.90f, -0.22f), new Vector3(0.08f, 0.96f, 0.08f), Vector3.zero, matDarkMetal);
        AddPart(PrimitiveType.Cube, "CanopyPoleR", root.transform, new Vector3(0.76f, 0.90f, -0.22f), new Vector3(0.08f, 0.96f, 0.08f), Vector3.zero, matDarkMetal);
    }

    void BuildVillageGazebo(string name, Vector2 xz, float yawDeg)
    {
        GameObject root = CreatePropRoot(name, xz, yawDeg);
        AddPart(PrimitiveType.Cylinder, "Deck", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(3.2f, 0.08f, 3.2f), Vector3.zero, matWhiteTrim);
        Vector2[] posts =
        {
            new Vector2(-1.15f, -1.15f),
            new Vector2(1.15f, -1.15f),
            new Vector2(-1.15f, 1.15f),
            new Vector2(1.15f, 1.15f)
        };
        for (int i = 0; i < posts.Length; i++)
        {
            AddPart(PrimitiveType.Cylinder, $"Post_{i + 1}", root.transform, new Vector3(posts[i].x, 1.25f, posts[i].y), new Vector3(0.14f, 1.18f, 0.14f), Vector3.zero, matWood);
        }
        AddPart(PrimitiveType.Cube, "RoofBase", root.transform, new Vector3(0f, 2.50f, 0f), new Vector3(3.1f, 0.14f, 3.1f), Vector3.zero, matBannerGreen);
        AddPart(PrimitiveType.Cube, "RoofSolarCap", root.transform, new Vector3(0f, 2.66f, 0f), new Vector3(2.2f, 0.12f, 2.2f), Vector3.zero, matSolarBlue);
        AddGrowthLight(root.transform, new Vector3(0f, 2.25f, 0f), new Color(1f, 0.90f, 0.62f), 1.6f, 8.5f);
    }

    void BuildCleanBanner(string name, Vector2 xz, float yawDeg)
    {
        GameObject root = CreatePropRoot(name, xz, yawDeg);
        AddPart(PrimitiveType.Cylinder, "Pole", root.transform, new Vector3(0f, 1.65f, 0f), new Vector3(0.09f, 1.65f, 0.09f), Vector3.zero, matDarkMetal);
        AddPart(PrimitiveType.Cube, "Flag", root.transform, new Vector3(0.48f, 2.55f, 0f), new Vector3(0.85f, 1.1f, 0.05f), Vector3.zero, matBannerGreen);
        AddPart(PrimitiveType.Cube, "FlagAccent", root.transform, new Vector3(0.48f, 2.55f, 0f), new Vector3(0.50f, 0.25f, 0.07f), Vector3.zero, matGlowCyan);
    }

    void BuildEvChargingKiosk(string name, Vector2 xz, float yawDeg)
    {
        GameObject root = CreatePropRoot(name, xz, yawDeg);
        AddPart(PrimitiveType.Cube, "Plinth", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(1.6f, 0.16f, 1.2f), Vector3.zero, matWhiteTrim);
        AddPart(PrimitiveType.Cube, "ChargerBody", root.transform, new Vector3(0f, 0.96f, 0f), new Vector3(0.68f, 1.6f, 0.42f), Vector3.zero, matDarkMetal);
        AddPart(PrimitiveType.Cube, "ScreenGlow", root.transform, new Vector3(0f, 1.24f, 0.22f), new Vector3(0.44f, 0.34f, 0.04f), Vector3.zero, matGlowCyan);
        AddPart(PrimitiveType.Cube, "Canopy", root.transform, new Vector3(0f, 2.18f, 0.05f), new Vector3(1.4f, 0.08f, 1.1f), new Vector3(12f, 0f, 0f), matSolarBlue);
        AddGrowthLight(root.transform, new Vector3(0f, 1.6f, 0.4f), new Color(0.24f, 0.94f, 0.65f), 1.4f, 7f);
    }

    void BuildGlowingLantern(string name, Vector2 xz)
    {
        GameObject root = CreatePropRoot(name, xz);
        AddPart(PrimitiveType.Cylinder, "Stand", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.11f, 1.15f, 0.11f), Vector3.zero, matDarkMetal);
        AddPart(PrimitiveType.Cube, "LanternCore", root.transform, new Vector3(0f, 2.38f, 0f), new Vector3(0.34f, 0.42f, 0.34f), Vector3.zero, matGlowCyan);
        AddPart(PrimitiveType.Cube, "LanternCap", root.transform, new Vector3(0f, 2.66f, 0f), new Vector3(0.46f, 0.10f, 0.46f), Vector3.zero, matDarkMetal);
        AddGrowthLight(root.transform, new Vector3(0f, 2.38f, 0f), new Color(0.35f, 0.95f, 0.72f), 1.5f, 8f);
    }

    void BuildCelebrationArch(string name, Vector2 xz)
    {
        GameObject root = CreatePropRoot(name, xz);
        AddPart(PrimitiveType.Cylinder, "PillarLeft", root.transform, new Vector3(-3.4f, 1.9f, 0f), new Vector3(0.26f, 1.9f, 0.26f), Vector3.zero, matWhiteTrim);
        AddPart(PrimitiveType.Cylinder, "PillarRight", root.transform, new Vector3(3.4f, 1.9f, 0f), new Vector3(0.26f, 1.9f, 0.26f), Vector3.zero, matWhiteTrim);
        AddPart(PrimitiveType.Cube, "ArchBeam", root.transform, new Vector3(0f, 3.9f, 0f), new Vector3(7.4f, 0.42f, 0.45f), Vector3.zero, matBannerGreen);
        AddPart(PrimitiveType.Cube, "ArchGlowStrip", root.transform, new Vector3(0f, 3.68f, 0f), new Vector3(6.6f, 0.10f, 0.48f), Vector3.zero, matGlowCyan);
        AddPart(PrimitiveType.Sphere, "OrbLeft", root.transform, new Vector3(-3.4f, 4.05f, 0f), new Vector3(0.48f, 0.48f, 0.48f), Vector3.zero, matGlowWarm);
        AddPart(PrimitiveType.Sphere, "OrbRight", root.transform, new Vector3(3.4f, 4.05f, 0f), new Vector3(0.48f, 0.48f, 0.48f), Vector3.zero, matGlowWarm);
        AddGrowthLight(root.transform, new Vector3(-3.4f, 3.9f, 0f), new Color(1f, 0.88f, 0.56f), 1.8f, 9f);
        AddGrowthLight(root.transform, new Vector3(3.4f, 3.9f, 0f), new Color(1f, 0.88f, 0.56f), 1.8f, 9f);
    }
}
