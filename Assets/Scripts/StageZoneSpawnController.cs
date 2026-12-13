using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mengelola 5 pulau bertema (Zona 1–5) saat runtime:
/// - Menyiapkan terrain, collector tersinkronisasi, dan jembatan antar pulau sesuai level yang terbuka (minimal 2 bintang).
/// - Menonaktifkan seluruh situs legacy (PilotSiteController, Zone5GeothermalSite, EndgameResearchSite) agar tidak ada
///   tombol, lingkaran, atau model pembangkit asing di pulau manapun (termasuk Pulau 1).
/// - Menyusun roster 5 pembangkit yang bisa dirakit per pulau secara bertahap (dasar dulu, lalu lanjutan muncul).
/// - Mempertahankan model pembangkit yang sudah selesai dibangun pada seluruh pulau yang telah dituntaskan.
/// - Mendeteksi sentuhan air laut di luar pulau untuk mengembalikan pemain ke titik spawn pulau aktif.
/// </summary>
public class StageZoneSpawnController : MonoBehaviour
{
    public const bool SuppressLegacyStandaloneSites = true;

    private const string RootName = "ThemedZoneIslands_Root";
    private const float BaseY = -6f;
    private const float MaxHeight = 24f;
    private const int HeightRes = 65;

    public static StageZoneSpawnController Instance { get; private set; }

    private static int lastConfiguredSceneHandle = -1;
    private static Transform cachedOceanTransform;

    // Posisi pad, buildAnchor, dan sudut rotasi Y khusus tiap pulau agar bebas dari jalan & pas menghadap air/sungai!
    static void GetIslandLayoutOffsets(int stageIdx, out Vector3[] padOffsets, out Vector3[] buildOffsets, out float[] buildYaws)
    {
        switch (stageIdx)
        {
            case 1: // Pulau 2 (Bukit Angin): jalan di Barat (localX [-34..-2], z=0) & Collector di (-14, 0) -> 4 titik di samping jalan!
                padOffsets = new[]
                {
                    new Vector3(6.5f, 0f, 5.5f),
                    new Vector3(6.5f, 0f, -5.5f),
                    new Vector3(-1.5f, 0f, 7.5f),
                    new Vector3(-1.5f, 0f, -7.5f)
                };
                buildOffsets = new[]
                {
                    new Vector3(11.5f, 0f, 9.5f),
                    new Vector3(11.5f, 0f, -9.5f),
                    new Vector3(-3.0f, 0f, 13.0f),
                    new Vector3(-3.0f, 0f, -13.0f)
                };
                buildYaws = new[] { 0f, 0f, 0f, 0f };
                break;

            case 2: // Pulau 3 (Sungai Hulu): jalan di Timur (localX [+2..+34], z=0) & sungai di selatan (localZ [-21.6..-14.4])
                    // Slot 2 (PLTMH Mikrohidro) diputar -90 deg agar roda kincir menghadap Selatan langsung masuk ke air sungai!
                padOffsets = new[]
                {
                    new Vector3(-5.5f, 0f, 5.5f),
                    new Vector3(3.5f, 0f, 6.0f),
                    new Vector3(-8.5f, 0f, -8.5f),
                    new Vector3(5.5f, 0f, -5.5f),
                    new Vector3(-8.0f, 0f, 0.0f)
                };
                buildOffsets = new[]
                {
                    new Vector3(-10.5f, 0f, 9.5f),
                    new Vector3(6.5f, 0f, 11.5f),
                    new Vector3(-10.0f, 0f, -13.6f),
                    new Vector3(10.5f, 0f, -8.5f),
                    new Vector3(-14.0f, 0f, 0.0f)
                };
                buildYaws = new[] { 0f, 0f, -90f, 0f, 0f };
                break;

            case 3: // Pulau 4 (Pesisir): laguna pantai dangkal meliuk-liuk di tengah-selatan (localZ ~ -11.5 +- 6.8)
                    // Slot 0 (PLTB) di darat barat laut; Slot 1 (PLTMH, -90 deg), 2 (Gelombang), 3 (Osmotik), 4 (OTEC) tepat di tepi/dalam air pantai!
                padOffsets = new[]
                {
                    new Vector3(-7.5f, 0f, 10.0f),
                    new Vector3(-14.5f, 0f, 1.5f),
                    new Vector3(-6.5f, 0f, -1.5f),
                    new Vector3(6.5f, 0f, -1.5f),
                    new Vector3(15.0f, 0f, 1.5f)
                };
                buildOffsets = new[]
                {
                    new Vector3(-13.5f, 0f, 13.5f),
                    new Vector3(-14.5f, 0f, -6.4f),
                    new Vector3(-7.5f, 0f, -11.5f),
                    new Vector3(10.5f, 0f, -8.2f),
                    new Vector3(16.5f, 0f, -10.5f)
                };
                buildYaws = new[] { 0f, -90f, 0f, 0f, 0f };
                break;

            default: // Pulau 5 (Kawah Vulkanik): jalan Selatan-Utara tepat di x=0 & kolam lava di (0, +24) -> semua di sisi kiri/kanan!
                padOffsets = new[]
                {
                    new Vector3(-5.5f, 0f, -5.5f),
                    new Vector3(5.5f, 0f, -5.5f),
                    new Vector3(-6.5f, 0f, 2.5f),
                    new Vector3(6.5f, 0f, 2.5f),
                    new Vector3(-5.5f, 0f, 10.0f)
                };
                buildOffsets = new[]
                {
                    new Vector3(-11.0f, 0f, -8.5f),
                    new Vector3(11.0f, 0f, -8.5f),
                    new Vector3(-13.5f, 0f, 3.5f),
                    new Vector3(13.5f, 0f, 3.5f),
                    new Vector3(-11.0f, 0f, 13.5f)
                };
                buildYaws = new[] { 0f, 0f, 0f, 0f, 0f };
                break;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null || FindObjectOfType<StageZoneSpawnController>() != null) return;
        GameObject host = new GameObject("StageZoneSpawnController");
        DontDestroyOnLoad(host);
        host.AddComponent<StageZoneSpawnController>();
    }

    public static Vector3 GetIslandCenter(int stageIdx)
    {
        switch (stageIdx)
        {
            case 0: return Vector3.zero;
            case 1: return new Vector3(94f, 0f, 12f);
            case 2: return new Vector3(-94f, 0f, 4f);
            case 3: return new Vector3(0f, 0f, -96f);
            default: return new Vector3(0f, 0f, 98f);
        }
    }

    public static void GetStageSpawnInfo(int stageIdx, out Vector3 center, out Vector3 spawnXZ, out float yaw, out string label)
    {
        center = GetIslandCenter(stageIdx);
        switch (stageIdx)
        {
            case 1:
                spawnXZ = new Vector3(70f, 0f, 12f);
                yaw = 90f;
                label = "Zona 2: Bukit Angin";
                break;
            case 2:
                spawnXZ = new Vector3(-70f, 0f, 4f);
                yaw = -90f;
                label = "Zona 3: Sungai Hulu";
                break;
            case 3:
                spawnXZ = new Vector3(0f, 0f, -72f);
                yaw = 180f;
                label = "Zona 4: Pesisir";
                break;
            case 4:
                spawnXZ = new Vector3(0f, 0f, 74f);
                yaw = 0f;
                label = "Zona 5: Kawah Vulkanik";
                break;
            default:
                spawnXZ = Vector3.zero;
                yaw = 0f;
                label = "Zona 1: Desa Pusat";
                break;
        }
    }

    /// <summary>
    /// Mengambil ketinggian terrain yang mencakup titik worldPos (mendukung semua 5 pulau Terrain).
    /// Tidak pernah mengenai atap rumah, pohon, atau lampu jalan.
    /// </summary>
    public static float SampleTerrainHeight(Vector3 worldPos, float fallbackY = 0f)
    {
        Terrain[] terrains = Terrain.activeTerrains;
        if (terrains != null && terrains.Length > 0)
        {
            for (int i = 0; i < terrains.Length; i++)
            {
                Terrain t = terrains[i];
                if (t == null || t.terrainData == null) continue;
                Vector3 tp = t.transform.position;
                Vector3 size = t.terrainData.size;
                if (worldPos.x >= tp.x && worldPos.x <= tp.x + size.x &&
                    worldPos.z >= tp.z && worldPos.z <= tp.z + size.z)
                {
                    return t.SampleHeight(worldPos) + tp.y;
                }
            }
        }

        RaycastHit[] hits = Physics.RaycastAll(new Vector3(worldPos.x, 45f, worldPos.z), Vector3.down, 90f);
        float bestY = float.NegativeInfinity;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider is TerrainCollider && hits[i].point.y > bestY)
                bestY = hits[i].point.y;
        }
        return bestY > float.NegativeInfinity ? bestY : fallbackY;
    }

    /// <summary>
    /// Mengembalikan true apabila pemain menyentuh air laut di luar daratan pulau (bukan sungai internal pulau).
    /// </summary>
    public static bool IsTouchingOuterOcean(Vector3 playerPos)
    {
        if (cachedOceanTransform == null)
        {
            GameObject ocean = GameObject.Find("Ocean_Water")
                ?? GameObject.Find("Ocean")
                ?? GameObject.Find("WaterPlane")
                ?? GameObject.Find("Sea");
            if (ocean != null) cachedOceanTransform = ocean.transform;
        }

        float oceanY = cachedOceanTransform != null ? cachedOceanTransform.position.y : -0.85f;
        if (playerPos.y > oceanY + 0.18f)
            return false;

        // Kecualikan sungai dangkal di dalam Pulau 1 (x ~ -16, z dalam [-34..34])
        if (Mathf.Abs(playerPos.x + 16f) < 3.6f && Mathf.Abs(playerPos.z + 0.75f) < 34f && playerPos.y > oceanY - 0.35f)
            return false;

        // Kecualikan alur sungai internal di dalam Pulau 3 (Sungai Hulu)
        Vector2 pXZ = new Vector2(playerPos.x, playerPos.z);
        Vector2 z3Center = new Vector2(-94f, 4f);
        if (Vector2.Distance(pXZ, z3Center) < 33f && playerPos.y > oceanY - 0.50f)
            return false;

        // Kecualikan air pantai / laguna dangkal di dalam Pulau 4 (Pesisir) agar pemain tidak di-respawn di pantai dalam pulau
        Vector2 z4Center = new Vector2(0f, -96f);
        if (Vector2.Distance(pXZ, z4Center) < 35f && playerPos.y > oceanY - 0.40f)
            return false;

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
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindProgressEvents();
        StartCoroutine(DeferredEnsureRoutine());
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (GameProgressManager.Instance != null)
            GameProgressManager.Instance.OnProgressUpdated -= RefreshDynamicWorldState;
    }

    void BindProgressEvents()
    {
        if (GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.OnProgressUpdated -= RefreshDynamicWorldState;
            GameProgressManager.Instance.OnProgressUpdated += RefreshDynamicWorldState;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        lastConfiguredSceneHandle = -1;
        cachedOceanTransform = null;
        BindProgressEvents();
        StartCoroutine(DeferredEnsureRoutine());
    }

    IEnumerator DeferredEnsureRoutine()
    {
        yield return null;
        EnsureSceneSetupNow();
        RefreshDynamicWorldState();
    }

    /// <summary>
    /// Dipanggil langsung oleh TycoonManager.Start() SEBELUM ApplySaveData() agar seluruh pad,
    /// model 3D, resep rakitan, jembatan, dan visual pulau selesai sudah siap sejak frame pertama.
    /// </summary>
    public static void EnsureSceneSetupNow()
    {
        Scene active = SceneManager.GetActiveScene();
        if (lastConfiguredSceneHandle == active.handle) return;
        if (FindObjectOfType<TycoonManager>() == null) return;

        lastConfiguredSceneHandle = active.handle;

        // 1. Panen dulu semua aset Recipe & modelPrefab (FBX) dari scene sebelum menonaktifkan situs legacy
        PlantModelFactory.HarvestSceneAssets();

        // 2. Pastikan 4 pulau bertema & laut tersedia, lalu matikan tembok penghalang Pulau 1 & cegah glitch auto-connect terrain
        EnsureThemedIslandsAtRuntime();
        FixAllTerrainsRendering();
        DisableCentralIslandWalls();

        // 3. Matikan seluruh situs legacy (PilotSiteController, Zone5GeothermalSite, EndgameResearchSite)
        //    agar TIDAK ADA tombol/lingkaran/model pembangkit asing di Pulau 1 maupun pulau lainnya!
        DisableLegacyStandaloneSites();

        // 4. Siapkan Collector di semua pulau
        EnsureCollectorsOnAllIslands();

        // 5. Ambil referensi 5 pad utama di scene & template model Pulau 1 (PLTS, PLTB, PLTMH)
        TycoonBuyPad[] pads = FindObjectsOfType<TycoonBuyPad>(true);
        System.Array.Sort(pads, (a, b) => a.cost.CompareTo(b.cost));

        GameObject island1SolarTemplate = pads.Length > 0 ? pads[0].objectToUnlock : null;
        GameObject island1WindTemplate = pads.Length > 1 ? pads[1].objectToUnlock : null;
        GameObject island1HydroTemplate = pads.Length > 2 ? pads[2].objectToUnlock : null;

        int stageIdx = GameProgressManager.Instance != null ? GameProgressManager.Instance.ActiveStageIndex : 0;

        // 6. Pertahankan model pembangkit yang sudah selesai pada seluruh pulau lain yang sudah tamat
        PreserveCompletedIslandsVisuals(pads, stageIdx, island1SolarTemplate, island1WindTemplate, island1HydroTemplate);

        // 7. Konfigurasi pulau aktif
        if (stageIdx <= 0)
        {
            ConfigureIsland1Pads(pads);
        }
        else
        {
            ConfigureThemedIslandStage(pads, stageIdx, island1SolarTemplate, island1WindTemplate, island1HydroTemplate);
        }

        // 8. Atur visibilitas jembatan & collector sesuai level yang terbuka (syarat min. 2 bintang)
        RefreshDynamicWorldState();

        // 9. Aktifkan sistem kecerahan bertahap lampu rumah & lampu jalan di Pulau 2–5
        IslandLightingController.EnsureInitialized();

        if (Instance != null)
            Instance.BindProgressEvents();
    }

    static void FixAllTerrainsRendering()
    {
        Terrain[] all = Terrain.activeTerrains;
        if (all == null) return;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            all[i].allowAutoConnect = false;
            all[i].drawInstanced = false;
        }
    }

    public static void RefreshDynamicWorldState()
    {
        RefreshBridgeVisibility();
        RefreshCollectorVisibility();
    }

    public static void ReapplyCompletedIslandsPassiveIncome()
    {
        if (TycoonManager.Instance == null) return;
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController p = PowerPlantController.AllPlants[i];
            if (p != null && p.gameObject.activeInHierarchy && p.isCompletedPreviousIslandPlant && !p.isCoalPlant && p.incomeContribution > 0)
            {
                TycoonManager.Instance.AddCompletedIslandPassiveIncome(p.energyType, p.incomeContribution);
            }
        }
    }

    static void RefreshBridgeVisibility()
    {
        var pm = GameProgressManager.Instance;
        // Jembatan menuju Pulau 2..5 (stage index 1..4) HANYA muncul jika level tersebut sudah terbuka
        // (yaitu level sebelumnya sudah selesai dengan minimal 2 bintang).
        SetBridgeGroupActive(new[] { "Bridge_Zona2_BukitAngin", "Bridge_Zona2" }, pm != null && pm.IsStageUnlocked(1));
        SetBridgeGroupActive(new[] { "Bridge_Zona3_SungaiHulu", "Bridge_Zona3" }, pm != null && pm.IsStageUnlocked(2));
        SetBridgeGroupActive(new[] { "Bridge_Zona4_Pesisir", "Bridge_Zona4" }, pm != null && pm.IsStageUnlocked(3));
        SetBridgeGroupActive(new[] { "Bridge_Zona5_KawahVulkanik", "Bridge_Zona5" }, pm != null && pm.IsStageUnlocked(4));
    }

    static void SetBridgeGroupActive(string[] names, bool visible)
    {
        GameObject root = GameObject.Find(RootName);
        for (int i = 0; i < names.Length; i++)
        {
            Transform found = root != null ? root.transform.Find(names[i]) : null;
            if (found != null)
            {
                found.gameObject.SetActive(visible);
                continue;
            }

            // Fallback cari di seluruh scene termasuk yang inactive
            foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t != null && t.name == names[i] && t.gameObject.scene.IsValid())
                {
                    t.gameObject.SetActive(visible);
                }
            }
        }
    }

    static void RefreshCollectorVisibility()
    {
        var pm = GameProgressManager.Instance;
        int activeStage = pm != null ? pm.ActiveStageIndex : 0;
        var collectorNames = new (string name, int stageIdx)[]
        {
            ("Collector_Zona2_BukitAngin", 1),
            ("Collector_Zona3_SungaiHulu", 2),
            ("Collector_Zona4_Pesisir", 3),
            ("Collector_Zona5_KawahVulkanik", 4)
        };

        GameObject root = GameObject.Find(RootName);
        for (int i = 0; i < collectorNames.Length; i++)
        {
            bool visible = activeStage == collectorNames[i].stageIdx
                        || (pm != null && pm.IsStageUnlocked(collectorNames[i].stageIdx));
            Transform found = root != null ? root.transform.Find(collectorNames[i].name) : null;
            if (found != null)
                found.gameObject.SetActive(visible);
        }
    }

    static void DisableLegacyStandaloneSites()
    {
        foreach (PilotSiteController p in FindObjectsOfType<PilotSiteController>(true))
        {
            if (p != null) p.gameObject.SetActive(false);
        }
        foreach (Zone5GeothermalSite g in FindObjectsOfType<Zone5GeothermalSite>(true))
        {
            if (g != null) g.gameObject.SetActive(false);
        }
        foreach (EndgameResearchSite r in FindObjectsOfType<EndgameResearchSite>(true))
        {
            if (r != null) r.gameObject.SetActive(false);
        }
    }

    static void ConfigureIsland1Pads(TycoonBuyPad[] pads)
    {
        for (int i = 0; i < pads.Length; i++)
        {
            if (pads[i] == null) continue;
            pads[i].useAssemblyOutsideDemo = true;
        }
    }

    /// <summary>
    /// Menampilkan kembali model 3D pembangkit yang sudah jadi pada SEMUA pulau (1..5) yang sudah diselesaikan,
    /// kecuali pulau yang sedang aktif dimainkan saat ini.
    /// </summary>
    static void PreserveCompletedIslandsVisuals(
        TycoonBuyPad[] island1Pads,
        int activeStageIdx,
        GameObject solarTemplate,
        GameObject windTemplate,
        GameObject hydroTemplate)
    {
        var pm = GameProgressManager.Instance;
        if (pm == null || pm.Profile == null || pm.Profile.stages == null) return;

        GameObject oldHolder = GameObject.Find("CompletedIslands_Visuals");
        if (oldHolder != null) Destroy(oldHolder);
        GameObject holder = new GameObject("CompletedIslands_Visuals");

        for (int s = 0; s < pm.Profile.stages.Count && s < GameProgressManager.StageCount; s++)
        {
            if (s == activeStageIdx) continue;
            if (!pm.Profile.stages[s].completed) continue;

            if (s == 0)
            {
                // Pulau 1 selesai: tampilkan seluruh pembangkit yang telah dibangun di Pulau 1 (PLTS, PLTB, PLTMH, Gardu)
                // Tetap pertahankan PowerPlantController agar bencana alam bisa menimpa Pulau 1 & dapat diperbaiki (+250 EcoCoin)!
                GameObject island1Group = new GameObject("Island1_CompletedVisuals");
                island1Group.transform.SetParent(holder.transform, false);

                for (int i = 0; i < island1Pads.Length; i++)
                {
                    TycoonBuyPad pad = island1Pads[i];
                    if (pad == null) continue;

                    if (pad.objectToUnlock != null)
                    {
                        GameObject clone = Instantiate(
                            pad.objectToUnlock,
                            pad.objectToUnlock.transform.position,
                            pad.objectToUnlock.transform.rotation,
                            island1Group.transform);
                        clone.name = pad.objectToUnlock.name + "_Island1Done";
                        clone.SetActive(true);
                        PowerPlantController ppc = PowerPlantController.ConfigureStructure(clone);
                        if (ppc != null)
                        {
                            ppc.islandStageIndex = 0;
                            ppc.isCompletedPreviousIslandPlant = true;
                            bool isMonument = clone.name.IndexOf("Monumen", System.StringComparison.OrdinalIgnoreCase) >= 0
                                           || (ppc.plantDisplayName != null && ppc.plantDisplayName.IndexOf("Monumen", System.StringComparison.OrdinalIgnoreCase) >= 0);
                            ppc.canBeDamaged = !ppc.isCoalPlant && !isMonument;
                            if (!ppc.isCoalPlant && ppc.incomeContribution > 0 && TycoonManager.Instance != null)
                                TycoonManager.Instance.AddCompletedIslandPassiveIncome(ppc.energyType, ppc.incomeContribution);
                        }
                    }

                    if (pad.smokeToDisable != null)
                    {
                        for (int k = 0; k < pad.smokeToDisable.Length; k++)
                        {
                            if (pad.smokeToDisable[k] != null)
                                pad.smokeToDisable[k].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        }
                    }
                }
            }
            else
            {
                // Pulau 2..5 selesai: tampilkan seluruh pembangkit khas pulau tersebut dalam kondisi sudah jadi (tanpa tombol/pad)
                // dan tetap aktif untuk bencana lintas pulau + pendapatan pasif!
                GameObject islandGroup = new GameObject($"Island{s + 1}_CompletedVisuals");
                islandGroup.transform.SetParent(holder.transform, false);

                Vector3 center = GetIslandCenter(s);
                GetIslandLayoutOffsets(s, out _, out Vector3[] buildOffsets, out float[] buildYaws);
                PlantModelFactory.IslandPlantSpec[] specs = PlantModelFactory.GetSpecsForStage(s, out _);
                for (int i = 0; i < specs.Length && i < buildOffsets.Length; i++)
                {
                    Vector3 buildXZ = center + buildOffsets[i];
                    float buildY = SampleTerrainHeight(buildXZ, 0f);
                    Vector3 buildPos = new Vector3(buildXZ.x, buildY, buildXZ.z);
                    float yawDeg = i < buildYaws.Length ? buildYaws[i] : 0f;

                    PlantModelFactory.CreatePlantObject(
                        specs[i].plantKey,
                        specs[i].displayTitle,
                        specs[i].energyType,
                        specs[i].incomeBonus,
                        buildPos,
                        islandGroup.transform,
                        solarTemplate,
                        windTemplate,
                        hydroTemplate,
                        completedFromPreviousIsland: true,
                        islandStageIndex: s,
                        yawDegrees: yawDeg);

                    if (TycoonManager.Instance != null)
                        TycoonManager.Instance.AddCompletedIslandPassiveIncome(specs[i].energyType, specs[i].incomeBonus);
                }
            }
        }
    }

    static void ConfigureThemedIslandStage(
        TycoonBuyPad[] pads,
        int stageIdx,
        GameObject island1SolarTemplate,
        GameObject island1WindTemplate,
        GameObject island1HydroTemplate)
    {
        GetStageSpawnInfo(stageIdx, out Vector3 center, out Vector3 spawnXZ, out float yaw, out string zoneLabel);

        // Nonaktifkan model asli Pulau 1 agar tidak dobel atau ikut terbawa (jika Pulau 1 selesai, klonnya sudah tampil di CompletedIslands_Visuals)
        for (int i = 0; i < pads.Length; i++)
        {
            if (pads[i] != null && pads[i].objectToUnlock != null)
                pads[i].objectToUnlock.SetActive(false);
        }

        GameObject oldAnchors = GameObject.Find("ActiveStage_BuildAnchors");
        if (oldAnchors != null) Destroy(oldAnchors);
        GameObject anchorHolder = new GameObject("ActiveStage_BuildAnchors");

        GameObject oldPlants = GameObject.Find("ActiveStage_Plants");
        if (oldPlants != null) Destroy(oldPlants);
        GameObject plantHolder = new GameObject("ActiveStage_Plants");

        PlantModelFactory.IslandPlantSpec[] specs = PlantModelFactory.GetSpecsForStage(stageIdx, out int basicPrereqCount);
        GetIslandLayoutOffsets(stageIdx, out Vector3[] padOffsets, out Vector3[] buildOffsets, out float[] buildYaws);
        int count = Mathf.Min(pads.Length, specs.Length);

        for (int i = 0; i < count; i++)
        {
            TycoonBuyPad pad = pads[i];
            if (pad == null) continue;

            Vector3 targetPadXZ = center + padOffsets[i % padOffsets.Length];
            float padY = SampleTerrainHeight(targetPadXZ, 0f);
            pad.transform.position = new Vector3(targetPadXZ.x, padY + 0.02f, targetPadXZ.z);

            Vector3 buildXZ = center + buildOffsets[i % buildOffsets.Length];
            float buildY = SampleTerrainHeight(buildXZ, 0f);
            Vector3 buildPos = new Vector3(buildXZ.x, buildY, buildXZ.z);
            float yawDeg = i < buildYaws.Length ? buildYaws[i] : 0f;

            GameObject anchorGo = new GameObject($"StageAnchor_{i}_{specs[i].plantKey}");
            anchorGo.transform.SetParent(anchorHolder.transform, false);
            anchorGo.transform.SetPositionAndRotation(buildPos, Quaternion.Euler(0f, yawDeg, 0f));
            pad.buildSiteAnchor = anchorGo.transform;

            GameObject plantGo = PlantModelFactory.CreatePlantObject(
                specs[i].plantKey,
                specs[i].displayTitle,
                specs[i].energyType,
                specs[i].incomeBonus,
                buildPos,
                plantHolder.transform,
                island1SolarTemplate,
                island1WindTemplate,
                island1HydroTemplate,
                completedFromPreviousIsland: false,
                islandStageIndex: stageIdx,
                yawDegrees: yawDeg);

            pad.objectToUnlock = plantGo;
            pad.buildTitle = specs[i].displayTitle;
            pad.energyType = specs[i].energyType;
            pad.cost = specs[i].cost;
            pad.incomeBonus = specs[i].incomeBonus;
            pad.cleanEnergyBonus = specs[i].cleanEnergyBonus;
            pad.educationFact = specs[i].educationFact;
            pad.nextObjectiveHint = specs[i].nextObjectiveHint;
            pad.requiredTechNodeId = specs[i].techNodeId ?? "";
            pad.useAssemblyOutsideDemo = true;
            pad.assemblyRecipe = PlantModelFactory.CreateRecipeInstance(specs[i].plantKey, specs[i]);
            pad.componentPrefabOverrides = System.Array.Empty<GameObject>();
            pad.villageLightsToTurnOn = System.Array.Empty<Light>();
            pad.smokeToDisable = System.Array.Empty<ParticleSystem>();
        }

        // Atur urutan pembukaan pad bertahap:
        // Pembangkit dasar (0 .. basicPrereqCount - 1) muncul berurutan satu per satu.
        // Setelah SEMUA pembangkit dasar selesai di pulau ini, barulah tombol, area rakitan,
        // dan model pembangkit lanjutan (basicPrereqCount .. count - 1) muncul!
        for (int i = 0; i < count; i++)
        {
            if (pads[i] == null) continue;
            if (i < basicPrereqCount - 1)
            {
                pads[i].nextPadsToReveal = new[] { pads[i + 1].gameObject };
            }
            else if (i == basicPrereqCount - 1)
            {
                List<GameObject> advancedPads = new List<GameObject>();
                for (int a = basicPrereqCount; a < count; a++)
                {
                    if (pads[a] != null) advancedPads.Add(pads[a].gameObject);
                }
                pads[i].nextPadsToReveal = advancedPads.ToArray();
            }
            else
            {
                pads[i].nextPadsToReveal = System.Array.Empty<GameObject>();
            }
        }

        // Hanya pad pertama yang aktif di awal stage (ApplySaveData akan memulihkan status jika memuat save)
        for (int i = 0; i < count; i++)
        {
            if (pads[i] == null) continue;
            pads[i].gameObject.SetActive(i == 0);
            pads[i].UpdatePadVisual();
        }
        // Sembunyikan pad berlebih jika ada
        for (int i = count; i < pads.Length; i++)
        {
            if (pads[i] != null) pads[i].gameObject.SetActive(false);
        }

        if (TycoonManager.Instance != null)
        {
            TycoonManager.Instance.totalBuildsTarget = count;
        }

        // Sebar EnergyOrbPickup rapi di plaza datar pulau aktif
        EnergyOrbPickup[] orbs = FindObjectsOfType<EnergyOrbPickup>(true);
        for (int i = 0; i < orbs.Length; i++)
        {
            if (orbs[i] == null) continue;
            float angle = (i / (float)Mathf.Max(1, orbs.Length)) * Mathf.PI * 2f;
            float radius = 4.2f + (i % 3) * 2.4f;
            Vector3 orbXZ = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            float orbY = SampleTerrainHeight(orbXZ, 0f);
            orbs[i].MoveTo(new Vector3(orbXZ.x, orbY + 1.25f, orbXZ.z));
        }

        // Spawn pemain di pulau aktif
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            float groundY = SampleTerrainHeight(spawnXZ, 0f);
            Vector3 finalPos = new Vector3(spawnXZ.x, groundY + 0.35f, spawnXZ.z);
            bool hasPendingLoad = GameProgressManager.Instance != null && GameProgressManager.Instance.HasPendingLoad;
            player.SetSpawnPoint(finalPos, Quaternion.Euler(0f, yaw, 0f), !hasPendingLoad);
        }

        if (TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null && count > 0)
        {
            TycoonManager.Instance.hudManager.SetObjectiveText(
                $"Langkah 1: Injak Tombol Hijau untuk membangun & merakit {specs[0].displayTitle} di {zoneLabel}!");
            TycoonManager.Instance.hudManager.ShowEducationToast(
                $"Selamat datang di {zoneLabel}! Mulai dengan merakit {specs[0].displayTitle}.");
        }
    }

    static void DisableCentralIslandWalls()
    {
        GameObject walls = GameObject.Find("Invisible_IslandWalls");
        if (walls != null) walls.SetActive(false);

        string[] wallNames = { "Wall_North", "Wall_South", "Wall_East", "Wall_West" };
        for (int i = 0; i < wallNames.Length; i++)
        {
            GameObject w = GameObject.Find(wallNames[i]);
            if (w != null) w.SetActive(false);
        }
    }

    static void EnsureCollectorsOnAllIslands()
    {
        EnergyCollectorPad[] existing = FindObjectsOfType<EnergyCollectorPad>(true);
        if (existing == null || existing.Length == 0) return;

        EnergyCollectorPad mainCollector = existing[0];
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i] != null && existing[i].syncSource == null)
            {
                mainCollector = existing[i];
                break;
            }
        }

        GameObject root = GameObject.Find(RootName);
        Transform parent = root != null ? root.transform : mainCollector.transform.parent;

        var targets = new (string name, Vector3 xz)[]
        {
            ("Collector_Zona2_BukitAngin", new Vector3(80f, 0f, 12f)),
            ("Collector_Zona3_SungaiHulu", new Vector3(-80f, 0f, 4f)),
            ("Collector_Zona4_Pesisir", new Vector3(0f, 0f, -82f)),
            ("Collector_Zona5_KawahVulkanik", new Vector3(0f, 0f, 84f))
        };

        for (int i = 0; i < targets.Length; i++)
        {
            Transform already = root != null ? root.transform.Find(targets[i].name) : null;
            if (already != null || GameObject.Find(targets[i].name) != null) continue;

            GameObject clone = Instantiate(mainCollector.gameObject, parent);
            clone.name = targets[i].name;
            float y = SampleTerrainHeight(targets[i].xz, 0f);
            clone.transform.position = new Vector3(targets[i].xz.x, y + 0.02f, targets[i].xz.z);
            EnergyCollectorPad pad = clone.GetComponent<EnergyCollectorPad>();
            if (pad != null) pad.syncSource = mainCollector;
        }
    }

    // ==================== FALLBACK RUNTIME (hanya jika scene belum di-bake) ====================

    static void EnsureThemedIslandsAtRuntime()
    {
        GameObject ocean = GameObject.Find("Ocean_Water")
            ?? GameObject.Find("Ocean")
            ?? GameObject.Find("WaterPlane")
            ?? GameObject.Find("Sea");
        if (ocean != null)
        {
            cachedOceanTransform = ocean.transform;
            Vector3 s = ocean.transform.localScale;
            ocean.transform.localScale = new Vector3(Mathf.Max(s.x, 200f), s.y, Mathf.Max(s.z, 200f));
        }

        if (GameObject.Find(RootName) != null) return;

        GameObject root = new GameObject(RootName);
        Terrain island1 = GameObject.Find("Island_Terrain")?.GetComponent<Terrain>();
        Material sharedMat = island1 != null ? island1.materialTemplate : null;

        CreateRuntimeIsland(root.transform, "Terrain_Zona2_BukitAngin", new Vector3(94f, 0f, 12f), 84f, 2, new Color(0.42f, 0.78f, 0.34f), sharedMat);
        CreateRuntimeIsland(root.transform, "Terrain_Zona3_SungaiHulu", new Vector3(-94f, 0f, 4f), 84f, 3, new Color(0.26f, 0.60f, 0.30f), sharedMat);
        CreateRuntimeIsland(root.transform, "Terrain_Zona4_Pesisir", new Vector3(0f, 0f, -96f), 86f, 4, new Color(0.92f, 0.83f, 0.58f), sharedMat);
        CreateRuntimeIsland(root.transform, "Terrain_Zona5_KawahVulkanik", new Vector3(0f, 0f, 98f), 92f, 5, new Color(0.24f, 0.22f, 0.24f), sharedMat);

        CreateRuntimeBridge(root.transform, "Bridge_Zona2", new Vector3(35.5f, 0.22f, 12f), new Vector3(59.5f, 0.22f, 12f), 5.4f, new Color(0.56f, 0.42f, 0.27f));
        CreateRuntimeBridge(root.transform, "Bridge_Zona3", new Vector3(-35.5f, 0.22f, 4f), new Vector3(-59.5f, 0.22f, 4f), 5.4f, new Color(0.46f, 0.33f, 0.20f));
        CreateRuntimeBridge(root.transform, "Bridge_Zona4", new Vector3(0f, 0.22f, -35.5f), new Vector3(0f, 0.22f, -59.5f), 5.6f, new Color(0.72f, 0.58f, 0.38f));
        CreateRuntimeBridge(root.transform, "Bridge_Zona5", new Vector3(0f, 0.22f, 35.5f), new Vector3(0f, 0.22f, 59.5f), 5.6f, new Color(0.28f, 0.29f, 0.33f));
    }

    static Terrain CreateRuntimeIsland(Transform parent, string name, Vector3 centerXZ, float size, int zoneId, Color groundColor, Material templateMat)
    {
        TerrainData data = new TerrainData();
        data.heightmapResolution = HeightRes;
        data.size = new Vector3(size, MaxHeight, size);

        float[,] h = new float[HeightRes, HeightRes];
        float radius = size * 0.44f;
        float beachW = 7.5f;
        for (int z = 0; z < HeightRes; z++)
        {
            float wz = ((float)z / (HeightRes - 1) - 0.5f) * size;
            for (int x = 0; x < HeightRes; x++)
            {
                float wx = ((float)x / (HeightRes - 1) - 0.5f) * size;
                float dist = Mathf.Sqrt(wx * wx + wz * wz);
                float worldY = 0f;
                if (dist <= radius)
                {
                    float outerMask = Mathf.Clamp01((dist - 19.5f) / 10f);
                    if (zoneId == 2)
                        worldY += Mathf.Exp(-((wx - 22f) * (wx - 22f) + (wz - 14f) * (wz - 14f)) / 180f) * 6.8f * outerMask;
                    else if (zoneId == 3)
                        worldY += (Mathf.Clamp01((wz - 19f) / 14f) * 6.8f + Mathf.Clamp01((-wx - 19f) / 12f) * 7.5f);
                    else if (zoneId == 5)
                        worldY += Mathf.Exp(-((wx) * (wx) + (wz - 34f) * (wz - 34f)) / 180f) * 13.0f * outerMask;
                }
                else
                {
                    float t = Mathf.Clamp01((dist - radius) / beachW);
                    worldY = Mathf.Lerp(0f, BaseY, t * t * (3f - 2f * t));
                }
                h[z, x] = Mathf.Clamp01((worldY - BaseY) / MaxHeight);
            }
        }
        data.SetHeights(0, 0, h);

        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGB24, false);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                tex.SetPixel(x, y, groundColor);
        tex.Apply();

        TerrainLayer layer = new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(12f, 12f) };
        data.terrainLayers = new[] { layer };

        GameObject go = Terrain.CreateTerrainGameObject(data);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(centerXZ.x - size * 0.5f, BaseY, centerXZ.z - size * 0.5f);
        Terrain terrain = go.GetComponent<Terrain>();
        if (templateMat != null) terrain.materialTemplate = templateMat;
        return terrain;
    }

    static void CreateRuntimeBridge(Transform parent, string name, Vector3 start, Vector3 end, float width, Color color)
    {
        GameObject bridge = new GameObject(name);
        bridge.transform.SetParent(parent, false);
        bridge.transform.position = (start + end) * 0.5f;
        bridge.transform.rotation = Quaternion.LookRotation((end - start).normalized, Vector3.up);

        GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
        deck.transform.SetParent(bridge.transform, false);
        deck.transform.localScale = new Vector3(width, 0.35f, Vector3.Distance(start, end) + 4.5f);
        Shader sh = Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        if (sh != null)
        {
            Material m = new Material(sh) { color = color };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.2f);
            deck.GetComponent<MeshRenderer>().material = m;
        }
    }
}
