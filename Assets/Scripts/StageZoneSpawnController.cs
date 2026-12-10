using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mengelola 5 pulau bertema (Zona 1–5) saat runtime:
/// - Menyediakan helper multi-terrain <see cref="SampleTerrainHeight"/> agar objek di Zona 1–5
///   selalu menapak tepat di atas terrain masing-masing (tidak pernah tenggelam ke y = -6 atau mengambang di atap).
/// - Menggunakan 4 pulau bertema yang sudah di-bake pada scene (<c>ThemedZoneIslands_Root</c>) atau membangun fallback aman jika belum ada.
/// - Menonaktifkan tembok batas Pulau 1 agar 4 jembatan antar pulau selalu dapat dilintasi bebas.
/// - Memasang Collector tersinkronisasi di setiap pulau serta memindahkan spawn, BuyPad, BuildSite, dan EnergyOrb
///   rapi di dalam plaza datar (radius &lt;= 18m) saat pemain memilih Stage 2–5.
/// </summary>
public class StageZoneSpawnController : MonoBehaviour
{
    private const string RootName = "ThemedZoneIslands_Root";
    private const float BaseY = -6f;
    private const float MaxHeight = 24f;
    private const int HeightRes = 65;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindObjectOfType<StageZoneSpawnController>() != null) return;
        GameObject host = new GameObject("StageZoneSpawnController");
        DontDestroyOnLoad(host);
        host.AddComponent<StageZoneSpawnController>();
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

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(SetupCurrentSceneRoutine());
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(SetupCurrentSceneRoutine());
    }

    IEnumerator SetupCurrentSceneRoutine()
    {
        yield return null;
        yield return null;

        if (FindObjectOfType<TycoonManager>() == null) yield break;

        EnsureThemedIslandsAtRuntime();
        DisableCentralIslandWalls();
        RelocateZoneSitesAtRuntime();
        EnsureCollectorsOnAllIslands();

        int stageIdx = GameProgressManager.Instance != null ? GameProgressManager.Instance.ActiveStageIndex : 0;
        if (stageIdx <= 0) yield break; // Stage 1 tetap memakai layout asli Desa Pusat

        PlayerController player = FindObjectOfType<PlayerController>();
        if (player == null) yield break;

        Vector3 islandCenter;
        Vector3 spawnXZ;
        float yaw;
        string zoneLabel;

        switch (stageIdx)
        {
            case 1: // Zona 2: Bukit Angin
                islandCenter = new Vector3(94f, 0f, 12f);
                spawnXZ = new Vector3(70f, 0f, 12f);
                yaw = 90f;
                zoneLabel = "Zona 2: Bukit Angin";
                break;
            case 2: // Zona 3: Sungai Hulu
                islandCenter = new Vector3(-94f, 0f, 4f);
                spawnXZ = new Vector3(-70f, 0f, 4f);
                yaw = -90f;
                zoneLabel = "Zona 3: Sungai Hulu";
                break;
            case 3: // Zona 4: Pesisir
                islandCenter = new Vector3(0f, 0f, -96f);
                spawnXZ = new Vector3(0f, 0f, -72f);
                yaw = 180f;
                zoneLabel = "Zona 4: Pesisir";
                break;
            default: // Zona 5: Kawah Vulkanik
                islandCenter = new Vector3(0f, 0f, 98f);
                spawnXZ = new Vector3(0f, 0f, 74f);
                yaw = 0f;
                zoneLabel = "Zona 5: Kawah Vulkanik";
                break;
        }

        RelocatePlayableStageToIsland(islandCenter, stageIdx);

        float groundY = SampleTerrainHeight(spawnXZ, 0f);
        Vector3 finalPos = new Vector3(spawnXZ.x, groundY + 0.35f, spawnXZ.z);
        bool loadedFromSave = TycoonManager.Instance != null && TycoonManager.Instance.LoadedFromSave;
        player.SetSpawnPoint(finalPos, Quaternion.Euler(0f, yaw, 0f), !loadedFromSave);

        if (TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null)
        {
            TycoonManager.Instance.hudManager.ShowEducationToast(
                $"Selamat datang di {zoneLabel}! Seluruh tombol pembangkit, Build Site, dan Orb tersedia di pulau ini.");
        }
    }

    static void RelocateZoneSitesAtRuntime()
    {
        foreach (PilotSiteController p in FindObjectsOfType<PilotSiteController>(true))
        {
            if (p == null) continue;
            string id = (p.techNodeId ?? "").ToLowerInvariant();
            Vector3 targetXZ;
            if (id.Contains("perovskite") || id.Contains("tandem") || p.requiredZoneId == 1)
                targetXZ = new Vector3(7f, 0f, 3f);
            else if (id.Contains("awe") || id.Contains("kite") || p.requiredZoneId == 2)
                targetXZ = new Vector3(113f, 0f, 12f);
            else if (id.Contains("gelombang") || id.Contains("wave"))
                targetXZ = new Vector3(-18f, 0f, -108f);
            else if (id.Contains("osmotik") || id.Contains("osmotic"))
                targetXZ = new Vector3(18f, 0f, -108f);
            else if (id.Contains("egs") || p.requiredZoneId == 5)
                targetXZ = new Vector3(18f, 0f, 108f);
            else
                continue;

            Vector3 snapped = new Vector3(targetXZ.x, SampleTerrainHeight(targetXZ, 0f), targetXZ.z);
            p.transform.position = snapped;
            Transform content = p.transform.Find("PilotContent");
            if (content != null) content.position = snapped;
        }

        Zone5GeothermalSite geo = FindObjectOfType<Zone5GeothermalSite>(true);
        if (geo != null)
        {
            Vector3 geoXZ = new Vector3(-18f, 0f, 108f);
            Vector3 snapped = new Vector3(geoXZ.x, SampleTerrainHeight(geoXZ, 0f), geoXZ.z);
            geo.transform.position = snapped;
            Transform content = geo.transform.Find("Tapak Kawah Vulkanik");
            if (content != null) content.position = snapped;
        }

        foreach (EndgameResearchSite r in FindObjectsOfType<EndgameResearchSite>(true))
        {
            if (r == null) continue;
            Vector3 snapped;
            if (r.kind == EndgameSiteKind.Otec)
            {
                snapped = new Vector3(0f, 0.45f, -126f);
            }
            else if (r.kind == EndgameSiteKind.Sbsp)
            {
                Vector3 xz = new Vector3(-16f, 0f, 116f);
                snapped = new Vector3(xz.x, SampleTerrainHeight(xz, 0f), xz.z);
            }
            else if (r.kind == EndgameSiteKind.Fusi)
            {
                Vector3 xz = new Vector3(16f, 0f, 116f);
                snapped = new Vector3(xz.x, SampleTerrainHeight(xz, 0f), xz.z);
            }
            else continue;

            r.transform.position = snapped;
            Transform content = r.transform.Find("Tapak Riset");
            if (content != null) content.position = snapped;
        }
    }

    static void PreserveCompletedIsland1Visuals(TycoonBuyPad[] pads)
    {
        // Hanya tampilkan pembangkit Pulau 1 yang memang sudah dituntaskan (Stage 1 selesai) agar tidak palsu!
        bool stage1Done = GameProgressManager.Instance != null
            && GameProgressManager.Instance.Profile != null
            && GameProgressManager.Instance.Profile.stages != null
            && GameProgressManager.Instance.Profile.stages.Count > 0
            && GameProgressManager.Instance.Profile.stages[0].completed;
        if (!stage1Done) return;

        if (GameObject.Find("Island1_CompletedVisuals") != null) return;
        GameObject holder = new GameObject("Island1_CompletedVisuals");

        for (int i = 0; i < pads.Length; i++)
        {
            TycoonBuyPad pad = pads[i];
            if (pad == null || pad.objectToUnlock == null) continue;

            GameObject visualClone = Instantiate(pad.objectToUnlock, pad.objectToUnlock.transform.position, pad.objectToUnlock.transform.rotation, holder.transform);
            visualClone.name = pad.objectToUnlock.name + "_Island1Active";

            foreach (PowerPlantController ppc in visualClone.GetComponentsInChildren<PowerPlantController>(true))
                Destroy(ppc);

            visualClone.SetActive(true);

            if (pad.smokeToDisable != null)
            {
                for (int s = 0; s < pad.smokeToDisable.Length; s++)
                {
                    if (pad.smokeToDisable[s] != null)
                        pad.smokeToDisable[s].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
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

    static GeneratorRecipe FindRecipeInScene(params string[] keywords)
    {
        List<GeneratorRecipe> all = new List<GeneratorRecipe>();
        foreach (var p in FindObjectsOfType<PilotSiteController>(true)) if (p != null && p.recipe != null) all.Add(p.recipe);
        foreach (var r in FindObjectsOfType<EndgameResearchSite>(true)) if (r != null && r.recipe != null) all.Add(r.recipe);
        foreach (var g in FindObjectsOfType<Zone5GeothermalSite>(true)) if (g != null && g.recipe != null) all.Add(g.recipe);
        foreach (var b in FindObjectsOfType<TycoonBuyPad>(true)) if (b != null && b.assemblyRecipe != null) all.Add(b.assemblyRecipe);

        for (int i = 0; i < all.Count; i++)
        {
            string id = ((all[i].recipeId ?? "") + " " + (all[i].displayName ?? "")).ToLowerInvariant();
            for (int k = 0; k < keywords.Length; k++)
            {
                if (id.Contains(keywords[k])) return all[i];
            }
        }
        return null;
    }

    static void ApplyThemedZoneToPads(TycoonBuyPad[] pads, int stageIdx)
    {
        string[] titles;
        EnergyType[] types;
        GeneratorRecipe[] recipes = new GeneratorRecipe[5];

        if (stageIdx == 1) // Zona 2: Bukit Angin
        {
            titles = new[] { "PLTB Turbin Angin Bukit", "AWE Layang-Layang Angin", "PLTB Turbin Puncak", "Gardu Distribusi Angin", "Pusat Grid Bukit Angin" };
            types = new[] { EnergyType.Wind, EnergyType.Airborne, EnergyType.Wind, EnergyType.General, EnergyType.General };
            recipes[0] = FindRecipeInScene("pltb", "angin");
            recipes[1] = FindRecipeInScene("awe", "kite", "layang");
            recipes[2] = recipes[0];
        }
        else if (stageIdx == 2) // Zona 3: Sungai Hulu
        {
            titles = new[] { "PLTMH Mikrohidro Hulu", "Turbin Air Lembah", "Pipa Pesat & Bendungan", "Gardu Hidro Pintar", "Pusat Grid Sungai Hulu" };
            types = new[] { EnergyType.Hydro, EnergyType.Hydro, EnergyType.Hydro, EnergyType.General, EnergyType.General };
            recipes[0] = FindRecipeInScene("pltmh", "mikrohidro", "hidro");
            recipes[1] = recipes[0];
            recipes[2] = recipes[0];
        }
        else if (stageIdx == 3) // Zona 4: Pesisir
        {
            titles = new[] { "PLT Gelombang Laut", "Pembangkit Osmotik (RED)", "OTEC Energi Suhu Laut", "Gardu Pesisir Pintar", "Pusat Grid Maritim" };
            types = new[] { EnergyType.Wave, EnergyType.Osmotic, EnergyType.Ocean, EnergyType.General, EnergyType.General };
            recipes[0] = FindRecipeInScene("gelombang", "wave");
            recipes[1] = FindRecipeInScene("osmotik", "osmotic", "blue");
            recipes[2] = FindRecipeInScene("otec", "ocean");
        }
        else // Zona 5: Kawah Vulkanik
        {
            titles = new[] { "PLTP Panas Bumi Kawah", "EGS Geothermal Lanjutan", "Surya Luar Angkasa (SBSP)", "Reaktor Fusi / SMR", "Pusat Energi Masa Depan" };
            types = new[] { EnergyType.Geothermal, EnergyType.Geothermal, EnergyType.Future, EnergyType.Future, EnergyType.Future };
            recipes[0] = FindRecipeInScene("pltp", "konvensional");
            recipes[1] = FindRecipeInScene("egs");
            recipes[2] = FindRecipeInScene("sbsp", "orbital");
            recipes[3] = FindRecipeInScene("fusi", "smr");
        }

        // Tukar visual objectToUnlock agar pembangkit pertama di Bukit Angin = Turbin Angin, di Sungai Hulu = Mikrohidro
        if (pads.Length >= 3)
        {
            if (stageIdx == 1 && pads[0].objectToUnlock != null && pads[1].objectToUnlock != null)
            {
                GameObject tmp = pads[0].objectToUnlock;
                pads[0].objectToUnlock = pads[1].objectToUnlock;
                pads[1].objectToUnlock = tmp;
            }
            else if (stageIdx == 2 && pads[0].objectToUnlock != null && pads[2].objectToUnlock != null)
            {
                GameObject tmp = pads[0].objectToUnlock;
                pads[0].objectToUnlock = pads[2].objectToUnlock;
                pads[2].objectToUnlock = tmp;
            }
        }

        for (int i = 0; i < pads.Length && i < 5; i++)
        {
            TycoonBuyPad pad = pads[i];
            if (pad == null) continue;
            pad.buildTitle = titles[i];
            pad.energyType = types[i];
            if (recipes[i] != null) pad.assemblyRecipe = Instantiate(recipes[i]);
            if (i == 0 && pad.cost > 80) pad.cost = 80;
            // Lepaskan referensi lampu/asap Pulau 1 agar pembelian di Stage 2-5 tidak memengaruhi Pulau 1
            pad.villageLightsToTurnOn = System.Array.Empty<Light>();
            pad.smokeToDisable = System.Array.Empty<ParticleSystem>();
            pad.UpdatePadVisual();
        }
    }

    static void RelocatePlayableStageToIsland(Vector3 center, int stageIdx)
    {
        // 5 pasang posisi (pad + buildAnchor) semuanya berada aman di dalam plaza datar radius <= 16.5m (y = 0)!
        Vector3[] padOffsets =
        {
            new Vector3(6.5f, 0f, 6.5f),
            new Vector3(6.5f, 0f, -6.5f),
            new Vector3(-5.5f, 0f, 7.5f),
            new Vector3(-5.5f, 0f, -7.5f),
            new Vector3(-9.5f, 0f, 0f)
        };
        Vector3[] buildOffsets =
        {
            new Vector3(11.0f, 0f, 10.5f),
            new Vector3(11.0f, 0f, -10.5f),
            new Vector3(-10.0f, 0f, 12.0f),
            new Vector3(-10.0f, 0f, -12.0f),
            new Vector3(-14.5f, 0f, 0f)
        };

        TycoonBuyPad[] pads = FindObjectsOfType<TycoonBuyPad>(true);
        System.Array.Sort(pads, (a, b) => a.cost.CompareTo(b.cost));

        PreserveCompletedIsland1Visuals(pads);
        ApplyThemedZoneToPads(pads, stageIdx);

        GameObject oldAnchors = GameObject.Find("ActiveStage_BuildAnchors");
        if (oldAnchors != null) Destroy(oldAnchors);
        GameObject anchorHolder = new GameObject("ActiveStage_BuildAnchors");

        for (int i = 0; i < pads.Length; i++)
        {
            TycoonBuyPad pad = pads[i];
            if (pad == null) continue;

            Vector3 targetPadXZ = center + padOffsets[i % padOffsets.Length];
            float padY = SampleTerrainHeight(targetPadXZ, 0f);
            pad.transform.position = new Vector3(targetPadXZ.x, padY + 0.02f, targetPadXZ.z);

            Vector3 buildXZ = center + buildOffsets[i % buildOffsets.Length];
            float buildY = SampleTerrainHeight(buildXZ, 0f);
            Vector3 buildPos = new Vector3(buildXZ.x, buildY, buildXZ.z);

            GameObject anchorGo = new GameObject($"StageAnchor_{i}");
            anchorGo.transform.SetParent(anchorHolder.transform, false);
            anchorGo.transform.position = buildPos;
            pad.buildSiteAnchor = anchorGo.transform;

            if (pad.objectToUnlock != null)
            {
                pad.objectToUnlock.transform.position = buildPos;
            }
        }

        // Pindahkan BuildSite yang mungkin sudah terlanjur spawn di Pulau 1 ke anchor pulau aktif
        foreach (BuildSiteController site in FindObjectsOfType<BuildSiteController>(true))
        {
            if (site == null) continue;
            if (site.buyPadOwner != null && site.buyPadOwner.buildSiteAnchor != null)
            {
                Vector3 delta = site.buyPadOwner.buildSiteAnchor.position - site.transform.position;
                if (delta.sqrMagnitude > 4f)
                {
                    site.transform.position = site.buyPadOwner.buildSiteAnchor.position;
                    foreach (AssemblyComponentItem item in FindObjectsOfType<AssemblyComponentItem>(true))
                    {
                        if (item != null && item.ownerSite == site && !item.IsInstalled && !item.IsCarried)
                        {
                            Vector3 p = item.transform.position + delta;
                            p.y = SampleTerrainHeight(p, 0f) + 0.08f;
                            item.transform.position = p;
                        }
                    }
                }
            }
        }

        // Sebar EnergyOrbPickup rapi di plaza datar pulau aktif
        EnergyOrbPickup[] orbs = FindObjectsOfType<EnergyOrbPickup>(true);
        for (int i = 0; i < orbs.Length; i++)
        {
            if (orbs[i] == null) continue;
            float angle = (i / (float)Mathf.Max(1, orbs.Length)) * Mathf.PI * 2f;
            float radius = 4.5f + (i % 3) * 3.0f;
            Vector3 orbXZ = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            float orbY = SampleTerrainHeight(orbXZ, 0f);
            orbs[i].MoveTo(new Vector3(orbXZ.x, orbY + 1.25f, orbXZ.z));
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
            ("Collector_Zona2_BukitAngin", new Vector3(77f, 0f, 12f)),
            ("Collector_Zona3_SungaiHulu", new Vector3(-77f, 0f, 4f)),
            ("Collector_Zona4_Pesisir", new Vector3(0f, 0f, -79f)),
            ("Collector_Zona5_KawahVulkanik", new Vector3(0f, 0f, 81f))
        };

        for (int i = 0; i < targets.Length; i++)
        {
            if (GameObject.Find(targets[i].name) != null) continue;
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
