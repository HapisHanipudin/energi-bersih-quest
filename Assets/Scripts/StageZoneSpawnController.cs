using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mengelola 5 pulau bertema (Zona 1–5):
/// - Membangun 4 pulau bertema (Bukit Angin, Sungai Hulu, Pesisir, Kawah Vulkanik) dengan plaza tengah datar (y=0)
///   agar rumah, pohon, tombol, dan pembangkit tidak pernah mengambang di lereng miring.
/// - Mengkloning aset ASLI utuh dari Desa Pusat (Rumah, Pohon lengkap batang+daun, Lampu Jalan, Batu, Tombol Biru Collector).
/// - Memindahkan spawn karakter, seluruh TycoonBuyPad + BuildSiteAnchor + pembangkit bertema, dan EnergyOrb ke pulau level aktif,
///   sambil tetap mempertahankan pembangkit Level 1 yang sudah selesai tetap aktif & berputar di Pulau 1!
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
        if (stageIdx <= 0) yield break; // Level 1 tetap memakai layout asli Desa Pusat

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
                spawnXZ = new Vector3(74f, 0f, 12f);
                yaw = 90f;
                zoneLabel = "Zona 2: Bukit Angin";
                break;
            case 2: // Zona 3: Sungai Hulu
                islandCenter = new Vector3(-94f, 0f, 4f);
                spawnXZ = new Vector3(-74f, 0f, 4f);
                yaw = -90f;
                zoneLabel = "Zona 3: Sungai Hulu";
                break;
            case 3: // Zona 4: Pesisir
                islandCenter = new Vector3(0f, 0f, -96f);
                spawnXZ = new Vector3(0f, 0f, -76f);
                yaw = 180f;
                zoneLabel = "Zona 4: Pesisir";
                break;
            default: // Zona 5: Kawah Vulkanik
                islandCenter = new Vector3(0f, 0f, 98f);
                spawnXZ = new Vector3(0f, 0f, 78f);
                yaw = 0f;
                zoneLabel = "Zona 5: Kawah Vulkanik";
                break;
        }

        // Pindahkan seluruh BuyPad + BuildSiteAnchor + pembangkit bertema + EnergyOrb ke plaza datar pulau level aktif!
        RelocatePlayableStageToIsland(islandCenter, stageIdx);

        float groundY = SampleHighestGroundY(spawnXZ);
        Vector3 finalPos = new Vector3(spawnXZ.x, groundY + 0.35f, spawnXZ.z);
        player.SetSpawnPoint(finalPos, Quaternion.Euler(0f, yaw, 0f), true);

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
                targetXZ = new Vector3(14f, 0f, -14f); // Zona 1: Desa Pusat
            else if (id.Contains("awe") || id.Contains("kite") || p.requiredZoneId == 2)
                targetXZ = new Vector3(106f, 0f, 18f); // Zona 2: Bukit Angin
            else if (id.Contains("gelombang") || id.Contains("wave"))
                targetXZ = new Vector3(-16f, 0f, -104f); // Zona 4: Pesisir
            else if (id.Contains("osmotik") || id.Contains("osmotic"))
                targetXZ = new Vector3(16f, 0f, -104f); // Zona 4: Pesisir
            else if (id.Contains("egs") || p.requiredZoneId == 5)
                targetXZ = new Vector3(16f, 0f, 108f); // Zona 5: Kawah Vulkanik
            else
                continue;

            p.transform.position = new Vector3(targetXZ.x, SampleHighestGroundY(targetXZ), targetXZ.z);
        }

        Zone5GeothermalSite geo = FindObjectOfType<Zone5GeothermalSite>(true);
        if (geo != null)
        {
            Vector3 geoXZ = new Vector3(-16f, 0f, 108f);
            geo.transform.position = new Vector3(geoXZ.x, SampleHighestGroundY(geoXZ), geoXZ.z);
        }

        foreach (EndgameResearchSite r in FindObjectsOfType<EndgameResearchSite>(true))
        {
            if (r == null) continue;
            if (r.kind == EndgameSiteKind.Otec)
                r.transform.position = new Vector3(0f, 0.55f, -124f);
            else if (r.kind == EndgameSiteKind.Sbsp)
            {
                Vector3 xz = new Vector3(-16f, 0f, 118f);
                r.transform.position = new Vector3(xz.x, SampleHighestGroundY(xz), xz.z);
            }
            else if (r.kind == EndgameSiteKind.Fusi)
            {
                Vector3 xz = new Vector3(16f, 0f, 118f);
                r.transform.position = new Vector3(xz.x, SampleHighestGroundY(xz), xz.z);
            }
        }
    }

    static void PreserveCompletedIsland1Visuals(TycoonBuyPad[] pads)
    {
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

        for (int i = 0; i < pads.Length && i < 5; i++)
        {
            TycoonBuyPad pad = pads[i];
            if (pad == null) continue;
            pad.buildTitle = titles[i];
            pad.energyType = types[i];
            if (recipes[i] != null) pad.assemblyRecipe = recipes[i];
            if (i == 0 && pad.cost > 90) pad.cost = 80;
            pad.UpdatePadVisual();
        }
    }

    static void RelocatePlayableStageToIsland(Vector3 center, int stageIdx)
    {
        // 5 posisi 100% datar di dalam plaza tengah pulau (radius <= 16m, worldY = 0) agar tidak mengambang!
        Vector3[] padOffsets =
        {
            new Vector3(9f, 0f, 8f),
            new Vector3(9f, 0f, -8f),
            new Vector3(-7f, 0f, 10f),
            new Vector3(-7f, 0f, -10f),
            new Vector3(-14f, 0f, 0f)
        };

        TycoonBuyPad[] pads = FindObjectsOfType<TycoonBuyPad>(true);
        System.Array.Sort(pads, (a, b) => a.cost.CompareTo(b.cost));

        PreserveCompletedIsland1Visuals(pads);
        ApplyThemedZoneToPads(pads, stageIdx);

        GameObject anchorHolder = new GameObject("ActiveStage_BuildAnchors");

        for (int i = 0; i < pads.Length; i++)
        {
            TycoonBuyPad pad = pads[i];
            if (pad == null) continue;

            Vector3 offset = padOffsets[i % padOffsets.Length];
            Vector3 targetPadXZ = center + offset;
            float padY = SampleHighestGroundY(targetPadXZ);
            Vector3 newPadPos = new Vector3(targetPadXZ.x, padY + 0.02f, targetPadXZ.z);
            pad.transform.position = newPadPos;

            // Buat BuildSiteAnchor baru tepat di samping tombol di pulau ini (100% tidak pernah spawn di Pulau 1!)
            Vector3 dirOut = offset.sqrMagnitude > 0.1f ? offset.normalized : Vector3.forward;
            Vector3 buildXZ = targetPadXZ + dirOut * 4.5f;
            float buildY = SampleHighestGroundY(buildXZ);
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

        // Jika sudah ada BuildSite yang terlanjur spawn di Pulau 1 (mis. dari save/frame awal), pindahkan ke anchor pulau aktif!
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
                        if (item != null && !item.IsInstalled && !item.IsCarried)
                        {
                            item.transform.position += delta;
                        }
                    }
                }
            }
        }

        // Pindahkan EnergyOrbPickup tepat di plaza datar pulau aktif
        EnergyOrbPickup[] orbs = FindObjectsOfType<EnergyOrbPickup>(true);
        for (int i = 0; i < orbs.Length; i++)
        {
            if (orbs[i] == null) continue;
            float angle = (i / (float)Mathf.Max(1, orbs.Length)) * Mathf.PI * 2f;
            float radius = 5.5f + (i % 3) * 3.8f;
            Vector3 orbXZ = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            float orbY = SampleHighestGroundY(orbXZ);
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

        // Letakkan tepat di plaza datar dekat pintu masuk tiap pulau (y = 0 datar)
        var targets = new (string name, Vector3 xz)[]
        {
            ("Collector_Zona2_BukitAngin", new Vector3(84f, 0f, 12f)),
            ("Collector_Zona3_SungaiHulu", new Vector3(-84f, 0f, 10f)),
            ("Collector_Zona4_Pesisir", new Vector3(0f, 0f, -86f)),
            ("Collector_Zona5_KawahVulkanik", new Vector3(0f, 0f, 88f))
        };

        for (int i = 0; i < targets.Length; i++)
        {
            if (GameObject.Find(targets[i].name) != null) continue;
            GameObject clone = Instantiate(mainCollector.gameObject, parent);
            clone.name = targets[i].name;
            float y = SampleHighestGroundY(targets[i].xz);
            clone.transform.position = new Vector3(targets[i].xz.x, y + 0.02f, targets[i].xz.z);
            EnergyCollectorPad pad = clone.GetComponent<EnergyCollectorPad>();
            if (pad != null) pad.syncSource = mainCollector;
        }
    }

    static float SampleHighestGroundY(Vector3 xz)
    {
        if (Physics.Raycast(new Vector3(xz.x, 40f, xz.z), Vector3.down, out RaycastHit hit, 80f))
            return hit.point.y;
        return 0.0f;
    }

    // ==================== Kloning Aset Utuh dari Desa Pusat ====================

    static GameObject FindFullAssetInVillage(bool isTree, params string[] keywords)
    {
        GameObject[] all = FindObjectsOfType<GameObject>(false);
        for (int i = 0; i < all.Length; i++)
        {
            GameObject go = all[i];
            if (go == null) continue;
            if (go.transform.position.sqrMagnitude > 2200f) continue;
            if (go.GetComponentInParent<TycoonBuyPad>() != null) continue;
            if (go.transform.parent != null && go.transform.parent.name == RootName) continue;

            string n = go.name.ToLowerInvariant();
            // Hindari sub-mesh parsial (seperti daun saja atau tembok saja)
            if (n.Contains("leaf") || n.Contains("foliage") || n.Contains("crown") || n.Contains("wall") || n.Contains("roof") || n.Contains("bulb"))
                continue;

            bool matched = false;
            for (int k = 0; k < keywords.Length; k++)
            {
                if (n.Contains(keywords[k])) { matched = true; break; }
            }
            if (!matched) continue;

            // Naik ke root objek aset jika ini masih child dari objek pohon/rumah/lampu
            Transform candidate = go.transform;
            while (candidate.parent != null)
            {
                string pn = candidate.parent.name.ToLowerInvariant();
                if (pn.Contains("village_zone") || pn.Contains("environment") || pn.Contains("structures") || pn.Contains("props"))
                    break;
                if (pn.Contains("tree") || pn.Contains("oak") || pn.Contains("house") || pn.Contains("lamp"))
                    candidate = candidate.parent;
                else
                    break;
            }

            Renderer[] renderers = candidate.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) continue;
            if (isTree && renderers.Length < 1) continue;
            return candidate.gameObject;
        }
        return null;
    }

    static void CloneVillageAsset(GameObject template, Transform parent, Terrain terrain, Vector3 xz, float rotY,
        float scaleMul = 1f, float sinkOffset = 0.05f, bool addFoundationPlinth = false)
    {
        if (template == null) return;
        GameObject clone = Instantiate(template, parent);
        float y = terrain != null ? terrain.SampleHeight(xz) + terrain.transform.position.y : SampleHighestGroundY(xz);
        clone.transform.SetPositionAndRotation(new Vector3(xz.x, y - sinkOffset, xz.z), Quaternion.Euler(0f, rotY, 0f));
        clone.transform.localScale = template.transform.lossyScale * scaleMul;

        // Tambahkan pondasi tanah/batu di bawah rumah agar tidak pernah terlihat mengambang di tepi lereng!
        if (addFoundationPlinth)
        {
            GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plinth.name = "HouseFoundation";
            plinth.transform.SetParent(parent, false);
            plinth.transform.SetPositionAndRotation(new Vector3(xz.x, y - 0.65f, xz.z), Quaternion.Euler(0f, rotY, 0f));
            plinth.transform.localScale = new Vector3(5.6f, 1.35f, 5.2f);
            plinth.GetComponent<MeshRenderer>().material = MakeRuntimeMat(new Color(0.42f, 0.40f, 0.36f));
        }
    }

    static void EnsureThemedIslandsAtRuntime()
    {
        if (GameObject.Find(RootName) != null) return;

        GameObject root = new GameObject(RootName);

        GameObject ocean = GameObject.Find("Ocean") ?? GameObject.Find("WaterPlane") ?? GameObject.Find("Sea");
        if (ocean != null)
        {
            Vector3 s = ocean.transform.localScale;
            ocean.transform.localScale = new Vector3(Mathf.Max(s.x, 460f), s.y, Mathf.Max(s.z, 460f));
        }

        Terrain z2 = CreateRuntimeIsland(root.transform, "Terrain_Zona2_BukitAngin", new Vector3(94f, 0f, 12f), 84f, 2, new Color(0.42f, 0.78f, 0.34f));
        Terrain z3 = CreateRuntimeIsland(root.transform, "Terrain_Zona3_SungaiHulu", new Vector3(-94f, 0f, 4f), 84f, 3, new Color(0.22f, 0.56f, 0.27f));
        Terrain z4 = CreateRuntimeIsland(root.transform, "Terrain_Zona4_Pesisir", new Vector3(0f, 0f, -96f), 86f, 4, new Color(0.92f, 0.83f, 0.58f));
        Terrain z5 = CreateRuntimeIsland(root.transform, "Terrain_Zona5_KawahVulkanik", new Vector3(0f, 0f, 98f), 92f, 5, new Color(0.24f, 0.22f, 0.24f));

        CreateRuntimeBridge(root.transform, "Bridge_Zona2", new Vector3(36f, 0.35f, 12f), new Vector3(62f, 0.35f, 12f), 5.4f, new Color(0.56f, 0.42f, 0.27f));
        CreateRuntimeBridge(root.transform, "Bridge_Zona3", new Vector3(-36f, 0.35f, 4f), new Vector3(-62f, 0.35f, 4f), 5.4f, new Color(0.46f, 0.33f, 0.20f));
        CreateRuntimeBridge(root.transform, "Bridge_Zona4", new Vector3(0f, 0.35f, -36f), new Vector3(0f, 0.35f, -62f), 5.6f, new Color(0.72f, 0.58f, 0.38f));
        CreateRuntimeBridge(root.transform, "Bridge_Zona5", new Vector3(0f, 0.35f, 36f), new Vector3(0f, 0.35f, 62f), 5.6f, new Color(0.28f, 0.29f, 0.33f));

        PopulateFromVillageAssets(root.transform, z2, z3, z4, z5);
    }

    static void PopulateFromVillageAssets(Transform root, Terrain z2, Terrain z3, Terrain z4, Terrain z5)
    {
        GameObject houseTpl = FindFullAssetInVillage(false, "villagehouse", "house", "rumah");
        GameObject treeTpl = FindFullAssetInVillage(true, "oak 01", "tree_a", "tree_b", "stylized", "tree");
        GameObject lampTpl = FindFullAssetInVillage(false, "streetlamp", "lamp");
        GameObject rockTpl = FindFullAssetInVillage(false, "rock");

        // --- Zona 2: Bukit Angin (plaza datar + bukit di sisi timur) ---
        CreatePathStrip(root, new Vector3(84f, 0.04f, 12f), new Vector3(30f, 0.06f, 4.2f), new Color(0.62f, 0.56f, 0.44f));
        CloneVillageAsset(houseTpl, root, z2, new Vector3(76f, 0f, -2f), 25f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z2, new Vector3(86f, 0f, -8f), 10f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z2, new Vector3(76f, 0f, 24f), 155f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z2, new Vector3(96f, 0f, 26f), 175f, 1f, 0.1f, true);
        CloneVillageAsset(lampTpl, root, z2, new Vector3(70f, 0f, 9f), 0f, 1f, 0.05f);
        CloneVillageAsset(lampTpl, root, z2, new Vector3(82f, 0f, 15f), 0f, 1f, 0.05f);
        CloneVillageAsset(lampTpl, root, z2, new Vector3(94f, 0f, 9f), 0f, 1f, 0.05f);
        Vector3[] z2Trees = {
            new Vector3(70f, 0f, 24f), new Vector3(72f, 0f, -10f), new Vector3(92f, 0f, -14f),
            new Vector3(108f, 0f, -6f), new Vector3(114f, 0f, 14f), new Vector3(106f, 0f, 28f),
            new Vector3(88f, 0f, 30f), new Vector3(102f, 0f, 4f), new Vector3(110f, 0f, 22f),
            new Vector3(82f, 0f, -16f)
        };
        for (int i = 0; i < z2Trees.Length; i++) CloneVillageAsset(treeTpl, root, z2, z2Trees[i], i * 47f, 1f, 0.25f);
        CloneVillageAsset(rockTpl, root, z2, new Vector3(110f, 0f, 22f), 30f, 1.3f, 0.2f);

        // --- Zona 3: Sungai Hulu (plaza datar + sungai + air terjun + rumah + banyak pohon & lampu) ---
        CreatePathStrip(root, new Vector3(-84f, 0.04f, 10f), new Vector3(28f, 0.06f, 4.0f), new Color(0.58f, 0.52f, 0.40f));

        GameObject river = GameObject.CreatePrimitive(PrimitiveType.Cube);
        river.transform.SetParent(root, false);
        river.transform.position = new Vector3(-94f, -0.35f, 4f);
        river.transform.localScale = new Vector3(64f, 0.16f, 6.2f);
        Destroy(river.GetComponent<Collider>());
        river.GetComponent<MeshRenderer>().material = MakeRuntimeMat(new Color(0.14f, 0.64f, 0.82f));

        GameObject wf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wf.transform.SetParent(root, false);
        wf.transform.position = new Vector3(-122f, 3.2f, 4f);
        wf.transform.localScale = new Vector3(1.6f, 7.2f, 5.5f);
        Destroy(wf.GetComponent<Collider>());
        wf.GetComponent<MeshRenderer>().material = MakeRuntimeMat(new Color(0.62f, 0.90f, 1.0f));

        CreateRuntimeBridge(root, "Bridge_Lembah", new Vector3(-84f, 0.35f, -1f), new Vector3(-84f, 0.35f, 9f), 4.0f, new Color(0.52f, 0.36f, 0.22f));
        CloneVillageAsset(houseTpl, root, z3, new Vector3(-76f, 0f, 16f), 175f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z3, new Vector3(-96f, 0f, 18f), 165f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z3, new Vector3(-78f, 0f, -10f), 10f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z3, new Vector3(-98f, 0f, -12f), 5f, 1f, 0.1f, true);
        CloneVillageAsset(lampTpl, root, z3, new Vector3(-72f, 0f, 8f), 0f, 1f, 0.05f);
        CloneVillageAsset(lampTpl, root, z3, new Vector3(-84f, 0f, 12f), 0f, 1f, 0.05f);
        CloneVillageAsset(lampTpl, root, z3, new Vector3(-96f, 0f, 10f), 0f, 1f, 0.05f);
        CloneVillageAsset(lampTpl, root, z3, new Vector3(-84f, 0f, -6f), 0f, 1f, 0.05f);
        Vector3[] z3Trees = {
            new Vector3(-70f, 0f, 20f), new Vector3(-86f, 0f, 22f), new Vector3(-106f, 0f, 20f),
            new Vector3(-114f, 0f, 14f), new Vector3(-72f, 0f, -16f), new Vector3(-88f, 0f, -18f),
            new Vector3(-108f, 0f, -14f), new Vector3(-116f, 0f, -6f), new Vector3(-104f, 0f, 12f),
            new Vector3(-110f, 0f, -2f), new Vector3(-78f, 0f, 24f), new Vector3(-92f, 0f, -20f)
        };
        for (int i = 0; i < z3Trees.Length; i++) CloneVillageAsset(treeTpl, root, z3, z3Trees[i], i * 53f, 1f, 0.25f);
        CloneVillageAsset(rockTpl, root, z3, new Vector3(-114f, 0f, 9f), 20f, 1.4f, 0.2f);
        CloneVillageAsset(rockTpl, root, z3, new Vector3(-114f, 0f, -2f), 75f, 1.4f, 0.2f);

        // --- Zona 4: Pesisir ---
        CreatePathStrip(root, new Vector3(0f, 0.04f, -86f), new Vector3(4.2f, 0.06f, 28f), new Color(0.76f, 0.66f, 0.46f));
        GameObject pier = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pier.transform.SetParent(root, false);
        pier.transform.position = new Vector3(0f, 0.25f, -120f);
        pier.transform.localScale = new Vector3(6.8f, 0.4f, 22f);
        pier.GetComponent<MeshRenderer>().material = MakeRuntimeMat(new Color(0.62f, 0.45f, 0.28f));

        CloneVillageAsset(houseTpl, root, z4, new Vector3(-16f, 0f, -78f), 165f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z4, new Vector3(16f, 0f, -78f), 195f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z4, new Vector3(22f, 0f, -94f), 220f, 1f, 0.1f, true);
        CloneVillageAsset(lampTpl, root, z4, new Vector3(-3f, 0f, -108f), 0f, 1f, 0.05f);
        CloneVillageAsset(lampTpl, root, z4, new Vector3(3f, 0f, -108f), 0f, 1f, 0.05f);
        CloneVillageAsset(lampTpl, root, z4, new Vector3(-4f, 0f, -84f), 0f, 1f, 0.05f);
        Vector3[] z4Trees = {
            new Vector3(-24f, 0f, -84f), new Vector3(-26f, 0f, -102f), new Vector3(24f, 0f, -84f),
            new Vector3(26f, 0f, -102f), new Vector3(-12f, 0f, -108f), new Vector3(12f, 0f, -108f),
            new Vector3(-22f, 0f, -72f), new Vector3(22f, 0f, -72f)
        };
        for (int i = 0; i < z4Trees.Length; i++) CloneVillageAsset(treeTpl, root, z4, z4Trees[i], i * 41f, 1f, 0.25f);

        // --- Zona 5: Kawah Vulkanik ---
        CreatePathStrip(root, new Vector3(0f, 0.04f, 88f), new Vector3(4.4f, 0.06f, 26f), new Color(0.34f, 0.33f, 0.36f));
        GameObject lava = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lava.transform.SetParent(root, false);
        lava.transform.position = new Vector3(0f, 0.15f, 114f);
        lava.transform.localScale = new Vector3(11f, 0.12f, 11f);
        Destroy(lava.GetComponent<Collider>());
        Material lavaMat = MakeRuntimeMat(new Color(0.98f, 0.34f, 0.08f));
        lavaMat.EnableKeyword("_EMISSION");
        lavaMat.SetColor("_EmissionColor", new Color(1.0f, 0.35f, 0.06f) * 2.0f);
        lava.GetComponent<MeshRenderer>().material = lavaMat;

        CloneVillageAsset(houseTpl, root, z5, new Vector3(-14f, 0f, 78f), 20f, 1f, 0.1f, true);
        CloneVillageAsset(houseTpl, root, z5, new Vector3(14f, 0f, 78f), -20f, 1f, 0.1f, true);
        CloneVillageAsset(lampTpl, root, z5, new Vector3(-4f, 0f, 74f), 0f, 1f, 0.05f);
        CloneVillageAsset(lampTpl, root, z5, new Vector3(4f, 0f, 74f), 0f, 1f, 0.05f);
        Vector3[] z5Trees = { new Vector3(-22f, 0f, 76f), new Vector3(22f, 0f, 76f), new Vector3(-26f, 0f, 88f), new Vector3(26f, 0f, 88f) };
        for (int i = 0; i < z5Trees.Length; i++) CloneVillageAsset(treeTpl, root, z5, z5Trees[i], i * 67f, 1f, 0.25f);
        CloneVillageAsset(rockTpl, root, z5, new Vector3(-24f, 0f, 110f), 15f, 1.8f, 0.25f);
        CloneVillageAsset(rockTpl, root, z5, new Vector3(24f, 0f, 110f), 85f, 1.8f, 0.25f);
    }

    static void CreatePathStrip(Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = "IslandPath";
        strip.transform.SetParent(parent, false);
        strip.transform.position = pos;
        strip.transform.localScale = scale;
        Destroy(strip.GetComponent<Collider>());
        strip.GetComponent<MeshRenderer>().material = MakeRuntimeMat(color);
    }

    static Terrain CreateRuntimeIsland(Transform parent, string name, Vector3 centerXZ, float size, int zoneId, Color groundColor)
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
                float worldY;
                if (dist <= radius)
                {
                    worldY = 0f;
                    // Plaza tengah datar (radius <= 19m) agar rumah, tombol, & BuildSite 100% rata dan tidak mengambang!
                    float outerMask = Mathf.Clamp01((dist - 19f) / 10f);

                    if (zoneId == 2)
                    {
                        float h1 = Mathf.Exp(-((wx - 22f) * (wx - 22f) + (wz - 14f) * (wz - 14f)) / 180f) * 6.8f;
                        float h2 = Mathf.Exp(-((wx - 18f) * (wx - 18f) + (wz + 16f) * (wz + 16f)) / 160f) * 4.5f;
                        worldY += (h1 + h2) * outerMask;
                    }
                    else if (zoneId == 3)
                    {
                        float riverCut = Mathf.Exp(-(wz * wz) / 16f) * 0.85f;
                        float nWall = Mathf.Clamp01((wz - 18f) / 14f) * 7.2f;
                        float sWall = Mathf.Clamp01((-wz - 18f) / 14f) * 6.5f;
                        float wCliff = Mathf.Clamp01((-wx - 22f) / 12f) * 7.5f;
                        worldY += (nWall + sWall + wCliff) - riverCut;
                    }
                    else if (zoneId == 5)
                    {
                        float peakN = Mathf.Exp(-((wx) * (wx) + (wz - 28f) * (wz - 28f)) / 210f) * 13.0f;
                        float peakE = Mathf.Exp(-((wx - 28f) * (wx - 28f) + (wz - 10f) * (wz - 10f)) / 180f) * 9.0f;
                        float peakW = Mathf.Exp(-((wx + 28f) * (wx + 28f) + (wz - 10f) * (wz - 10f)) / 180f) * 9.0f;
                        worldY += (peakN + peakE + peakW) * outerMask;
                    }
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
        return go.GetComponent<Terrain>();
    }

    static void CreateRuntimeBridge(Transform parent, string name, Vector3 start, Vector3 end, float width, Color color)
    {
        GameObject bridge = new GameObject(name);
        bridge.transform.SetParent(parent, false);
        bridge.transform.position = (start + end) * 0.5f;
        bridge.transform.rotation = Quaternion.LookRotation((end - start).normalized, Vector3.up);

        GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
        deck.transform.SetParent(bridge.transform, false);
        deck.transform.localScale = new Vector3(width, 0.45f, Vector3.Distance(start, end) + 4.5f);
        deck.GetComponent<MeshRenderer>().material = MakeRuntimeMat(color);
    }

    static Material MakeRuntimeMat(Color color)
    {
        Shader sh = Shader.Find("Standard");
        Material m = new Material(sh) { color = color };
        m.SetFloat("_Glossiness", 0.2f);
        return m;
    }
}
