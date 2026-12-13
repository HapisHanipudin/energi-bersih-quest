using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mengatur tingkat kecerahan lampu rumah dan lampu jalan di setiap pulau (Zona 2–5) secara bertahap.
/// - Pulau 1 (Zona 1) tetap menyala karena memiliki PLTU awal.
/// - Pulau 2–5 mulai dalam keadaan MATI (0%) saat belum ada pembangkit listrik.
/// - Setiap pembangkit listrik aktif menaikkan target kecerahan 1 tingkat (rasio working / totalPlants).
/// - Saat bencana merusak pembangkit, kecerahan turun PERLAHAN 1 tingkat; setelah diperbaiki, naik PERLAHAN kembali.
/// </summary>
public class IslandLightingController : MonoBehaviour
{
    public static IslandLightingController Instance { get; private set; }

    private sealed class IslandLightGroup
    {
        public int stageIndex;
        public int totalPlants;
        public float currentRatio;
        public bool initialized;
        public readonly List<StreetLampController> lamps = new List<StreetLampController>();
        public readonly List<Material> windowMaterials = new List<Material>();
        public readonly List<Light> houseLights = new List<Light>();
    }

    private readonly IslandLightGroup[] groups = new IslandLightGroup[GameProgressManager.StageCount];

    // Kecepatan perubahan rasio kecerahan (0.13/detik -> 1 tingkat 0.20–0.25 berubah perlahan dalam ~1.5–2 detik)
    private const float TransitionSpeed = 0.13f;

    private static readonly Color WindowOffColor = new Color(0.11f, 0.13f, 0.17f, 1f);
    private static readonly Color WindowOnColor = new Color(1.00f, 0.90f, 0.48f, 1f);
    private static readonly Color WindowEmissionColor = new Color(1.00f, 0.84f, 0.36f, 1f);
    private static readonly Color HouseLightColor = new Color(1.00f, 0.86f, 0.52f, 1f);

    public static IslandLightingController EnsureInitialized()
    {
        if (Instance == null)
        {
            GameObject host = GameObject.Find("StageZoneSpawnController");
            if (host == null) host = new GameObject("IslandLightingController");
            Instance = host.GetComponent<IslandLightingController>() ?? host.AddComponent<IslandLightingController>();
        }
        Instance.RebuildIslandBindings();
        return Instance;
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

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void RebuildIslandBindings()
    {
        string[] propGroupNames =
        {
            null,
            "Zona2_Props_BukitAngin",
            "Zona3_Props_SungaiHulu",
            "Zona4_Props_Pesisir",
            "Zona5_Props_KawahVulkanik"
        };

        GameObject islandsRoot = GameObject.Find("ThemedZoneIslands_Root");

        for (int s = 0; s < groups.Length; s++)
        {
            var g = new IslandLightGroup
            {
                stageIndex = s,
                totalPlants = PlantModelFactory.GetPlantCountForStage(s),
                currentRatio = (s == 0) ? 1f : 0f,
                initialized = false
            };
            groups[s] = g;

            if (s == 0) continue; // Pulau 1 punya PLTU awal, lampunya tidak dimatikan di awal

            Transform propRoot = islandsRoot != null && !string.IsNullOrEmpty(propGroupNames[s])
                ? islandsRoot.transform.Find(propGroupNames[s])
                : null;

            if (propRoot == null) continue;

            // 1. Kumpulkan semua lampu jalan pada pulau ini
            foreach (StreetLampController lamp in propRoot.GetComponentsInChildren<StreetLampController>(true))
            {
                if (lamp == null) continue;
                lamp.isIslandProgressiveLamp = true;
                g.lamps.Add(lamp);
            }

            // 2. Kumpulkan semua jendela rumah (M_WindowGlow) dan tambahkan lampu teras rumah hangat
            HashSet<Transform> processedHouses = new HashSet<Transform>();
            foreach (MeshRenderer mr in propRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                Material[] mats = mr.sharedMaterials;
                bool modified = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string matName = mats[m].name.ToLowerInvariant();
                    if (matName.Contains("window"))
                    {
                        Material inst = new Material(mats[m]);
                        inst.name = $"{mats[m].name}_Island{s + 1}";
                        inst.EnableKeyword("_EMISSION");
                        mats[m] = inst;
                        g.windowMaterials.Add(inst);
                        modified = true;

                        Transform houseRoot = mr.transform;
                        while (houseRoot.parent != null && houseRoot.parent != propRoot)
                            houseRoot = houseRoot.parent;

                        if (!processedHouses.Contains(houseRoot))
                        {
                            processedHouses.Add(houseRoot);
                            Light houseLight = EnsureHouseWarmLight(houseRoot);
                            if (houseLight != null) g.houseLights.Add(houseLight);
                        }
                    }
                }
                if (modified)
                    mr.sharedMaterials = mats;
            }

            // Hitung kondisi awal (jika pulau sudah tamat sebelumnya -> 1.0, jika baru mulai -> 0.0)
            float initialRatio = ComputeTargetRatio(s, g.totalPlants);
            g.currentRatio = initialRatio;
            g.initialized = true;
            ApplyGroupBrightness(g, initialRatio, StreetLampController.IsCurrentlyNight());
        }
    }

    static Light EnsureHouseWarmLight(Transform houseRoot)
    {
        Transform existing = houseRoot.Find("HouseProgressiveLight");
        if (existing != null)
            return existing.GetComponent<Light>();

        GameObject lightGo = new GameObject("HouseProgressiveLight");
        lightGo.transform.SetParent(houseRoot, false);
        lightGo.transform.localPosition = new Vector3(0f, 2.2f, 2.8f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = HouseLightColor;
        l.range = 10.5f;
        l.intensity = 0f;
        l.shadows = LightShadows.None;
        l.enabled = false;
        return l;
    }

    void Update()
    {
        bool isNight = StreetLampController.IsCurrentlyNight();
        float dt = Time.deltaTime;

        for (int s = 1; s < groups.Length; s++)
        {
            IslandLightGroup g = groups[s];
            if (g == null) continue;

            float target = ComputeTargetRatio(s, g.totalPlants);
            if (!g.initialized)
            {
                g.currentRatio = target;
                g.initialized = true;
                ApplyGroupBrightness(g, g.currentRatio, isNight);
                continue;
            }

            if (Mathf.Abs(g.currentRatio - target) > 0.001f)
            {
                g.currentRatio = Mathf.MoveTowards(g.currentRatio, target, dt * TransitionSpeed);
                ApplyGroupBrightness(g, g.currentRatio, isNight);
            }
            else if (Time.frameCount % 30 == 0)
            {
                ApplyGroupBrightness(g, g.currentRatio, isNight);
            }
        }
    }

    static float ComputeTargetRatio(int stageIdx, int totalPlants)
    {
        if (stageIdx <= 0) return 1f;
        int working = 0;
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController p = PowerPlantController.AllPlants[i];
            if (p == null || p.isCoalPlant) continue;
            if (!p.gameObject.activeInHierarchy) continue;
            if (p.islandStageIndex != stageIdx) continue;
            if (p.isBroken) continue;
            working++;
        }
        return Mathf.Clamp01((float)working / Mathf.Max(1, totalPlants));
    }

    static void ApplyGroupBrightness(IslandLightGroup g, float ratio, bool isNight)
    {
        // 1. Lampu jalan
        for (int i = 0; i < g.lamps.Count; i++)
        {
            if (g.lamps[i] != null)
                g.lamps[i].SetBrightnessRatio(ratio, isNight);
        }

        // 2. Jendela rumah (mati gelap saat ratio = 0, makin hangat terang seiring pembangkit selesai, redup perlahan saat bencana)
        Color albedo = Color.Lerp(WindowOffColor, WindowOnColor, ratio);
        float emissionStrength = (isNight ? 2.1f : 1.0f) * ratio;
        Color emission = ratio > 0.01f ? WindowEmissionColor * emissionStrength : Color.black;

        for (int i = 0; i < g.windowMaterials.Count; i++)
        {
            Material m = g.windowMaterials[i];
            if (m == null) continue;
            m.color = albedo;
            if (m.HasProperty("_EmissionColor"))
                m.SetColor("_EmissionColor", emission);
        }

        // 3. Cahaya PointLight rumah
        bool lightOn = ratio > 0.01f && isNight;
        for (int i = 0; i < g.houseLights.Count; i++)
        {
            Light l = g.houseLights[i];
            if (l == null) continue;
            l.enabled = lightOn;
            l.intensity = 1.85f * ratio;
            l.range = Mathf.Lerp(4.5f, 11.5f, ratio);
        }
    }
}
