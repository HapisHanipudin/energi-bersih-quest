using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Membangun 4 pulau Terrain baru bertema lengkap (Zona 2–5) yang terhubung ke Zona 1 (Desa Pusat)
/// melalui 4 jembatan dengan plaza tengah datar (y = 0, radius 19.5m) serta jalur jembatan datar:
/// - Zona 2 (Bukit Angin): perbukitan hijau melingkari plaza, rumah berpondasi, pohon StylizedOak, lampu PBR, tiang bendera angin.
/// - Zona 3 (Sungai Hulu): lembah tebing tinggi, aliran sungai di selatan plaza, air terjun, jembatan kayu, rumah, hutan StylizedOak.
/// - Zona 4 (Pesisir): pantai pasir emas, dermaga kayu OTEC berpilar, perahu nelayan, rumah pesisir, pohon kelapa tropis, batu karang.
/// - Zona 5 (Kawah Vulkanik): puncak kawah tinggi (+13.5m), kolam lava menyala di cekungan utara (bebas tabrakan plaza), pos riset, batu basal.
/// </summary>
public static class ThemedZoneIslandsBuilder
{
    private const string TerrainFolder = "Assets/Art/Terrain";
    private const string RootName = "ThemedZoneIslands_Root";
    private const float BaseY = -6f;
    private const float MaxHeight = 24f;
    private const int HeightRes = 129;
    private const int AlphaRes = 128;

    private static GameObject houseFbx;
    private static GameObject oakFbx;
    private static GameObject treeAFbx;
    private static GameObject rockFbx;
    private static Material oakLeafMat;
    private static Material oakTrunkMat;
    private static Material waterMat;
    private static Material pavingMat;
    private static float rawOakHeight = 0.564f;

    [MenuItem("Tools/Energi Bersih Quest/Build 5 Themed Zone Terrains")]
    public static void BuildAllZones()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/VillageTycoon.unity", OpenSceneMode.Single);
        }

        EnsureFolder(TerrainFolder);
        EnsureFolder("Assets/Materials/System");
        LoadAssetPrefabsAndMaterials();

        // Hapus root lama agar rebuild bersih dan idempoten
        GameObject oldRoot = GameObject.Find(RootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject root = new GameObject(RootName);

        // 1. Pastikan permukaan laut (Ocean_Water) melingkupi seluruh kepulauan 5 zona
        ExpandOcean();

        // Ambil material template dari Island_Terrain agar shader terrain 100% cocok di Editor & Build .exe
        Terrain island1 = FindIsland1Terrain();
        Material sharedTerrainMat = island1 != null ? island1.materialTemplate : null;

        // 2. Bangun 4 pulau Terrain bertema baru (Zona 2, 3, 4, 5)
        Terrain tZone2 = CreateThemedIsland(
            root.transform, "Terrain_Zona2_BukitAngin", "Zone2_BukitAngin.asset",
            new Vector3(94f, 0f, 12f), 84f, IslandTheme.WindHighland, sharedTerrainMat);

        Terrain tZone3 = CreateThemedIsland(
            root.transform, "Terrain_Zona3_SungaiHulu", "Zone3_SungaiHulu.asset",
            new Vector3(-94f, 0f, 4f), 84f, IslandTheme.RiverValley, sharedTerrainMat);

        Terrain tZone4 = CreateThemedIsland(
            root.transform, "Terrain_Zona4_Pesisir", "Zone4_Pesisir.asset",
            new Vector3(0f, 0f, -96f), 86f, IslandTheme.CoastalBeach, sharedTerrainMat);

        Terrain tZone5 = CreateThemedIsland(
            root.transform, "Terrain_Zona5_KawahVulkanik", "Zone5_KawahVulkanik.asset",
            new Vector3(0f, 0f, 98f), 92f, IslandTheme.VolcanicCaldera, sharedTerrainMat);

        // 3. Bangun 4 jembatan penghubung datar dari Zona 1 ke Zona 2–5 + ramp ujung + papan penunjuk arah
        CreateBridge(root.transform, "Bridge_Zona2_BukitAngin",
            new Vector3(35.5f, 0.22f, 12f), new Vector3(59.5f, 0.22f, 12f), 5.4f,
            new Color(0.56f, 0.42f, 0.27f), new Color(0.78f, 0.80f, 0.82f), "Zona 2: Bukit Angin");

        CreateBridge(root.transform, "Bridge_Zona3_SungaiHulu",
            new Vector3(-35.5f, 0.22f, 4f), new Vector3(-59.5f, 0.22f, 4f), 5.4f,
            new Color(0.46f, 0.33f, 0.20f), new Color(0.32f, 0.58f, 0.36f), "Zona 3: Sungai Hulu");

        CreateBridge(root.transform, "Bridge_Zona4_Pesisir",
            new Vector3(0f, 0.22f, -35.5f), new Vector3(0f, 0.22f, -59.5f), 5.6f,
            new Color(0.72f, 0.58f, 0.38f), new Color(0.90f, 0.80f, 0.56f), "Zona 4: Pesisir");

        CreateBridge(root.transform, "Bridge_Zona5_KawahVulkanik",
            new Vector3(0f, 0.22f, 35.5f), new Vector3(0f, 0.22f, 59.5f), 5.6f,
            new Color(0.28f, 0.29f, 0.33f), new Color(0.92f, 0.38f, 0.14f), "Zona 5: Kawah Vulkanik");

        // 4. Isi setiap zona dengan landmark tematik, rumah berpondasi, pohon StylizedOak, lampu PBR, & batu (di luar plaza datar)
        PopulateZone2BukitAngin(root.transform, tZone2);
        PopulateZone3SungaiHulu(root.transform, tZone3);
        PopulateZone4Pesisir(root.transform, tZone4);
        PopulateZone5KawahVulkanik(root.transform, tZone5);

        // 5. Pindahkan ZoneGate ke pintu masuk tiap jembatan di Zona 1
        RepositionZoneGates(island1);

        // 6. Sebar Situs Pilot, Zone 5 PLTP, dan Situs Riset Endgame ke pulau masing-masing
        RepositionSitesToThemedIslands(island1, tZone2, tZone3, tZone4, tZone5);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[ThemedZoneIslandsBuilder] 5 Zona tematik (plaza datar, StylizedOak, lampu PBR, jembatan & situs) selesai di-bake dan disimpan!");
    }

    public static void BuildFromCli()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VillageTycoon.unity", OpenSceneMode.Single);
        BuildAllZones();
    }

    enum IslandTheme { WindHighland, RiverValley, CoastalBeach, VolcanicCaldera }

    static Terrain FindIsland1Terrain()
    {
        GameObject go = GameObject.Find("Island_Terrain");
        if (go != null) return go.GetComponent<Terrain>();
        return Object.FindObjectsOfType<Terrain>(true).FirstOrDefault(t => t != null && t.name == "Island_Terrain");
    }

    static void LoadAssetPrefabsAndMaterials()
    {
        houseFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/VillageHouse.fbx");
        oakFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelIntegrator.NewTreeFbxPath);
        treeAFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Tree_A.fbx");
        rockFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Rock_A.fbx");

        oakLeafMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/System/Mat_StylizedOak_Leaf.mat");
        oakTrunkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/System/Mat_StylizedOak_Trunk.mat");
        waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/M_Water.mat");
        pavingMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/M_Paving.mat");

        if (oakFbx != null)
        {
            GameObject probe = (GameObject)PrefabUtility.InstantiatePrefab(oakFbx);
            if (probe != null)
            {
                Renderer[] rends = probe.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    if (b.size.y > 0.001f) rawOakHeight = b.size.y;
                }
                Object.DestroyImmediate(probe);
            }
        }
    }

    static void ExpandOcean()
    {
        GameObject ocean = GameObject.Find("Ocean_Water")
            ?? GameObject.Find("Ocean")
            ?? GameObject.Find("WaterPlane")
            ?? GameObject.Find("Sea");
        if (ocean != null)
        {
            Vector3 s = ocean.transform.localScale;
            // Ocean_Water memakai Unity Plane (10x10m), skala 200 = 2000x2000m; jaga minimal 200
            ocean.transform.localScale = new Vector3(Mathf.Max(s.x, 200f), s.y, Mathf.Max(s.z, 200f));
            ocean.transform.position = new Vector3(0f, -0.85f, 0f);
        }
    }

    static Terrain CreateThemedIsland(Transform parent, string goName, string assetName,
        Vector3 centerXZ, float size, IslandTheme theme, Material templateMat)
    {
        string assetPath = $"{TerrainFolder}/{assetName}";
        TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath);
        bool isNew = data == null;
        if (isNew) data = new TerrainData();

        data.heightmapResolution = HeightRes;
        data.size = new Vector3(size, MaxHeight, size);
        data.SetHeights(0, 0, GenerateHeights(size, theme));
        data.terrainLayers = BuildThemeLayers(theme);
        data.alphamapResolution = AlphaRes;
        data.SetAlphamaps(0, 0, GenerateSplat(theme));

        if (isNew) AssetDatabase.CreateAsset(data, assetPath);
        else EditorUtility.SetDirty(data);

        GameObject go = Terrain.CreateTerrainGameObject(data);
        go.name = goName;
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(centerXZ.x - size * 0.5f, BaseY, centerXZ.z - size * 0.5f);

        Terrain terrain = go.GetComponent<Terrain>();
        terrain.terrainData = data;
        terrain.heightmapPixelError = 2f;
        terrain.basemapDistance = 300f;
        terrain.drawInstanced = false;
        terrain.allowAutoConnect = false;
        if (templateMat != null) terrain.materialTemplate = templateMat;
        go.GetComponent<TerrainCollider>().terrainData = data;
        return terrain;
    }

    static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    static float[,] GenerateHeights(float size, IslandTheme theme)
    {
        float[,] h = new float[HeightRes, HeightRes];
        float landNorm = 0.0f - BaseY;
        float radius = size * 0.44f;
        float beachW = 7.5f;

        for (int z = 0; z < HeightRes; z++)
        {
            float wz = ((float)z / (HeightRes - 1) - 0.5f) * size;
            for (int x = 0; x < HeightRes; x++)
            {
                float wx = ((float)x / (HeightRes - 1) - 0.5f) * size;
                float dist = Mathf.Sqrt(wx * wx + wz * wz);
                float coastNoise = Mathf.PerlinNoise(wx * 0.07f + 13f, wz * 0.07f + 29f) * 2.4f - 1.2f;
                float effectiveDist = dist + coastNoise;

                // Pastikan koridor masuk jembatan selalu datar (y = 0) sampai tepi pantai
                float bridgeCorridorFlat = 0f;
                if (theme == IslandTheme.WindHighland && wx < 0f && Mathf.Abs(wz) < 7.5f)
                    bridgeCorridorFlat = 1f - Smooth(Mathf.InverseLerp(4.5f, 7.5f, Mathf.Abs(wz)));
                else if (theme == IslandTheme.RiverValley && wx > 0f && Mathf.Abs(wz) < 7.5f)
                    bridgeCorridorFlat = 1f - Smooth(Mathf.InverseLerp(4.5f, 7.5f, Mathf.Abs(wz)));
                else if (theme == IslandTheme.CoastalBeach && wz > 0f && Mathf.Abs(wx) < 7.5f)
                    bridgeCorridorFlat = 1f - Smooth(Mathf.InverseLerp(4.5f, 7.5f, Mathf.Abs(wx)));
                else if (theme == IslandTheme.VolcanicCaldera && wz < 0f && Mathf.Abs(wx) < 7.5f)
                    bridgeCorridorFlat = 1f - Smooth(Mathf.InverseLerp(4.5f, 7.5f, Mathf.Abs(wx)));

                // Plaza tengah 100% datar (radius <= 19.5m) agar tombol, BuildSite, orb, dan rumah tidak mengambang!
                float outerMask = Smooth(Mathf.InverseLerp(19.5f, 28.5f, dist)) * (1f - bridgeCorridorFlat);

                float worldY;
                if (effectiveDist <= radius || (bridgeCorridorFlat > 0.3f && dist <= radius + 2.5f))
                {
                    worldY = 0f;
                    switch (theme)
                    {
                        case IslandTheme.WindHighland:
                            float hillMain = Mathf.Exp(-((wx - 22f) * (wx - 22f) + (wz - 14f) * (wz - 14f)) / 180f) * 6.8f;
                            float hillSub = Mathf.Exp(-((wx - 18f) * (wx - 18f) + (wz + 18f) * (wz + 18f)) / 160f) * 4.6f;
                            float ridgeN = Mathf.Exp(-((wx - 2f) * (wx - 2f) + (wz - 26f) * (wz - 26f)) / 150f) * 3.8f;
                            worldY += (hillMain + hillSub + ridgeN + Mathf.PerlinNoise(wx * 0.07f, wz * 0.07f) * 0.45f) * outerMask;
                            break;

                        case IslandTheme.RiverValley:
                            // Sungai di selatan plaza (wz ~ -18) dibatasi di dalam pulau & dasar y >= -0.60 (di atas laut -0.85)
                            // agar pesisir & tepi daratan Pulau 3 tetap utuh dan tidak pernah menghilang ke bawah laut!
                            float riverLengthMask = Smooth(Mathf.InverseLerp(30f, 20f, Mathf.Abs(wx + 2f)));
                            float riverCut = Mathf.Exp(-((wz + 18f) * (wz + 18f)) / 14f) * 0.60f * riverLengthMask * (1f - bridgeCorridorFlat);
                            float northWall = Smooth(Mathf.InverseLerp(19f, 32f, wz)) * 6.8f;
                            float southWall = Smooth(Mathf.InverseLerp(23f, 35f, -wz)) * 5.8f;
                            float westCliff = Smooth(Mathf.InverseLerp(19f, 31f, -wx)) * 7.8f;
                            worldY += 0.06f + (northWall + southWall + westCliff) * (1f - bridgeCorridorFlat) - riverCut;
                            break;

                        case IslandTheme.CoastalBeach:
                            // Laguna pantai meliuk-liuk di dalam Pulau 4 agar PLTMH, Gelombang Laut, Osmotik, & OTEC
                            // semuanya tepat menyentuh / berada di perairan pantai dangkal (lantai y = -0.62, air y = -0.32, di atas laut luar -0.85)!
                            float coveCenterZ = -11.5f + Mathf.Sin(wx * 0.12f) * 3.0f;
                            float coveHalfW = 6.8f + Mathf.Cos(wx * 0.17f) * 1.1f;
                            float coveXMask = Smooth(Mathf.InverseLerp(27f, 18f, Mathf.Abs(wx)));
                            float coveZDist = Mathf.Abs(wz - coveCenterZ);
                            float coveMask = (1f - Smooth(Mathf.InverseLerp(coveHalfW - 3.2f, coveHalfW + 2.6f, coveZDist)))
                                           * coveXMask * (1f - bridgeCorridorFlat);

                            float duneE = Mathf.Exp(-((wx - 28f) * (wx - 28f) + (wz - 8f) * (wz - 8f)) / 140f) * 2.1f;
                            float duneW = Mathf.Exp(-((wx + 28f) * (wx + 28f) + (wz - 8f) * (wz - 8f)) / 140f) * 2.0f;
                            float landRelief = (duneE + duneW + Mathf.PerlinNoise(wx * 0.05f + 4f, wz * 0.05f + 9f) * 0.30f) * outerMask * (1f - coveMask);
                            worldY += 0.04f + landRelief - coveMask * 0.66f;
                            break;

                        case IslandTheme.VolcanicCaldera:
                            // Puncak gunung melingkari utara-timur-barat, cekungan kolam lava di utara (wx=0, wz=24), plaza datar di tengah!
                            float peakNW = Mathf.Exp(-((wx + 24f) * (wx + 24f) + (wz - 24f) * (wz - 24f)) / 190f) * 12.5f;
                            float peakNE = Mathf.Exp(-((wx - 24f) * (wx - 24f) + (wz - 24f) * (wz - 24f)) / 190f) * 12.5f;
                            float peakNorth = Mathf.Exp(-((wx) * (wx) + (wz - 34f) * (wz - 34f)) / 160f) * 13.5f;
                            float peakE = Mathf.Exp(-((wx - 32f) * (wx - 32f) + (wz - 4f) * (wz - 4f)) / 160f) * 8.5f;
                            float peakW = Mathf.Exp(-((wx + 32f) * (wx + 32f) + (wz - 4f) * (wz - 4f)) / 160f) * 8.5f;
                            float lavaBasin = Mathf.Exp(-((wx * wx) + (wz - 24f) * (wz - 24f)) / 42f);
                            float rawPeak = (peakNorth + peakNW + peakNE + peakE + peakW + Mathf.PerlinNoise(wx * 0.11f, wz * 0.11f) * 0.55f) * outerMask;
                            worldY += rawPeak * (1f - lavaBasin * 0.95f) - lavaBasin * 0.35f;
                            break;
                    }
                }
                else
                {
                    float t = Smooth((effectiveDist - radius) / beachW);
                    worldY = Mathf.Lerp(0f, BaseY, t);
                }

                h[z, x] = Mathf.Clamp01((worldY + landNorm) / MaxHeight);
            }
        }
        return h;
    }

    static TerrainLayer[] BuildThemeLayers(IslandTheme theme)
    {
        switch (theme)
        {
            case IslandTheme.WindHighland:
                return new[]
                {
                    MakeLayer("Z2_Meadow", new Color(0.42f, 0.78f, 0.34f), new Color(0.34f, 0.68f, 0.28f), 10f),
                    MakeLayer("Z2_Cliff", new Color(0.68f, 0.69f, 0.64f), new Color(0.56f, 0.57f, 0.53f), 8f),
                };
            case IslandTheme.RiverValley:
                return new[]
                {
                    MakeLayer("Z3_LushMoss", new Color(0.26f, 0.60f, 0.30f), new Color(0.20f, 0.50f, 0.24f), 9f),
                    MakeLayer("Z3_RiverStone", new Color(0.38f, 0.40f, 0.38f), new Color(0.29f, 0.31f, 0.30f), 6f),
                };
            case IslandTheme.CoastalBeach:
                return new[]
                {
                    MakeLayer("Z4_WarmSand", new Color(0.93f, 0.84f, 0.60f), new Color(0.86f, 0.76f, 0.52f), 11f),
                    MakeLayer("Z4_CoastGrass", new Color(0.54f, 0.74f, 0.38f), new Color(0.44f, 0.64f, 0.30f), 10f),
                };
            default:
                return new[]
                {
                    MakeLayer("Z5_BasaltAsh", new Color(0.24f, 0.22f, 0.24f), new Color(0.17f, 0.16f, 0.18f), 8f),
                    MakeLayer("Z5_MagmaCrust", new Color(0.58f, 0.24f, 0.14f), new Color(0.42f, 0.17f, 0.10f), 6f),
                };
        }
    }

    static float[,,] GenerateSplat(IslandTheme theme)
    {
        float[,,] s = new float[AlphaRes, AlphaRes, 2];
        for (int z = 0; z < AlphaRes; z++)
        {
            float nz = (float)z / (AlphaRes - 1) - 0.5f;
            for (int x = 0; x < AlphaRes; x++)
            {
                float nx = (float)x / (AlphaRes - 1) - 0.5f;
                float dist = Mathf.Sqrt(nx * nx + nz * nz);
                float secondary = 0f;

                if (theme == IslandTheme.WindHighland)
                    secondary = Mathf.Clamp01((dist - 0.32f) * 4.5f);
                else if (theme == IslandTheme.RiverValley)
                    secondary = Mathf.Clamp01(1f - Mathf.Abs(nz + 0.21f) * 11f);
                else if (theme == IslandTheme.CoastalBeach)
                    secondary = Mathf.Clamp01((0.18f - dist) * 5f);
                else
                    secondary = Mathf.Clamp01((dist - 0.25f) * 3.8f);

                s[z, x, 0] = 1f - secondary;
                s[z, x, 1] = secondary;
            }
        }
        return s;
    }

    // ==================== POPULASI TEMATIK TIAP ZONA ====================

    static void PopulateZone2BukitAngin(Transform parent, Terrain t)
    {
        Transform group = CreateSubGroup(parent, "Zona2_Props_BukitAngin");

        // Jalan setapak dari ujung jembatan masuk ke plaza datar
        CreatePathStrip(group, new Vector3(76f, 0.03f, 12f), new Vector3(32f, 0.06f, 4.4f), new Color(0.68f, 0.62f, 0.50f));

        // 3 Rumah desa perbukitan di tepi luar plaza (r >= 21m, dengan pondasi + collider)
        SpawnHouse(group, t, new Vector3(74f, 0f, -4f), 30f, 1.0f);
        SpawnHouse(group, t, new Vector3(92f, 0f, -12f), 5f, 1.0f);
        SpawnHouse(group, t, new Vector3(76f, 0f, 28f), 150f, 1.0f);

        // Lampu jalan PBR lengkap (menyala otomatis saat malam)
        SpawnPbrLamp(group, t, "Z2_Lamp_1", new Vector3(65f, 0f, 8.5f));
        SpawnPbrLamp(group, t, "Z2_Lamp_2", new Vector3(65f, 0f, 15.5f));
        SpawnPbrLamp(group, t, "Z2_Lamp_3", new Vector3(82f, 0f, 8.5f));
        SpawnPbrLamp(group, t, "Z2_Lamp_4", new Vector3(82f, 0f, 15.5f));

        // 14 Pohon StylizedOak ternormalisasi tinggi 5–6.8m di lereng bukit (di luar plaza r >= 22m)
        Vector3[] trees =
        {
            new Vector3(68f, 0f, 26f), new Vector3(70f, 0f, -12f), new Vector3(84f, 0f, -16f),
            new Vector3(106f, 0f, -12f), new Vector3(116f, 0f, -2f), new Vector3(120f, 0f, 12f),
            new Vector3(118f, 0f, 26f), new Vector3(104f, 0f, 34f), new Vector3(88f, 0f, 34f),
            new Vector3(118f, 0f, 4f), new Vector3(112f, 0f, 30f), new Vector3(98f, 0f, -14f),
            new Vector3(66f, 0f, -4f), new Vector3(122f, 0f, 18f)
        };
        for (int i = 0; i < trees.Length; i++)
            SpawnStylizedTree(group, t, $"Z2_Oak_{i + 1}", trees[i], i * 47f, 5.2f + (i % 3) * 0.7f);

        // Batu bukit & tiang bendera angin di puncak bukit
        Vector3[] rocks =
        {
            new Vector3(114f, 0f, 22f), new Vector3(118f, 0f, 24f), new Vector3(110f, 0f, -6f),
            new Vector3(86f, 0f, 32f), new Vector3(70f, 0f, 20f), new Vector3(102f, 0f, -12f)
        };
        for (int i = 0; i < rocks.Length; i++)
            SpawnRock(group, t, rocks[i], i * 63f, 1.1f + (i % 3) * 0.35f);

        CreateWindFlag(group, t, new Vector3(116f, 0f, 26f), new Color(0.18f, 0.78f, 0.95f));
        CreateWindFlag(group, t, new Vector3(112f, 0f, -6f), new Color(0.98f, 0.78f, 0.16f));
    }

    static void PopulateZone3SungaiHulu(Transform parent, Terrain t)
    {
        Transform group = CreateSubGroup(parent, "Zona3_Props_SungaiHulu");

        // Jalan setapak datar dari jembatan timur ke plaza tengah
        CreatePathStrip(group, new Vector3(-76f, 0.03f, 4f), new Vector3(32f, 0.06f, 4.2f), new Color(0.60f, 0.54f, 0.42f));

        // Aliran air sungai di selatan plaza (z = -14) menggunakan M_Water agar serasi dengan sungai Zona 1
        GameObject river = GameObject.CreatePrimitive(PrimitiveType.Cube);
        river.name = "Zona3_SungaiHulu_Water";
        river.transform.SetParent(group, false);
        river.transform.position = new Vector3(-96f, -0.45f, -14f);
        river.transform.localScale = new Vector3(54f, 0.16f, 7.2f);
        Object.DestroyImmediate(river.GetComponent<Collider>());
        river.GetComponent<MeshRenderer>().sharedMaterial = waterMat != null
            ? waterMat
            : CreateSimpleMat("Mat_Z3_Water", new Color(0.14f, 0.64f, 0.82f));

        // Air Terjun di tebing barat sungai
        GameObject waterfall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        waterfall.name = "Zona3_AirTerjun";
        waterfall.transform.SetParent(group, false);
        waterfall.transform.position = new Vector3(-121f, 3.2f, -14f);
        waterfall.transform.localScale = new Vector3(1.6f, 7.2f, 5.8f);
        Object.DestroyImmediate(waterfall.GetComponent<Collider>());
        Material wfMat = CreateSimpleMat("Mat_Z3_Waterfall", new Color(0.58f, 0.88f, 0.98f));
        wfMat.EnableKeyword("_EMISSION");
        wfMat.SetColor("_EmissionColor", new Color(0.25f, 0.55f, 0.70f));
        waterfall.GetComponent<MeshRenderer>().sharedMaterial = wfMat;

        // Busa putih di kaki air terjun
        GameObject foam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        foam.name = "Zona3_BusaAirTerjun";
        foam.transform.SetParent(group, false);
        foam.transform.position = new Vector3(-119f, -0.25f, -14f);
        foam.transform.localScale = new Vector3(6.8f, 0.25f, 6.8f);
        Object.DestroyImmediate(foam.GetComponent<Collider>());
        foam.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_Z3_Foam", new Color(0.88f, 0.96f, 1.0f));

        // Jembatan kayu kecil penyeberangan sungai di selatan plaza
        CreateBridge(group, "Bridge_LembahSungai",
            new Vector3(-92f, 0.25f, -9.5f), new Vector3(-92f, 0.25f, -18.5f), 3.6f,
            new Color(0.52f, 0.36f, 0.22f), new Color(0.38f, 0.26f, 0.16f), null);

        // 3 Rumah tepi lembah (di tepi luar plaza, r >= 21m, berpondasi)
        SpawnHouse(group, t, new Vector3(-76f, 0f, 20f), 170f, 1.0f);
        SpawnHouse(group, t, new Vector3(-98f, 0f, 24f), 160f, 0.95f);
        SpawnHouse(group, t, new Vector3(-76f, 0f, -24f), 10f, 1.0f);

        // Lampu tepi sungai & jalur masuk
        SpawnPbrLamp(group, t, "Z3_Lamp_1", new Vector3(-65f, 0f, 7.5f));
        SpawnPbrLamp(group, t, "Z3_Lamp_2", new Vector3(-65f, 0f, 0.5f));
        SpawnPbrLamp(group, t, "Z3_Lamp_3", new Vector3(-84f, 0f, 8.5f));
        SpawnPbrLamp(group, t, "Z3_Lamp_4", new Vector3(-92f, 0f, -8.5f));

        // Hutan lembah lebat (16 pohon StylizedOak, di luar plaza r >= 22m)
        Vector3[] trees =
        {
            new Vector3(-68f, 0f, 20f), new Vector3(-82f, 0f, 28f), new Vector3(-94f, 0f, 30f),
            new Vector3(-108f, 0f, 24f), new Vector3(-118f, 0f, 18f), new Vector3(-120f, 0f, 6f),
            new Vector3(-118f, 0f, -4f), new Vector3(-70f, 0f, -18f), new Vector3(-84f, 0f, -26f),
            new Vector3(-102f, 0f, -26f), new Vector3(-114f, 0f, -24f), new Vector3(-116f, 0f, 12f),
            new Vector3(-114f, 0f, 26f), new Vector3(-88f, 0f, -22f), new Vector3(-68f, 0f, -8f),
            new Vector3(-106f, 0f, -20f)
        };
        for (int i = 0; i < trees.Length; i++)
            SpawnStylizedTree(group, t, $"Z3_Oak_{i + 1}", trees[i], i * 53f, 5.4f + (i % 3) * 0.75f);

        // Batu sungai besar di tebing & tepi air (jauh dari posisi kincir PLTMH di (-104.5, -9.4))
        Vector3[] rocks =
        {
            new Vector3(-117f, 0f, -9f), new Vector3(-117f, 0f, -19f), new Vector3(-113f, 0f, -9.5f),
            new Vector3(-98f, 0f, -19f), new Vector3(-80f, 0f, -9.5f), new Vector3(-110f, 0f, -19f)
        };
        for (int i = 0; i < rocks.Length; i++)
            SpawnRock(group, t, rocks[i], i * 71f, 1.3f + (i % 3) * 0.4f);
    }

    static void PopulateZone4Pesisir(Transform parent, Terrain t)
    {
        Transform group = CreateSubGroup(parent, "Zona4_Props_Pesisir");

        // Jalan kayu/pasir padat dari jembatan utara berhenti rapi di tepi pantai dalam (tidak memotong laguna)
        CreatePathStrip(group, new Vector3(0f, 0.05f, -79f), new Vector3(4.4f, 0.06f, 28f), new Color(0.76f, 0.66f, 0.46f));

        // Air pantai / laguna dangkal meliuk di dalam Pulau 4 (terpotong alami oleh kontur pasir pantai!)
        GameObject coveWater = GameObject.CreatePrimitive(PrimitiveType.Cube);
        coveWater.name = "Zona4_PantaiDalam_Water";
        coveWater.transform.SetParent(group, false);
        coveWater.transform.position = new Vector3(0f, -0.32f, -107.5f);
        coveWater.transform.localScale = new Vector3(54f, 0.14f, 21f);
        Object.DestroyImmediate(coveWater.GetComponent<Collider>());
        coveWater.GetComponent<MeshRenderer>().sharedMaterial = waterMat != null
            ? waterMat
            : CreateSimpleMat("Mat_Z4_CoveWater", new Color(0.14f, 0.66f, 0.84f));

        // Dermaga kayu pesisir menuju situs riset OTEC (top y = 0.45f)
        Material pierMat = CreateSimpleMat("Mat_Z4_Pier", new Color(0.62f, 0.45f, 0.28f));
        GameObject pier = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pier.name = "Zona4_Dermaga_OTEC";
        pier.transform.SetParent(group, false);
        pier.transform.position = new Vector3(0f, 0.25f, -123f);
        pier.transform.localScale = new Vector3(6.8f, 0.40f, 20f);
        pier.GetComponent<MeshRenderer>().sharedMaterial = pierMat;

        // Tiang penyangga dermaga ke dasar laut
        for (int pz = -115; pz >= -131; pz -= 8)
        {
            for (int px = -3; px <= 3; px += 6)
            {
                GameObject piling = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                piling.name = "PierPiling";
                piling.transform.SetParent(group, false);
                piling.transform.position = new Vector3(px, -1.6f, pz);
                piling.transform.localScale = new Vector3(0.45f, 2.0f, 0.45f);
                piling.GetComponent<MeshRenderer>().sharedMaterial = pierMat;
            }
        }

        // 3 Rumah pesisir di tepi luar plaza (r >= 22m)
        SpawnHouse(group, t, new Vector3(-22f, 0f, -78f), 150f, 0.95f);
        SpawnHouse(group, t, new Vector3(22f, 0f, -78f), 210f, 0.95f);
        SpawnHouse(group, t, new Vector3(26f, 0f, -94f), 250f, 0.92f);

        // Lampu dermaga & pintu pantai PBR
        SpawnPbrLamp(group, t, "Z4_Lamp_1", new Vector3(-3.5f, 0f, -66f));
        SpawnPbrLamp(group, t, "Z4_Lamp_2", new Vector3(3.5f, 0f, -66f));
        SpawnPbrLamp(group, t, "Z4_Lamp_3", new Vector3(-3.0f, 0.45f, -116f), true);
        SpawnPbrLamp(group, t, "Z4_Lamp_4", new Vector3(3.0f, 0.45f, -116f), true);

        // 12 Pohon Kelapa Tropis di sepanjang tepi pantai (di luar plaza)
        Vector3[] palms =
        {
            new Vector3(-26f, 0f, -84f), new Vector3(-30f, 0f, -96f), new Vector3(-26f, 0f, -110f),
            new Vector3(-11f, 0f, -116f), new Vector3(11f, 0f, -116f), new Vector3(26f, 0f, -108f),
            new Vector3(32f, 0f, -92f), new Vector3(26f, 0f, -72f), new Vector3(-12f, 0f, -68f),
            new Vector3(12f, 0f, -68f), new Vector3(-32f, 0f, -102f), new Vector3(32f, 0f, -102f)
        };
        for (int i = 0; i < palms.Length; i++)
            CreatePalmTree(group, t, palms[i], i * 41f);

        // Perahu nelayan kayu di samping dermaga
        CreateFishingBoat(group, new Vector3(9f, -0.55f, -124f), 25f);
        CreateFishingBoat(group, new Vector3(-10f, -0.55f, -120f), -35f);

        // Batu karang pesisir
        Vector3[] rocks =
        {
            new Vector3(-30f, 0f, -108f), new Vector3(30f, 0f, -108f), new Vector3(-22f, 0f, -116f),
            new Vector3(22f, 0f, -116f), new Vector3(-34f, 0f, -88f), new Vector3(34f, 0f, -88f)
        };
        for (int i = 0; i < rocks.Length; i++)
            SpawnRock(group, t, rocks[i], i * 55f, 1.25f + (i % 3) * 0.35f);
    }

    static void PopulateZone5KawahVulkanik(Transform parent, Terrain t)
    {
        Transform group = CreateSubGroup(parent, "Zona5_Props_KawahVulkanik");

        // Jalan akses gelap dari jembatan selatan masuk ke plaza riset datar
        CreatePathStrip(group, new Vector3(0f, 0.03f, 82f), new Vector3(4.6f, 0.06f, 38f), new Color(0.32f, 0.31f, 0.35f));

        // Kolam lava menyala di cekungan utara (z = 122), aman di luar plaza gameplay datar!
        GameObject lava = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lava.name = "Zona5_KolamLava";
        lava.transform.SetParent(group, false);
        lava.transform.position = new Vector3(0f, 0.08f, 122f);
        lava.transform.localScale = new Vector3(11.5f, 0.16f, 11.5f);
        Object.DestroyImmediate(lava.GetComponent<Collider>());
        Material lavaMat = CreateSimpleMat("Mat_Z5_Lava", new Color(0.98f, 0.34f, 0.08f));
        lavaMat.EnableKeyword("_EMISSION");
        lavaMat.SetColor("_EmissionColor", new Color(1.0f, 0.35f, 0.06f) * 2.0f);
        lava.GetComponent<MeshRenderer>().sharedMaterial = lavaMat;

        // 2 Pos Riset Geotermal di pintu selatan kawah (di luar plaza r >= 22m)
        SpawnHouse(group, t, new Vector3(-20f, 0f, 76f), 30f, 0.95f);
        SpawnHouse(group, t, new Vector3(20f, 0f, 76f), -30f, 0.95f);

        // Lampu pos riset PBR
        SpawnPbrLamp(group, t, "Z5_Lamp_1", new Vector3(-4.0f, 0f, 66f));
        SpawnPbrLamp(group, t, "Z5_Lamp_2", new Vector3(4.0f, 0f, 66f));
        SpawnPbrLamp(group, t, "Z5_Lamp_3", new Vector3(-4.0f, 0f, 82f));
        SpawnPbrLamp(group, t, "Z5_Lamp_4", new Vector3(4.0f, 0f, 82f));

        // 12 Batu basal vulkanik besar mengelilingi kawah & puncak gunung (tidak menghalangi plaza)
        Material basaltMat = CreateSimpleMat("Mat_Z5_BasaltRock", new Color(0.18f, 0.17f, 0.19f));
        Vector3[] rocks =
        {
            new Vector3(-26f, 0f, 102f), new Vector3(26f, 0f, 102f), new Vector3(-24f, 0f, 120f),
            new Vector3(24f, 0f, 120f), new Vector3(0f, 0f, 132f), new Vector3(-11f, 0f, 129f),
            new Vector3(11f, 0f, 129f), new Vector3(-30f, 0f, 90f), new Vector3(30f, 0f, 90f),
            new Vector3(-8f, 0f, 118f), new Vector3(8f, 0f, 118f), new Vector3(0f, 0f, 135f)
        };
        for (int i = 0; i < rocks.Length; i++)
        {
            GameObject r = SpawnRock(group, t, rocks[i], i * 49f, 1.7f + (i % 3) * 0.55f);
            if (r != null)
            {
                foreach (MeshRenderer mr in r.GetComponentsInChildren<MeshRenderer>())
                    mr.sharedMaterial = basaltMat;
            }
        }

        // Beberapa pohon dataran tinggi di tepi selatan kawah
        Vector3[] trees =
        {
            new Vector3(-26f, 0f, 70f), new Vector3(26f, 0f, 70f),
            new Vector3(-30f, 0f, 80f), new Vector3(30f, 0f, 80f)
        };
        for (int i = 0; i < trees.Length; i++)
            SpawnStylizedTree(group, t, $"Z5_Oak_{i + 1}", trees[i], i * 67f, 4.9f + (i % 2) * 0.6f);
    }

    // ==================== HELPER PROPS & LANDMARK ====================

    static Transform CreateSubGroup(Transform parent, string name)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    static float SampleTerrainY(Terrain terrain, Vector3 xz)
    {
        return terrain != null ? terrain.SampleHeight(xz) + terrain.transform.position.y : 0f;
    }

    static GameObject SpawnHouse(Transform parent, Terrain terrain, Vector3 xz, float rotY, float scale)
    {
        if (houseFbx == null) return null;
        float y = SampleTerrainY(terrain, xz);
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(houseFbx, parent);
        if (inst == null) inst = Object.Instantiate(houseFbx, parent);
        inst.transform.SetPositionAndRotation(new Vector3(xz.x, y - 0.05f, xz.z), Quaternion.Euler(0f, rotY, 0f));
        inst.transform.localScale = Vector3.one * scale;
        inst.isStatic = true;

        if (inst.GetComponentInChildren<Collider>() == null)
        {
            BoxCollider bc = inst.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 2.0f, 0f);
            bc.size = new Vector3(5.0f, 4.0f, 4.6f);
        }

        // Pondasi batu agar rumah tidak pernah tampak mengambang di tepi lereng
        GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plinth.name = "HouseFoundation";
        plinth.transform.SetParent(inst.transform, false);
        plinth.transform.localPosition = new Vector3(0f, -0.7f, 0f);
        plinth.transform.localScale = new Vector3(5.4f, 1.45f, 5.0f);
        plinth.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_HousePlinth", new Color(0.42f, 0.40f, 0.37f));
        plinth.isStatic = true;
        return inst;
    }

    static GameObject SpawnStylizedTree(Transform parent, Terrain terrain, string name, Vector3 xz, float rotY, float desiredHeight)
    {
        GameObject prefab = oakFbx != null ? oakFbx : treeAFbx;
        if (prefab == null) return null;

        float y = SampleTerrainY(terrain, xz);
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (go == null) go = Object.Instantiate(prefab, parent);
        go.name = name;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        if (prefab == oakFbx)
        {
            float scaleFactor = desiredHeight / Mathf.Max(0.1f, rawOakHeight);
            go.transform.localScale = Vector3.one * scaleFactor;
            go.transform.position = new Vector3(xz.x, y - 0.12f, xz.z);

            if (oakLeafMat != null && oakTrunkMat != null)
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] current = r.sharedMaterials;
                    Material[] updated = new Material[current.Length];
                    for (int m = 0; m < current.Length; m++)
                    {
                        string matName = current[m] != null ? current[m].name.ToLowerInvariant() : r.name.ToLowerInvariant();
                        bool isLeaf = matName.Contains("leaf") || r.name == "oak 01";
                        updated[m] = isLeaf ? oakLeafMat : oakTrunkMat;
                    }
                    r.sharedMaterials = updated;
                }
            }

            CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
            cc.radius = 0.42f / scaleFactor;
            cc.height = 3.6f / scaleFactor;
            cc.center = new Vector3(0f, 1.8f / scaleFactor, 0f);
        }
        else
        {
            go.transform.localScale = Vector3.one * 1.15f;
            go.transform.position = new Vector3(xz.x, y - 0.1f, xz.z);
        }

        go.isStatic = true;
        return go;
    }

    static GameObject SpawnRock(Transform parent, Terrain terrain, Vector3 xz, float rotY, float scale)
    {
        if (rockFbx == null) return null;
        float y = SampleTerrainY(terrain, xz);
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(rockFbx, parent);
        if (go == null) go = Object.Instantiate(rockFbx, parent);
        go.transform.SetPositionAndRotation(new Vector3(xz.x, y - 0.15f, xz.z), Quaternion.Euler(0f, rotY, 0f));
        go.transform.localScale = Vector3.one * scale;
        if (go.GetComponentInChildren<Collider>() == null)
        {
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.45f, 0f);
            bc.size = new Vector3(1.5f, 0.9f, 1.2f);
        }
        go.isStatic = true;
        return go;
    }

    static void SpawnPbrLamp(Transform parent, Terrain terrain, string name, Vector3 pos, bool useExplicitY = false)
    {
        float y = useExplicitY ? pos.y : SampleTerrainY(terrain, pos);
        ModelIntegrator.BuildStreetLampInstance(parent, name, new Vector3(pos.x, y, pos.z), 4.3f);
    }

    static void CreatePathStrip(Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = "IslandPath";
        strip.transform.SetParent(parent, false);
        strip.transform.position = pos;
        strip.transform.localScale = scale;
        Object.DestroyImmediate(strip.GetComponent<Collider>());
        strip.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat($"Mat_Path_{color.r:F2}_{color.g:F2}", color);
        strip.isStatic = true;
    }

    static void CreatePalmTree(Transform parent, Terrain terrain, Vector3 xz, float rotY)
    {
        float y = SampleTerrainY(terrain, xz);
        GameObject palm = new GameObject("PohonKelapa");
        palm.transform.SetParent(parent, false);
        palm.transform.SetPositionAndRotation(new Vector3(xz.x, y - 0.1f, xz.z), Quaternion.Euler(0f, rotY, 0f));

        Material trunkMat = CreateSimpleMat("Mat_PalmTrunk", new Color(0.48f, 0.34f, 0.20f));
        Material leafMat = CreateSimpleMat("Mat_PalmLeaf", new Color(0.22f, 0.64f, 0.24f));

        for (int s = 0; s < 3; s++)
        {
            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seg.transform.SetParent(palm.transform, false);
            seg.transform.localPosition = new Vector3(s * 0.22f, 0.9f + s * 1.65f, 0f);
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, -6f - s * 4f);
            seg.transform.localScale = new Vector3(0.42f - s * 0.06f, 0.95f, 0.42f - s * 0.06f);
            seg.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;
            seg.isStatic = true;
        }

        Vector3 top = new Vector3(0.65f, 5.2f, 0f);
        for (int f = 0; f < 6; f++)
        {
            GameObject frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frond.transform.SetParent(palm.transform, false);
            float ang = f * 60f;
            Quaternion q = Quaternion.Euler(22f, ang, 0f);
            frond.transform.localPosition = top + q * new Vector3(0f, 0f, 1.35f);
            frond.transform.localRotation = q;
            frond.transform.localScale = new Vector3(0.75f, 0.12f, 2.7f);
            Object.DestroyImmediate(frond.GetComponent<Collider>());
            frond.GetComponent<MeshRenderer>().sharedMaterial = leafMat;
            frond.isStatic = true;
        }
    }

    static void CreateFishingBoat(Transform parent, Vector3 pos, float rotY)
    {
        GameObject boat = new GameObject("PerahuPesisir");
        boat.transform.SetParent(parent, false);
        boat.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));

        GameObject hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hull.transform.SetParent(boat.transform, false);
        hull.transform.localScale = new Vector3(1.8f, 0.65f, 4.4f);
        hull.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_BoatHull", new Color(0.55f, 0.34f, 0.18f));

        GameObject cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cabin.transform.SetParent(boat.transform, false);
        cabin.transform.localPosition = new Vector3(0f, 0.65f, -0.4f);
        cabin.transform.localScale = new Vector3(1.2f, 0.8f, 1.5f);
        cabin.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_BoatCabin", new Color(0.92f, 0.94f, 0.96f));
    }

    static void CreateWindFlag(Transform parent, Terrain terrain, Vector3 xz, Color flagColor)
    {
        float y = SampleTerrainY(terrain, xz);
        GameObject flagRoot = new GameObject("BenderaAngin");
        flagRoot.transform.SetParent(parent, false);
        flagRoot.transform.position = new Vector3(xz.x, y - 0.1f, xz.z);

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.transform.SetParent(flagRoot.transform, false);
        pole.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        pole.transform.localScale = new Vector3(0.14f, 2.5f, 0.14f);
        pole.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_FlagPole", new Color(0.82f, 0.84f, 0.86f));

        GameObject cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cloth.transform.SetParent(flagRoot.transform, false);
        cloth.transform.localPosition = new Vector3(0.9f, 4.4f, 0f);
        cloth.transform.localScale = new Vector3(1.8f, 0.7f, 0.08f);
        Object.DestroyImmediate(cloth.GetComponent<Collider>());
        cloth.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_FlagCloth_" + flagColor.r.ToString("F1"), flagColor);
    }

    static TerrainLayer MakeLayer(string name, Color a, Color b, float tileSize)
    {
        string texPath = $"{TerrainFolder}/Tex_{name}.png";
        string layerPath = $"{TerrainFolder}/Layer_{name}.terrainlayer";

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            const int n = 64;
            tex = new Texture2D(n, n, TextureFormat.RGB24, true);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float t = Mathf.PerlinNoise(x * 0.15f, y * 0.15f);
                    tex.SetPixel(x, y, Color.Lerp(a, b, t));
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
        bool isNew = layer == null;
        if (isNew) layer = new TerrainLayer();
        layer.diffuseTexture = tex;
        layer.tileSize = new Vector2(tileSize, tileSize);
        if (isNew) AssetDatabase.CreateAsset(layer, layerPath);
        else EditorUtility.SetDirty(layer);
        return layer;
    }

    static void CreateBridge(Transform parent, string name, Vector3 start, Vector3 end,
        float width, Color deckColor, Color railColor, string signTitle)
    {
        GameObject bridge = new GameObject(name);
        bridge.transform.SetParent(parent, false);
        Vector3 mid = (start + end) * 0.5f;
        Vector3 dir = end - start;
        float length = dir.magnitude + 4.5f;
        bridge.transform.position = mid;
        bridge.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

        Material deckMat = CreateSimpleMat($"Mat_{name}_Deck", deckColor);
        Material railMat = CreateSimpleMat($"Mat_{name}_Rail", railColor);

        GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
        deck.name = "Deck";
        deck.transform.SetParent(bridge.transform, false);
        deck.transform.localPosition = new Vector3(0f, -0.15f, 0f);
        deck.transform.localScale = new Vector3(width, 0.35f, length);
        deck.GetComponent<MeshRenderer>().sharedMaterial = deckMat;
        deck.isStatic = true;

        // Ramp landai di kedua ujung agar karakter berjalan mulus tanpa tersangkut
        for (int endSign = -1; endSign <= 1; endSign += 2)
        {
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = endSign < 0 ? "Ramp_Start" : "Ramp_End";
            ramp.transform.SetParent(bridge.transform, false);
            ramp.transform.localPosition = new Vector3(0f, -0.22f, endSign * (length * 0.5f + 0.85f));
            ramp.transform.localRotation = Quaternion.Euler(endSign * 8f, 0f, 0f);
            ramp.transform.localScale = new Vector3(width, 0.25f, 2.2f);
            ramp.GetComponent<MeshRenderer>().sharedMaterial = deckMat;
            ramp.isStatic = true;
        }

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = side < 0 ? "Rail_Left" : "Rail_Right";
            rail.transform.SetParent(bridge.transform, false);
            rail.transform.localPosition = new Vector3(side * (width * 0.5f - 0.15f), 0.58f, 0f);
            rail.transform.localScale = new Vector3(0.22f, 0.90f, length);
            rail.GetComponent<MeshRenderer>().sharedMaterial = railMat;
            rail.isStatic = true;
        }

        if (!string.IsNullOrEmpty(signTitle))
        {
            GameObject sign = new GameObject("SignLabel", typeof(RectTransform), typeof(TextMeshPro), typeof(BillboardText));
            sign.transform.SetParent(bridge.transform, false);
            sign.transform.localPosition = new Vector3(0f, 3.1f, -length * 0.36f);
            TextMeshPro tmp = sign.GetComponent<TextMeshPro>();
            tmp.text = signTitle;
            tmp.fontSize = 4.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.95f, 0.76f);
            tmp.rectTransform.sizeDelta = new Vector2(12f, 2f);
        }
    }

    static void RepositionZoneGates(Terrain island1)
    {
        ZoneGate[] gates = Object.FindObjectsOfType<ZoneGate>(true);
        foreach (ZoneGate gate in gates)
        {
            string n = gate.gameObject.name;
            if (n.Contains("Zona 2"))
            {
                Vector3 pos = new Vector3(35f, SampleTerrainY(island1, new Vector3(35f, 0f, 12f)), 12f);
                gate.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 90f, 0f));
                EditorUtility.SetDirty(gate.transform);
            }
            else if (n.Contains("Zona 3"))
            {
                Vector3 pos = new Vector3(-35f, SampleTerrainY(island1, new Vector3(-35f, 0f, 4f)), 4f);
                gate.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 90f, 0f));
                EditorUtility.SetDirty(gate.transform);
            }
            else if (n.Contains("Zona 4"))
            {
                Vector3 pos = new Vector3(0f, SampleTerrainY(island1, new Vector3(0f, 0f, -35f)), -35f);
                gate.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 0f, 0f));
                EditorUtility.SetDirty(gate.transform);
            }
            else if (n.Contains("Zona 5"))
            {
                Vector3 pos = new Vector3(0f, SampleTerrainY(island1, new Vector3(0f, 0f, 35f)), 35f);
                gate.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 0f, 0f));
                EditorUtility.SetDirty(gate.transform);
            }
        }
    }

    static void RepositionSitesToThemedIslands(Terrain z1, Terrain z2, Terrain z3, Terrain z4, Terrain z5)
    {
        PilotSiteController[] pilots = Object.FindObjectsOfType<PilotSiteController>(true);
        foreach (PilotSiteController p in pilots)
        {
            string id = (p.techNodeId ?? "").ToLowerInvariant();
            if (id.Contains("perovskite") || id.Contains("tandem") || p.requiredZoneId == 1)
                SnapToTerrain(p.transform, z1, new Vector3(7f, 0f, 3f));
            else if (id.Contains("awe") || id.Contains("kite") || p.requiredZoneId == 2)
                SnapToTerrain(p.transform, z2, new Vector3(113f, 0f, 12f));
            else if (id.Contains("gelombang") || id.Contains("wave"))
                SnapToTerrain(p.transform, z4, new Vector3(-18f, 0f, -108f));
            else if (id.Contains("osmotik") || id.Contains("osmotic"))
                SnapToTerrain(p.transform, z4, new Vector3(18f, 0f, -108f));
            else if (id.Contains("egs") || p.requiredZoneId == 5)
                SnapToTerrain(p.transform, z5, new Vector3(18f, 0f, 108f));
            EditorUtility.SetDirty(p.transform);
        }

        Zone5GeothermalSite geoSite = Object.FindObjectOfType<Zone5GeothermalSite>(true);
        if (geoSite != null)
        {
            SnapToTerrain(geoSite.transform, z5, new Vector3(-18f, 0f, 108f));
            EditorUtility.SetDirty(geoSite.transform);
        }

        EndgameResearchSite[] researchSites = Object.FindObjectsOfType<EndgameResearchSite>(true);
        foreach (EndgameResearchSite r in researchSites)
        {
            switch (r.kind)
            {
                case EndgameSiteKind.Otec:
                    r.transform.position = new Vector3(0f, 0.45f, -126f);
                    break;
                case EndgameSiteKind.Sbsp:
                    SnapToTerrain(r.transform, z5, new Vector3(-16f, 0f, 116f));
                    break;
                case EndgameSiteKind.Fusi:
                    SnapToTerrain(r.transform, z5, new Vector3(16f, 0f, 116f));
                    break;
            }
            EditorUtility.SetDirty(r.transform);
        }
    }

    static void SnapToTerrain(Transform tr, Terrain terrain, Vector3 xz)
    {
        float y = SampleTerrainY(terrain, xz);
        tr.position = new Vector3(xz.x, y, xz.z);
    }

    static Material CreateSimpleMat(string name, Color color)
    {
        string path = $"Assets/Materials/System/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader sh = Shader.Find("Standard");
            mat = new Material(sh) { color = color };
            mat.SetFloat("_Glossiness", 0.2f);
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.color = color;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        Directory.CreateDirectory(path);
        AssetDatabase.Refresh();
    }
}
