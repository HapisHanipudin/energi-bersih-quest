using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Membangun 4 pulau Terrain baru bertema lengkap (Zona 2–5) yang terhubung ke Zona 1 (Desa Pusat)
/// melalui 4 jembatan:
/// - Zona 2 (Bukit Angin): perbukitan hijau, rumah bukit, pohon, batu, tiang bendera angin.
/// - Zona 3 (Sungai Hulu): lembah tebing tinggi, aliran sungai, air terjun, jembatan sungai, rumah tepi sungai, hutan lebat.
/// - Zona 4 (Pesisir): pantai pasir emas, dermaga OTEC, perahu, rumah pesisir, pohon kelapa tropis, batu karang.
/// - Zona 5 (Kawah Vulkanik): gunung & bibir kawah tinggi (+13m), kolam lava menyala, ventilasi uap panas bumi, pos riset, batu basal.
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
    private static GameObject treeAFbx;
    private static GameObject treeBFbx;
    private static GameObject oakFbx;
    private static GameObject rockFbx;
    private static GameObject lampFbx;

    [MenuItem("Tools/Energi Bersih Quest/Build 5 Themed Zone Terrains")]
    public static void BuildAllZones()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/VillageTycoon.unity", OpenSceneMode.Single);
        }

        EnsureFolder(TerrainFolder);
        LoadAssetPrefabs();

        // Hapus root lama agar rebuild bersih dan idempoten
        GameObject oldRoot = GameObject.Find(RootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject root = new GameObject(RootName);

        // 1. Perluas permukaan laut agar melingkupi seluruh kepulauan 5 zona
        ExpandOcean();

        // 2. Bangun 4 pulau Terrain bertema baru (Zona 2, 3, 4, 5)
        Terrain tZone2 = CreateThemedIsland(
            root.transform, "Terrain_Zona2_BukitAngin", "Zone2_BukitAngin.asset",
            new Vector3(94f, 0f, 12f), 84f, IslandTheme.WindHighland);

        Terrain tZone3 = CreateThemedIsland(
            root.transform, "Terrain_Zona3_SungaiHulu", "Zone3_SungaiHulu.asset",
            new Vector3(-94f, 0f, 4f), 84f, IslandTheme.RiverValley);

        Terrain tZone4 = CreateThemedIsland(
            root.transform, "Terrain_Zona4_Pesisir", "Zone4_Pesisir.asset",
            new Vector3(0f, 0f, -96f), 86f, IslandTheme.CoastalBeach);

        Terrain tZone5 = CreateThemedIsland(
            root.transform, "Terrain_Zona5_KawahVulkanik", "Zone5_KawahVulkanik.asset",
            new Vector3(0f, 0f, 98f), 92f, IslandTheme.VolcanicCaldera);

        // 3. Bangun 4 jembatan penghubung dari Zona 1 ke Zona 2–5 + papan penunjuk arah
        CreateBridge(root.transform, "Bridge_Zona2_BukitAngin",
            new Vector3(36f, 0.35f, 12f), new Vector3(62f, 0.35f, 12f), 5.4f,
            new Color(0.56f, 0.42f, 0.27f), new Color(0.78f, 0.80f, 0.82f), "Zona 2: Bukit Angin");

        CreateBridge(root.transform, "Bridge_Zona3_SungaiHulu",
            new Vector3(-36f, 0.35f, 4f), new Vector3(-62f, 0.35f, 4f), 5.4f,
            new Color(0.46f, 0.33f, 0.20f), new Color(0.32f, 0.58f, 0.36f), "Zona 3: Sungai Hulu");

        CreateBridge(root.transform, "Bridge_Zona4_Pesisir",
            new Vector3(0f, 0.35f, -36f), new Vector3(0f, 0.35f, -62f), 5.6f,
            new Color(0.72f, 0.58f, 0.38f), new Color(0.90f, 0.80f, 0.56f), "Zona 4: Pesisir");

        CreateBridge(root.transform, "Bridge_Zona5_KawahVulkanik",
            new Vector3(0f, 0.35f, 36f), new Vector3(0f, 0.35f, 62f), 5.6f,
            new Color(0.28f, 0.29f, 0.33f), new Color(0.92f, 0.38f, 0.14f), "Zona 5: Kawah Vulkanik");

        // 4. Isi setiap zona dengan gunung, lembah, pantai, rumah, pohon, batu, dan landmark tematik
        PopulateZone2BukitAngin(root.transform, tZone2);
        PopulateZone3SungaiHulu(root.transform, tZone3);
        PopulateZone4Pesisir(root.transform, tZone4);
        PopulateZone5KawahVulkanik(root.transform, tZone5);

        // 5. Pindahkan ZoneGate ke pintu masuk tiap jembatan
        RepositionZoneGates();

        // 6. Sebar Situs Pilot, Zone 5 PLTP, dan Situs Riset Endgame ke pulau masing-masing (tidak menumpuk!)
        RepositionSitesToThemedIslands(tZone2, tZone3, tZone4, tZone5);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[ThemedZoneIslandsBuilder] 5 Zona lengkap (gunung, lembah, pantai, rumah, bukit, pohon) selesai dibangun dan disimpan!");
    }

    public static void BuildFromCli()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VillageTycoon.unity", OpenSceneMode.Single);
        BuildAllZones();
    }

    enum IslandTheme { WindHighland, RiverValley, CoastalBeach, VolcanicCaldera }

    static void LoadAssetPrefabs()
    {
        houseFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/VillageHouse.fbx");
        treeAFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Tree_A.fbx");
        treeBFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Tree_B.fbx");
        oakFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/stylized-tree/source/oak 01.fbx");
        rockFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Rock_A.fbx");
        lampFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/street-lamp/source/StreetLamp/StreetLamp.fbx");
    }

    static void ExpandOcean()
    {
        GameObject ocean = GameObject.Find("Ocean") ?? GameObject.Find("WaterPlane") ?? GameObject.Find("Sea");
        if (ocean != null)
        {
            Vector3 s = ocean.transform.localScale;
            ocean.transform.localScale = new Vector3(Mathf.Max(s.x, 460f), s.y, Mathf.Max(s.z, 460f));
            ocean.transform.position = new Vector3(0f, -0.85f, 0f);
        }
    }

    static Terrain CreateThemedIsland(Transform parent, string goName, string assetName,
        Vector3 centerXZ, float size, IslandTheme theme)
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
        go.GetComponent<TerrainCollider>().terrainData = data;
        return terrain;
    }

    static float[,] GenerateHeights(float size, IslandTheme theme)
    {
        float[,] h = new float[HeightRes, HeightRes];
        float landNorm = 0.0f - BaseY;
        float radius = size * 0.43f;
        float beachW = 7.5f;

        for (int z = 0; z < HeightRes; z++)
        {
            float wz = ((float)z / (HeightRes - 1) - 0.5f) * size;
            for (int x = 0; x < HeightRes; x++)
            {
                float wx = ((float)x / (HeightRes - 1) - 0.5f) * size;
                float dist = Mathf.Sqrt(wx * wx + wz * wz);
                float coastNoise = Mathf.PerlinNoise(wx * 0.07f + 13f, wz * 0.07f + 29f) * 3.4f - 1.7f;
                float effectiveDist = dist + coastNoise;

                float worldY;
                if (effectiveDist <= radius)
                {
                    worldY = 0f;
                    switch (theme)
                    {
                        case IslandTheme.WindHighland:
                            // Bukit Angin: bukit utama tinggi (+6.8m) di timur laut + bukit sekunder di tenggara
                            float hillMain = Mathf.Exp(-((wx - 14f) * (wx - 14f) + (wz - 12f) * (wz - 12f)) / 210f) * 6.8f;
                            float hillSub = Mathf.Exp(-((wx - 10f) * (wx - 10f) + (wz + 14f) * (wz + 14f)) / 180f) * 4.2f;
                            float ridge = Mathf.Exp(-((wx + 4f) * (wx + 4f) + (wz - 16f) * (wz - 16f)) / 150f) * 3.0f;
                            worldY += hillMain + hillSub + ridge + Mathf.PerlinNoise(wx * 0.07f, wz * 0.07f) * 0.6f;
                            // Ratakan area masuk jembatan di barat (wx < -14)
                            if (wx < -12f) worldY *= Mathf.Clamp01((wx + 24f) / 12f);
                            break;

                        case IslandTheme.RiverValley:
                            // Lembah Sungai Hulu: 2 punggung bukit tebing (+7.5m) mengapit lembah sungai di tengah (wz ~ 0)
                            float riverCut = Mathf.Exp(-(wz * wz) / 22f) * 1.1f;
                            float northWall = Mathf.Clamp01((wz - 8f) / 15f) * 7.2f;
                            float southWall = Mathf.Clamp01((-wz - 8f) / 15f) * 6.4f;
                            float westSourceCliff = Mathf.Clamp01((-wx - 14f) / 12f) * 7.5f;
                            worldY += northWall + southWall + westSourceCliff - riverCut;
                            // Ratakan akses jembatan di timur (wx > 14)
                            if (wx > 12f) worldY *= Mathf.Clamp01((24f - wx) / 12f);
                            break;

                        case IslandTheme.CoastalBeach:
                            // Pantai Pesisir: hamparan pasir landai + gumuk pasir lembut + teras hijau di utara
                            float duneE = Mathf.Exp(-((wx - 18f) * (wx - 18f) + (wz - 6f) * (wz - 6f)) / 160f) * 2.2f;
                            float duneW = Mathf.Exp(-((wx + 18f) * (wx + 18f) + (wz - 4f) * (wz - 4f)) / 160f) * 2.0f;
                            worldY += duneE + duneW + Mathf.PerlinNoise(wx * 0.05f + 4f, wz * 0.05f + 9f) * 0.45f;
                            break;

                        case IslandTheme.VolcanicCaldera:
                            // Gunung & Kawah Vulkanik: puncak gunung tinggi (+13.5m) melingkari utara-timur-barat, lantai datar di tengah
                            float rim = Mathf.Clamp01((dist - radius * 0.56f) / (radius * 0.38f));
                            float peakNorth = Mathf.Exp(-((wx) * (wx) + (wz - 24f) * (wz - 24f)) / 240f) * 13.5f;
                            float peakEast = Mathf.Exp(-((wx - 24f) * (wx - 24f) + (wz - 8f) * (wz - 8f)) / 190f) * 9.5f;
                            float peakWest = Mathf.Exp(-((wx + 24f) * (wx + 24f) + (wz - 8f) * (wz - 8f)) / 190f) * 9.5f;
                            float calderaWall = rim * rim * (wz > -4f ? 7.5f : 2.0f);
                            worldY += Mathf.Max(calderaWall, peakNorth + peakEast + peakWest) + Mathf.PerlinNoise(wx * 0.11f, wz * 0.11f) * 0.7f;
                            // Ratakan pintu jembatan di selatan (wz < -18)
                            if (wz < -16f) worldY *= Mathf.Clamp01((wz + 28f) / 12f);
                            break;
                    }
                }
                else
                {
                    float t = Mathf.Clamp01((effectiveDist - radius) / beachW);
                    worldY = Mathf.Lerp(0f, BaseY, t * t * (3f - 2f * t));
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
                    MakeLayer("Z3_LushMoss", new Color(0.24f, 0.58f, 0.28f), new Color(0.18f, 0.48f, 0.22f), 9f),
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
                    secondary = Mathf.Clamp01((dist - 0.30f) * 4f);
                else if (theme == IslandTheme.RiverValley)
                    secondary = Mathf.Clamp01(1f - Mathf.Abs(nz) * 8.5f);
                else if (theme == IslandTheme.CoastalBeach)
                    secondary = Mathf.Clamp01((0.18f - dist) * 5f);
                else
                    secondary = Mathf.Clamp01((dist - 0.24f) * 3.8f);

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

        // 3 Rumah desa perbukitan menghadap jalan masuk
        SpawnFbx(houseFbx, group, t, new Vector3(76f, 0f, 2f), 35f, Vector3.one * 1.05f);
        SpawnFbx(houseFbx, group, t, new Vector3(84f, 0f, -4f), 15f, Vector3.one * 1.0f);
        SpawnFbx(houseFbx, group, t, new Vector3(78f, 0f, 22f), 145f, Vector3.one * 1.0f);

        // Lampu jalan perbukitan
        SpawnFbx(lampFbx, group, t, new Vector3(68f, 0f, 9f), 0f, Vector3.one * 0.9f);
        SpawnFbx(lampFbx, group, t, new Vector3(80f, 0f, 12f), 0f, Vector3.one * 0.9f);

        // Pohon perbukitan tersebar alami di lereng bukit
        Vector3[] trees =
        {
            new Vector3(70f, 0f, 24f), new Vector3(74f, 0f, -10f), new Vector3(88f, 0f, -12f),
            new Vector3(102f, 0f, -8f), new Vector3(112f, 0f, 2f), new Vector3(114f, 0f, 16f),
            new Vector3(108f, 0f, 28f), new Vector3(96f, 0f, 32f), new Vector3(82f, 0f, 30f),
            new Vector3(106f, 0f, 10f), new Vector3(100f, 0f, 24f), new Vector3(90f, 0f, -2f),
            new Vector3(68f, 0f, -4f), new Vector3(116f, 0f, -4f)
        };
        for (int i = 0; i < trees.Length; i++)
        {
            GameObject prefab = (i % 3 == 0 && oakFbx != null) ? oakFbx : (i % 2 == 0 ? treeAFbx : treeBFbx);
            float sc = prefab == oakFbx ? 1.15f : 1.05f + (i % 3) * 0.12f;
            SpawnFbx(prefab, group, t, trees[i], i * 47f, Vector3.one * sc);
        }

        // Batu bukit & tiang bendera angin di puncak bukit
        Vector3[] rocks =
        {
            new Vector3(108f, 0f, 22f), new Vector3(112f, 0f, 24f), new Vector3(104f, 0f, -4f),
            new Vector3(86f, 0f, 28f), new Vector3(72f, 0f, 18f), new Vector3(98f, 0f, -10f)
        };
        for (int i = 0; i < rocks.Length; i++)
            SpawnFbx(rockFbx, group, t, rocks[i], i * 63f, Vector3.one * (1.2f + (i % 3) * 0.4f));

        CreateWindFlag(group, t, new Vector3(108f, 0f, 24f), new Color(0.18f, 0.78f, 0.95f));
        CreateWindFlag(group, t, new Vector3(102f, 0f, -2f), new Color(0.98f, 0.78f, 0.16f));
    }

    static void PopulateZone3SungaiHulu(Transform parent, Terrain t)
    {
        Transform group = CreateSubGroup(parent, "Zona3_Props_SungaiHulu");

        // Aliran air sungai melintang di dasar lembah
        GameObject river = GameObject.CreatePrimitive(PrimitiveType.Cube);
        river.name = "Zona3_SungaiHulu_Water";
        river.transform.SetParent(group, false);
        river.transform.position = new Vector3(-94f, -0.35f, 4f);
        river.transform.localScale = new Vector3(64f, 0.16f, 8.5f);
        Object.DestroyImmediate(river.GetComponent<Collider>());
        river.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_Z3_Water", new Color(0.14f, 0.64f, 0.82f));

        // Air Terjun di tebing barat lembah!
        GameObject waterfall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        waterfall.name = "Zona3_AirTerjun";
        waterfall.transform.SetParent(group, false);
        waterfall.transform.position = new Vector3(-118f, 3.2f, 4f);
        waterfall.transform.localScale = new Vector3(1.6f, 7.2f, 6.2f);
        Object.DestroyImmediate(waterfall.GetComponent<Collider>());
        Material wfMat = CreateSimpleMat("Mat_Z3_Waterfall", new Color(0.58f, 0.88f, 0.98f));
        wfMat.EnableKeyword("_EMISSION");
        wfMat.SetColor("_EmissionColor", new Color(0.25f, 0.55f, 0.70f));
        waterfall.GetComponent<MeshRenderer>().sharedMaterial = wfMat;

        // Busa putih di kaki air terjun
        GameObject foam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        foam.name = "Zona3_BusaAirTerjun";
        foam.transform.SetParent(group, false);
        foam.transform.position = new Vector3(-116f, -0.2f, 4f);
        foam.transform.localScale = new Vector3(7.5f, 0.25f, 7.5f);
        Object.DestroyImmediate(foam.GetComponent<Collider>());
        foam.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_Z3_Foam", new Color(0.88f, 0.96f, 1.0f));

        // Jembatan kayu kecil penyeberangan sungai di tengah lembah
        CreateBridge(group, "Bridge_LembahSungai",
            new Vector3(-86f, 0.45f, -3f), new Vector3(-86f, 0.45f, 11f), 3.6f,
            new Color(0.52f, 0.36f, 0.22f), new Color(0.38f, 0.26f, 0.16f), null);

        // 3 Rumah tepi sungai (utara & selatan sungai)
        SpawnFbx(houseFbx, group, t, new Vector3(-82f, 0f, 14f), 175f, Vector3.one * 1.0f);
        SpawnFbx(houseFbx, group, t, new Vector3(-96f, 0f, 16f), 160f, Vector3.one * 0.95f);
        SpawnFbx(houseFbx, group, t, new Vector3(-84f, 0f, -8f), 10f, Vector3.one * 1.0f);

        // Lampu tepi sungai
        SpawnFbx(lampFbx, group, t, new Vector3(-74f, 0f, 7f), 0f, Vector3.one * 0.9f);
        SpawnFbx(lampFbx, group, t, new Vector3(-86f, 0f, 12f), 0f, Vector3.one * 0.9f);

        // Hutan lembah lebat (16 pohon)
        Vector3[] trees =
        {
            new Vector3(-72f, 0f, 18f), new Vector3(-78f, 0f, 24f), new Vector3(-90f, 0f, 26f),
            new Vector3(-104f, 0f, 22f), new Vector3(-112f, 0f, 18f), new Vector3(-116f, 0f, 12f),
            new Vector3(-74f, 0f, -12f), new Vector3(-82f, 0f, -18f), new Vector3(-94f, 0f, -16f),
            new Vector3(-106f, 0f, -14f), new Vector3(-114f, 0f, -8f), new Vector3(-102f, 0f, 12f),
            new Vector3(-98f, 0f, -8f), new Vector3(-110f, 0f, 26f), new Vector3(-88f, 0f, -22f),
            new Vector3(-70f, 0f, -6f)
        };
        for (int i = 0; i < trees.Length; i++)
        {
            GameObject prefab = (i % 3 == 0 && oakFbx != null) ? oakFbx : (i % 2 == 0 ? treeAFbx : treeBFbx);
            float sc = prefab == oakFbx ? 1.25f : 1.1f + (i % 3) * 0.14f;
            SpawnFbx(prefab, group, t, trees[i], i * 53f, Vector3.one * sc);
        }

        // Batu sungai besar di tebing & tepi air
        Vector3[] rocks =
        {
            new Vector3(-115f, 0f, 9f), new Vector3(-115f, 0f, -1f), new Vector3(-104f, 0f, 9f),
            new Vector3(-92f, 0f, -2f), new Vector3(-78f, 0f, 9f), new Vector3(-108f, 0f, -4f)
        };
        for (int i = 0; i < rocks.Length; i++)
            SpawnFbx(rockFbx, group, t, rocks[i], i * 71f, Vector3.one * (1.4f + (i % 3) * 0.45f));
    }

    static void PopulateZone4Pesisir(Transform parent, Terrain t)
    {
        Transform group = CreateSubGroup(parent, "Zona4_Props_Pesisir");

        // Dermaga kayu pesisir menuju OTEC
        GameObject pier = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pier.name = "Zona4_Dermaga_OTEC";
        pier.transform.SetParent(group, false);
        pier.transform.position = new Vector3(0f, 0.25f, -116f);
        pier.transform.localScale = new Vector3(6.8f, 0.4f, 22f);
        pier.GetComponent<MeshRenderer>().sharedMaterial = CreateSimpleMat("Mat_Z4_Pier", new Color(0.62f, 0.45f, 0.28f));

        // 3 Rumah pesisir / pondok pantai menghadap laut
        SpawnFbx(houseFbx, group, t, new Vector3(-14f, 0f, -76f), 165f, Vector3.one * 0.95f);
        SpawnFbx(houseFbx, group, t, new Vector3(14f, 0f, -76f), 195f, Vector3.one * 0.95f);
        SpawnFbx(houseFbx, group, t, new Vector3(24f, 0f, -86f), 220f, Vector3.one * 0.9f);

        // Lampu dermaga
        SpawnFbx(lampFbx, group, t, new Vector3(-3f, 0f, -106f), 0f, Vector3.one * 0.9f);
        SpawnFbx(lampFbx, group, t, new Vector3(3f, 0f, -106f), 0f, Vector3.one * 0.9f);

        // 12 Pohon Kelapa Tropis di sepanjang pantai!
        Vector3[] palms =
        {
            new Vector3(-22f, 0f, -78f), new Vector3(-26f, 0f, -88f), new Vector3(-24f, 0f, -102f),
            new Vector3(-10f, 0f, -106f), new Vector3(10f, 0f, -106f), new Vector3(24f, 0f, -100f),
            new Vector3(28f, 0f, -84f), new Vector3(22f, 0f, -74f), new Vector3(-8f, 0f, -70f),
            new Vector3(8f, 0f, -70f), new Vector3(-30f, 0f, -94f), new Vector3(30f, 0f, -92f)
        };
        for (int i = 0; i < palms.Length; i++)
            CreatePalmTree(group, t, palms[i], i * 41f);

        // Perahu nelayan kayu di samping dermaga
        CreateFishingBoat(group, new Vector3(8f, -0.55f, -118f), 25f);
        CreateFishingBoat(group, new Vector3(-10f, -0.55f, -114f), -35f);

        // Batu karang pesisir
        Vector3[] rocks =
        {
            new Vector3(-28f, 0f, -104f), new Vector3(28f, 0f, -104f), new Vector3(-20f, 0f, -110f),
            new Vector3(20f, 0f, -110f), new Vector3(-32f, 0f, -86f), new Vector3(32f, 0f, -86f)
        };
        for (int i = 0; i < rocks.Length; i++)
            SpawnFbx(rockFbx, group, t, rocks[i], i * 55f, Vector3.one * (1.3f + (i % 3) * 0.35f));
    }

    static void PopulateZone5KawahVulkanik(Transform parent, Terrain t)
    {
        Transform group = CreateSubGroup(parent, "Zona5_Props_KawahVulkanik");

        // Kolam lava bercahaya di tengah kawah
        GameObject lava = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lava.name = "Zona5_KolamLava";
        lava.transform.SetParent(group, false);
        lava.transform.position = new Vector3(0f, 0.15f, 102f);
        lava.transform.localScale = new Vector3(12f, 0.12f, 12f);
        Object.DestroyImmediate(lava.GetComponent<Collider>());
        Material lavaMat = CreateSimpleMat("Mat_Z5_Lava", new Color(0.98f, 0.34f, 0.08f));
        lavaMat.EnableKeyword("_EMISSION");
        lavaMat.SetColor("_EmissionColor", new Color(1.0f, 0.35f, 0.06f) * 2.0f);
        lava.GetComponent<MeshRenderer>().sharedMaterial = lavaMat;

        // 2 Pos Riset Geotermal (Rumah/Stasiun di pintu selatan kawah)
        SpawnFbx(houseFbx, group, t, new Vector3(-10f, 0f, 74f), 20f, Vector3.one * 0.95f);
        SpawnFbx(houseFbx, group, t, new Vector3(10f, 0f, 74f), -20f, Vector3.one * 0.95f);

        // Lampu pos riset
        SpawnFbx(lampFbx, group, t, new Vector3(-4f, 0f, 70f), 0f, Vector3.one * 0.9f);
        SpawnFbx(lampFbx, group, t, new Vector3(4f, 0f, 70f), 0f, Vector3.one * 0.9f);

        // 14 Batu basal vulkanik besar mengelilingi kawah & puncak gunung
        Material basaltMat = CreateSimpleMat("Mat_Z5_BasaltRock", new Color(0.18f, 0.17f, 0.19f));
        Vector3[] rocks =
        {
            new Vector3(-24f, 0f, 102f), new Vector3(24f, 0f, 102f), new Vector3(-20f, 0f, 118f),
            new Vector3(20f, 0f, 118f), new Vector3(0f, 0f, 126f), new Vector3(-12f, 0f, 124f),
            new Vector3(12f, 0f, 124f), new Vector3(-28f, 0f, 90f), new Vector3(28f, 0f, 90f),
            new Vector3(-8f, 0f, 100f), new Vector3(8f, 0f, 100f), new Vector3(0f, 0f, 112f)
        };
        for (int i = 0; i < rocks.Length; i++)
        {
            GameObject r = SpawnFbx(rockFbx, group, t, rocks[i], i * 49f, Vector3.one * (1.8f + (i % 3) * 0.65f));
            if (r != null)
            {
                foreach (MeshRenderer mr in r.GetComponentsInChildren<MeshRenderer>())
                    mr.sharedMaterial = basaltMat;
            }
        }

        // Beberapa pohon dataran tinggi tahan vulkanik di pintu masuk selatan
        Vector3[] trees =
        {
            new Vector3(-18f, 0f, 72f), new Vector3(18f, 0f, 72f),
            new Vector3(-24f, 0f, 78f), new Vector3(24f, 0f, 78f)
        };
        for (int i = 0; i < trees.Length; i++)
            SpawnFbx(treeAFbx, group, t, trees[i], i * 67f, Vector3.one * 0.95f);
    }

    // ==================== HELPER PROPS & LANDMARK ====================

    static Transform CreateSubGroup(Transform parent, string name)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    static GameObject SpawnFbx(GameObject prefab, Transform parent, Terrain terrain, Vector3 xz, float rotY, Vector3 scale)
    {
        if (prefab == null) return null;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (inst == null) inst = Object.Instantiate(prefab, parent);
        float y = terrain != null ? terrain.SampleHeight(xz) + terrain.transform.position.y : 0f;
        inst.transform.SetPositionAndRotation(new Vector3(xz.x, y, xz.z), Quaternion.Euler(0f, rotY, 0f));
        inst.transform.localScale = scale;
        return inst;
    }

    static void CreatePalmTree(Transform parent, Terrain terrain, Vector3 xz, float rotY)
    {
        float y = terrain != null ? terrain.SampleHeight(xz) + terrain.transform.position.y : 0f;
        GameObject palm = new GameObject("PohonKelapa");
        palm.transform.SetParent(parent, false);
        palm.transform.SetPositionAndRotation(new Vector3(xz.x, y, xz.z), Quaternion.Euler(0f, rotY, 0f));

        Material trunkMat = CreateSimpleMat("Mat_PalmTrunk", new Color(0.48f, 0.34f, 0.20f));
        Material leafMat = CreateSimpleMat("Mat_PalmLeaf", new Color(0.22f, 0.64f, 0.24f));

        // Batang sedikit melengkung (3 segmen)
        for (int s = 0; s < 3; s++)
        {
            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seg.transform.SetParent(palm.transform, false);
            seg.transform.localPosition = new Vector3(s * 0.22f, 0.9f + s * 1.65f, 0f);
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, -6f - s * 4f);
            seg.transform.localScale = new Vector3(0.42f - s * 0.06f, 0.95f, 0.42f - s * 0.06f);
            seg.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;
        }

        // 6 pelepah daun kelapa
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
        float y = terrain != null ? terrain.SampleHeight(xz) + terrain.transform.position.y : 0f;
        GameObject flagRoot = new GameObject("BenderaAngin");
        flagRoot.transform.SetParent(parent, false);
        flagRoot.transform.position = new Vector3(xz.x, y, xz.z);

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
        deck.transform.localPosition = Vector3.zero;
        deck.transform.localScale = new Vector3(width, 0.45f, length);
        deck.GetComponent<MeshRenderer>().sharedMaterial = deckMat;

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = side < 0 ? "Rail_Left" : "Rail_Right";
            rail.transform.SetParent(bridge.transform, false);
            rail.transform.localPosition = new Vector3(side * (width * 0.5f - 0.15f), 0.72f, 0f);
            rail.transform.localScale = new Vector3(0.22f, 0.95f, length);
            rail.GetComponent<MeshRenderer>().sharedMaterial = railMat;
        }

        if (!string.IsNullOrEmpty(signTitle))
        {
            GameObject sign = new GameObject("SignLabel", typeof(RectTransform), typeof(TextMeshPro), typeof(BillboardText));
            sign.transform.SetParent(bridge.transform, false);
            sign.transform.localPosition = new Vector3(0f, 3.2f, -length * 0.35f);
            TextMeshPro tmp = sign.GetComponent<TextMeshPro>();
            tmp.text = signTitle;
            tmp.fontSize = 4.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.95f, 0.76f);
            tmp.rectTransform.sizeDelta = new Vector2(12f, 2f);
        }
    }

    static void RepositionZoneGates()
    {
        ZoneGate[] gates = Object.FindObjectsOfType<ZoneGate>(true);
        foreach (ZoneGate gate in gates)
        {
            string n = gate.gameObject.name;
            if (n.Contains("Zona 2"))
                gate.transform.SetPositionAndRotation(new Vector3(38f, 0.6f, 12f), Quaternion.Euler(0f, 90f, 0f));
            else if (n.Contains("Zona 3"))
                gate.transform.SetPositionAndRotation(new Vector3(-38f, 0.6f, 4f), Quaternion.Euler(0f, 90f, 0f));
            else if (n.Contains("Zona 4"))
                gate.transform.SetPositionAndRotation(new Vector3(0f, 0.6f, -38f), Quaternion.Euler(0f, 0f, 0f));
            else if (n.Contains("Zona 5"))
                gate.transform.SetPositionAndRotation(new Vector3(0f, 0.6f, 38f), Quaternion.Euler(0f, 0f, 0f));
        }
    }

    static void RepositionSitesToThemedIslands(Terrain z2, Terrain z3, Terrain z4, Terrain z5)
    {
        Terrain z1 = Terrain.activeTerrains.FirstOrDefault(t => t != null && t.name == "Island_Terrain");

        PilotSiteController[] pilots = Object.FindObjectsOfType<PilotSiteController>(true);
        foreach (PilotSiteController p in pilots)
        {
            string id = (p.techNodeId ?? "").ToLowerInvariant();
            if (id.Contains("perovskite") || id.Contains("tandem") || p.requiredZoneId == 1)
                SnapToTerrain(p.transform, z1, new Vector3(14f, 0f, -14f));
            else if (id.Contains("awe") || id.Contains("kite") || p.requiredZoneId == 2)
                SnapToTerrain(p.transform, z2, new Vector3(106f, 0f, 18f));
            else if (id.Contains("gelombang") || id.Contains("wave"))
                SnapToTerrain(p.transform, z4, new Vector3(-16f, 0f, -104f));
            else if (id.Contains("osmotik") || id.Contains("osmotic"))
                SnapToTerrain(p.transform, z4, new Vector3(16f, 0f, -104f));
            else if (id.Contains("egs") || p.requiredZoneId == 5)
                SnapToTerrain(p.transform, z5, new Vector3(16f, 0f, 108f));
        }

        Zone5GeothermalSite geoSite = Object.FindObjectOfType<Zone5GeothermalSite>(true);
        if (geoSite != null)
        {
            SnapToTerrain(geoSite.transform, z5, new Vector3(-16f, 0f, 88f));
        }

        EndgameResearchSite[] researchSites = Object.FindObjectsOfType<EndgameResearchSite>(true);
        foreach (EndgameResearchSite r in researchSites)
        {
            switch (r.kind)
            {
                case EndgameSiteKind.Otec:
                    r.transform.position = new Vector3(0f, 0.55f, -122f);
                    break;
                case EndgameSiteKind.Sbsp:
                    SnapToTerrain(r.transform, z5, new Vector3(-16f, 0f, 114f));
                    break;
                case EndgameSiteKind.Fusi:
                    SnapToTerrain(r.transform, z5, new Vector3(16f, 0f, 114f));
                    break;
            }
        }
    }

    static void SnapToTerrain(Transform tr, Terrain terrain, Vector3 xz)
    {
        float y = 0f;
        if (terrain != null)
            y = terrain.SampleHeight(xz) + terrain.transform.position.y;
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
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.color = color;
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
