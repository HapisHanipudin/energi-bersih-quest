#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VillageTycoonSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/VillageTycoon.unity";
    private const string MaterialFolder = "Assets/Materials/System";

    [MenuItem("Tools/Energi Bersih Quest/Build Playable System Scene")]
    public static void BuildPlayableSystemScene()
    {
        TMP_FontAsset tmpFont = FindDefaultTmpFont();
        if (tmpFont == null)
        {
            bool openImporter = EditorUtility.DisplayDialog(
                "Import TMP Essential Resources",
                "TextMeshPro Essential Resources belum terpasang di project ini.\n\n" +
                "Silakan klik:\nWindow > TextMeshPro > Import TMP Essential Resources\n\n" +
                "Setelah selesai import, jalankan ulang menu:\nTools > Energi Bersih Quest > Build Playable System Scene",
                "Buka Menu TMP",
                "Tetap Lanjutkan Tanpa Font"
            );

            if (openImporter)
            {
                EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
                return;
            }
        }

        if (File.Exists(ScenePath))
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "Timpa Scene Prototype?",
                $"File '{ScenePath}' sudah ada.\nApakah kamu ingin membuatnya ulang dari awal?",
                "Buat Ulang",
                "Batal"
            );
            if (!overwrite) return;
        }

        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Materials
        Material matGrass = GetOrCreateMaterial("Mat_IslandGrass", new Color(0.28f, 0.56f, 0.28f), 0f, 0.15f);
        Material matPath = GetOrCreateMaterial("Mat_VillagePath", new Color(0.62f, 0.56f, 0.45f), 0f, 0.1f);
        Material matWater = GetOrCreateMaterial("Mat_Water", new Color(0.14f, 0.48f, 0.72f), 0.1f, 0.75f);
        Material matHill = GetOrCreateMaterial("Mat_Hill", new Color(0.32f, 0.52f, 0.26f), 0f, 0.1f);
        Material matWood = GetOrCreateMaterial("Mat_Wood", new Color(0.48f, 0.31f, 0.18f), 0f, 0.2f);
        Material matHouseWall = GetOrCreateMaterial("Mat_HouseWall", new Color(0.86f, 0.83f, 0.76f), 0f, 0.15f);
        Material matHouseRoof = GetOrCreateMaterial("Mat_HouseRoof", new Color(0.65f, 0.26f, 0.2f), 0f, 0.2f);
        Material matMetal = GetOrCreateMaterial("Mat_Metal", new Color(0.75f, 0.78f, 0.82f), 0.65f, 0.6f);
        Material matDarkMetal = GetOrCreateMaterial("Mat_DarkMetal", new Color(0.26f, 0.28f, 0.3f), 0.5f, 0.35f);
        Material matSolarBlue = GetOrCreateMaterial("Mat_SolarBlue", new Color(0.08f, 0.24f, 0.58f), 0.75f, 0.85f);
        Material matBatteryGlow = GetOrCreateMaterial("Mat_BatteryGlow", new Color(0.18f, 0.9f, 0.42f), 0.2f, 0.7f, new Color(0.1f, 0.65f, 0.25f));
        Material matOrbGlow = GetOrCreateMaterial("Mat_EnergyOrb", new Color(0.2f, 0.92f, 1f), 0.2f, 0.9f, new Color(0.15f, 0.75f, 0.95f));
        Material matPadBase = GetOrCreateMaterial("Mat_PadBase", Color.white, 0.1f, 0.4f);
        Material matCoalBody = GetOrCreateMaterial("Mat_CoalPlant", new Color(0.32f, 0.32f, 0.35f), 0.2f, 0.2f);
        Material matMonument = GetOrCreateMaterial("Mat_CleanMonument", new Color(0.2f, 0.85f, 0.52f), 0.3f, 0.8f, new Color(0.1f, 0.55f, 0.32f));

        // 1. Lighting & Atmosphere
        GameObject lightingRoot = new GameObject("--- LIGHTING & SYSTEMS ---");
        GameObject sunObj = new GameObject("Directional Light");
        sunObj.transform.SetParent(lightingRoot.transform);
        sunObj.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        Light sunLight = sunObj.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sunLight.shadows = LightShadows.Soft;
        sunLight.color = new Color(0.55f, 0.55f, 0.6f);
        sunLight.intensity = 0.55f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.45f, 0.48f, 0.5f);
        RenderSettings.fogDensity = 0.018f;

        // 2. Environment Blockout (Design Team Slot)
        GameObject envRoot = new GameObject("Environment_DesignSlot");
        BuildIslandBlockout(envRoot.transform, matGrass, matPath, matWater, matHill, matWood);

        Light[] zone1Lights = BuildVillageZone(envRoot.transform, "Village_Zone1", new Vector3(-6f, 0f, 18f), 2, matHouseWall, matHouseRoof, matDarkMetal);
        Light[] zone2Lights = BuildVillageZone(envRoot.transform, "Village_Zone2", new Vector3(12f, 0f, 18f), 2, matHouseWall, matHouseRoof, matDarkMetal);
        Light[] zone3Lights = BuildVillageZone(envRoot.transform, "Village_Zone3", new Vector3(16f, 0f, -15f), 2, matHouseWall, matHouseRoof, matDarkMetal);

        // 3. Player
        GameObject playerObj = new GameObject("Player");
        playerObj.tag = "Player";
        playerObj.transform.position = new Vector3(0f, 0.1f, -8f);
        playerObj.transform.rotation = Quaternion.identity;

        CharacterController cc = playerObj.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.5f;
        cc.center = new Vector3(0f, 1f, 0f);
        cc.slopeLimit = 45f;
        cc.stepOffset = 0.4f;

        PlayerController playerController = playerObj.AddComponent<PlayerController>();

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.SetParent(playerObj.transform);
        camObj.transform.localPosition = new Vector3(0f, 2.35f, -4.1f);
        camObj.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
        Camera cam = camObj.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        camObj.AddComponent<AudioListener>();
        playerController.cameraTransform = camObj.transform;

        // 4. Structures (Custom Primitives with Design Swap Containers)
        GameObject structuresRoot = new GameObject("Tycoon_Structures");
        GameObject solarPlant = BuildSolarPlant(structuresRoot.transform, new Vector3(0f, 0f, 13f), matMetal, matSolarBlue);
        GameObject windTurbine = BuildWindTurbine(structuresRoot.transform, new Vector3(22f, 2.5f, 16f), matMetal, matDarkMetal);
        GameObject microHydro = BuildMicroHydro(structuresRoot.transform, new Vector3(-16f, 0f, 10f), matHouseWall, matWood, matMetal);
        GameObject smartGrid = BuildSmartGrid(structuresRoot.transform, new Vector3(16f, 0f, -6f), matDarkMetal, matBatteryGlow, tmpFont);
        GameObject cleanMonument = BuildCleanMonument(structuresRoot.transform, new Vector3(-12f, 0f, -19f), matMetal, matMonument, tmpFont);

        ParticleSystem[] coalSmokes;
        BuildCoalPlant(structuresRoot.transform, new Vector3(-20f, 0f, -22f), matCoalBody, matDarkMetal, out coalSmokes);

        solarPlant.SetActive(false);
        windTurbine.SetActive(false);
        microHydro.SetActive(false);
        smartGrid.SetActive(false);
        cleanMonument.SetActive(false);

        // 5. Tycoon Gameplay Pads & Orbs
        GameObject gameplayRoot = new GameObject("Tycoon_Gameplay");
        BuildCollectorPad(gameplayRoot.transform, new Vector3(0f, 0f, 0f), matPadBase, tmpFont);

        GameObject pad1Obj = BuildBuyPad(
            gameplayRoot.transform, "Pad_1_PanelSurya", new Vector3(0f, 0f, 6f),
            "Panel Surya #1", EnergyType.Solar, 100, 20, 15f,
            "Panel Surya mengubah cahaya matahari menjadi listrik bersih tanpa emisi karbon (SDG 7).",
            "Langkah 2: Kumpulkan EcoCoin di Collector atau ambil Energy Orb, lalu bangun Menara Turbin Angin di bukit timur!",
            solarPlant, null, null, matPadBase, tmpFont);

        GameObject pad2Obj = BuildBuyPad(
            gameplayRoot.transform, "Pad_2_TurbinAngin", new Vector3(14f, 0f, 10f),
            "Menara Turbin Angin", EnergyType.Wind, 140, 30, 20f,
            "Turbin angin memanfaatkan energi kinetik angin Depok. Kecepatan putarnya mengikuti data angin realtime!",
            "Langkah 3: Seberangi jembatan ke sungai barat dan bangun Kincir Mikrohidro!",
            windTurbine, zone1Lights, null, matPadBase, tmpFont);

        GameObject pad3Obj = BuildBuyPad(
            gameplayRoot.transform, "Pad_3_Mikrohidro", new Vector3(-10f, 0f, 8f),
            "Kincir Mikrohidro", EnergyType.Hydro, 220, 40, 20f,
            "PLTMH (Mikrohidro) menghasilkan listrik stabil 24 jam dari aliran air sungai desa tanpa polusi.",
            "Langkah 4: Bangun Gardu Pintar & Baterai di sisi tenggara untuk menyalakan seluruh desa!",
            microHydro, zone2Lights, null, matPadBase, tmpFont);

        GameObject pad4Obj = BuildBuyPad(
            gameplayRoot.transform, "Pad_4_GarduPintar", new Vector3(10f, 0f, -3f),
            "Gardu Pintar & Baterai", EnergyType.General, 320, 50, 20f,
            "Smart Grid & Baterai menyimpan kelebihan daya surya/angin agar listrik desa tetap menyala saat mendung atau malam.",
            "Langkah Final: Kumpulkan 420 EcoCoin lalu nonaktifkan PLTU Fosil di barat daya untuk mencapai 100% Energi Bersih!",
            smartGrid, zone3Lights, null, matPadBase, tmpFont);

        GameObject pad5Obj = BuildBuyPad(
            gameplayRoot.transform, "Pad_5_MatikanPLTU", new Vector3(-12f, 0f, -13f),
            "Matikan PLTU Fosil (Final)", EnergyType.General, 420, 60, 25f,
            "Selamat! PLTU batu bara resmi dimatikan. Desa kini 100% bertenaga energi bersih dan terjangkau (SDG 7)!",
            "Misi SDG 7 selesai! Desa telah mencapai 100% Energi Bersih.",
            cleanMonument, null, coalSmokes, matPadBase, tmpFont);

        // Wire progressive unlock chain: 1 -> 2 -> 3 -> 4 -> 5
        pad1Obj.GetComponent<TycoonBuyPad>().nextPadsToReveal = new[] { pad2Obj };
        pad2Obj.GetComponent<TycoonBuyPad>().nextPadsToReveal = new[] { pad3Obj };
        pad3Obj.GetComponent<TycoonBuyPad>().nextPadsToReveal = new[] { pad4Obj };
        pad4Obj.GetComponent<TycoonBuyPad>().nextPadsToReveal = new[] { pad5Obj };

        pad1Obj.SetActive(true);
        pad2Obj.SetActive(false);
        pad3Obj.SetActive(false);
        pad4Obj.SetActive(false);
        pad5Obj.SetActive(false);

        // 6 Energy Orbs (+25 EcoCoin each = 150 bonus)
        GameObject orbsRoot = new GameObject("EnergyOrbs");
        orbsRoot.transform.SetParent(gameplayRoot.transform);
        Vector3[] orbPositions =
        {
            new Vector3(-4.5f, 1.2f, 3f),
            new Vector3(7f, 1.2f, 6f),
            new Vector3(18f, 3.6f, 14f),
            new Vector3(-11f, 1.2f, 14f),
            new Vector3(11f, 1.2f, -10f),
            new Vector3(-9f, 1.2f, -10f)
        };
        for (int i = 0; i < orbPositions.Length; i++)
        {
            BuildEnergyOrb(orbsRoot.transform, $"EnergyOrb_{i + 1}", orbPositions[i], matOrbGlow);
        }

        // 6. HUD Canvas & EventSystem
        HUDManager hudManager = BuildHUDCanvas(tmpFont);
        BuildEventSystem();

        // 7. GameManager (TycoonManager + WeatherService + AudioSource)
        GameObject gmObj = new GameObject("GameManager");
        gmObj.transform.SetParent(lightingRoot.transform);
        AudioSource sfxSource = gmObj.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        TycoonManager tycoon = gmObj.AddComponent<TycoonManager>();
        tycoon.ecoCoins = 100;
        tycoon.totalBuildsTarget = 5;
        tycoon.sunLight = sunLight;
        tycoon.hudManager = hudManager;
        tycoon.playerController = playerController;
        tycoon.sfxSource = sfxSource;

        WeatherService weather = gmObj.AddComponent<WeatherService>();
        weather.autoDetectUserLocation = true;
        weather.locationName = "Mendeteksi Lokasi...";
        weather.timeoutSeconds = 5;

        ModelIntegrator.Apply();
        HudStyler.Restyle();
        AudioWiring.Wire();
        SceneAutoUpgrader.ApplyAllUpdatesToOpenScene(saveScene: false);

        // Save Scene & Add to Build Settings
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        RegisterSceneInBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[Energi Bersih Quest] Scene prototype berhasil dibuat di '{ScenePath}' dan didaftarkan ke Build Settings! Tekan Play untuk uji coba.");
        EditorUtility.DisplayDialog(
            "System Scene Siap!",
            $"Scene '{ScenePath}' berhasil dibuat lengkap dengan:\n" +
            "- Player FPS + Safety Respawn\n" +
            "- GameManager (TycoonManager + WeatherService Depok)\n" +
            "- Collector Pad + 5 Sequential Buy Pad + 6 Energy Orbs\n" +
            "- 6 Struktur Primitif Buatan Sendiri + Lampu Desa + Asap PLTU\n" +
            "- HUD Canvas + Toast Edukasi + Victory Panel + Tombol Restart\n\n" +
            "Langsung tekan tombol PLAY di Unity untuk mengetes alur 0% -> 100%!",
            "Oke, Siap!"
        );
    }

    [MenuItem("Tools/Energi Bersih Quest/Validate Current Scene Wiring")]
    public static void ValidateCurrentScene()
    {
        List<string> issues = new List<string>();

        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            issues.Add("Tidak ada GameObject dengan Tag 'Player'.");
        }
        else
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc == null) issues.Add("Player tidak memiliki komponen PlayerController.");
            else if (pc.cameraTransform == null) issues.Add("PlayerController.cameraTransform belum diisi.");
            if (player.GetComponent<CharacterController>() == null) issues.Add("Player tidak memiliki CharacterController.");
        }

        TycoonManager tm = Object.FindObjectOfType<TycoonManager>();
        if (tm == null)
        {
            issues.Add("TycoonManager tidak ditemukan di scene.");
        }
        else
        {
            if (tm.hudManager == null) issues.Add("TycoonManager.hudManager belum dihubungkan.");
            if (tm.playerController == null) issues.Add("TycoonManager.playerController belum dihubungkan.");
            if (tm.sunLight == null) issues.Add("TycoonManager.sunLight belum dihubungkan.");
        }

        if (Object.FindObjectOfType<WeatherService>() == null)
            issues.Add("WeatherService tidak ditemukan di scene.");

        if (Object.FindObjectOfType<EnergyCollectorPad>() == null)
            issues.Add("EnergyCollectorPad tidak ditemukan di scene.");

        TycoonBuyPad[] pads = Resources.FindObjectsOfTypeAll<TycoonBuyPad>();
        int scenePads = 0;
        float totalClean = 0f;
        foreach (TycoonBuyPad pad in pads)
        {
            if (!pad.gameObject.scene.IsValid()) continue;
            scenePads++;
            totalClean += pad.cleanEnergyBonus;
            if (pad.objectToUnlock == null)
                issues.Add($"BuyPad '{pad.name}' belum memiliki objectToUnlock.");
            Collider col = pad.GetComponent<Collider>();
            if (col == null || !col.isTrigger)
                issues.Add($"BuyPad '{pad.name}' harus memiliki Collider dengan IsTrigger = true.");
        }
        if (scenePads == 0) issues.Add("Tidak ada TycoonBuyPad di scene.");
        if (scenePads > 0 && Mathf.Abs(totalClean - 100f) > 0.1f)
            issues.Add($"Total cleanEnergyBonus semua BuyPad adalah {totalClean}% (idealnya 100%).");

        if (EditorBuildSettings.scenes.Length == 0)
            issues.Add("EditorBuildSettings belum memiliki scene (tombol Restart butuh scene terdaftar).");

        if (FindDefaultTmpFont() == null)
            issues.Add("TMP Essential Resources belum di-import (teks TMP bisa tidak muncul).");

        if (issues.Count == 0)
        {
            Debug.Log($"[Validate] SEMUA LOLOS! ({scenePads} BuyPads, total energi bersih {totalClean}%).");
            EditorUtility.DisplayDialog("Validasi Lolos", $"Semua wiring sistem valid! ({scenePads} BuyPad, total {totalClean}% energi bersih).", "Mantap");
        }
        else
        {
            string report = string.Join("\n- ", issues);
            Debug.LogWarning("[Validate] Ditemukan masalah:\n- " + report);
            EditorUtility.DisplayDialog("Validasi Menemukan Masalah", "- " + report, "OK");
        }
    }

    // ===================== ENVIRONMENT =====================

    private static void BuildIslandBlockout(
        Transform parent, Material matGrass, Material matPath, Material matWater, Material matHill, Material matWood)
    {
        // Ocean
        CreatePrimitive(PrimitiveType.Plane, "Ocean_Water", parent, new Vector3(0f, -1.2f, 0f), new Vector3(24f, 1f, 24f), matWater, false);

        // Main Island Ground (80x80)
        CreatePrimitive(PrimitiveType.Cube, "Island_Base", parent, new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), matGrass, true);

        // Central Hub Plaza
        CreatePrimitive(PrimitiveType.Cylinder, "PosPusat_Plaza", parent, new Vector3(0f, 0.02f, 0f), new Vector3(12f, 0.05f, 12f), matPath, false);

        // Paths connecting landmarks
        CreatePrimitive(PrimitiveType.Cube, "Path_North", parent, new Vector3(0f, 0.03f, 8f), new Vector3(3.5f, 0.04f, 16f), matPath, false);
        CreatePrimitive(PrimitiveType.Cube, "Path_East", parent, new Vector3(10f, 0.03f, 5f), new Vector3(16f, 0.04f, 3.2f), matPath, false);
        CreatePrimitive(PrimitiveType.Cube, "Path_West", parent, new Vector3(-8f, 0.03f, 4f), new Vector3(16f, 0.04f, 3.2f), matPath, false);
        CreatePrimitive(PrimitiveType.Cube, "Path_SouthWest", parent, new Vector3(-6f, 0.03f, -8f), new Vector3(3.2f, 0.04f, 16f), matPath, false);

        // Wind Hill (east-northeast) with walkable ramp
        GameObject hillGroup = new GameObject("WindHill_Blockout");
        hillGroup.transform.SetParent(parent);
        CreatePrimitive(PrimitiveType.Cube, "Hill_Plateau", hillGroup.transform, new Vector3(22f, 1.25f, 16f), new Vector3(12f, 2.5f, 12f), matHill, true);
        GameObject ramp = CreatePrimitive(PrimitiveType.Cube, "Hill_Ramp", hillGroup.transform, new Vector3(13.2f, 1.15f, 16f), new Vector3(8.0f, 0.4f, 5f), matHill, true);
        ramp.transform.rotation = Quaternion.Euler(0f, 0f, 18f);

        // River & Bridge (west side)
        GameObject riverGroup = new GameObject("River_Blockout");
        riverGroup.transform.SetParent(parent);
        CreatePrimitive(PrimitiveType.Cube, "River_Water", riverGroup.transform, new Vector3(-16f, 0.06f, 4f), new Vector3(5.5f, 0.1f, 76f), matWater, false);
        CreatePrimitive(PrimitiveType.Cube, "River_Bridge", riverGroup.transform, new Vector3(-16f, 0.25f, 4f), new Vector3(7.5f, 0.35f, 4f), matWood, true);

        // Invisible Island Boundaries (prevent player falling off)
        GameObject bounds = new GameObject("Invisible_IslandWalls");
        bounds.transform.SetParent(parent);
        CreateInvisibleWall(bounds.transform, "Wall_North", new Vector3(0f, 4f, 39f), new Vector3(80f, 8f, 1f));
        CreateInvisibleWall(bounds.transform, "Wall_South", new Vector3(0f, 4f, -39f), new Vector3(80f, 8f, 1f));
        CreateInvisibleWall(bounds.transform, "Wall_East", new Vector3(39f, 4f, 0f), new Vector3(1f, 8f, 80f));
        CreateInvisibleWall(bounds.transform, "Wall_West", new Vector3(-39f, 4f, 0f), new Vector3(1f, 8f, 80f));
    }

    private static Light[] BuildVillageZone(
        Transform parent, string zoneName, Vector3 origin, int houseCount,
        Material matWall, Material matRoof, Material matPole)
    {
        GameObject zone = new GameObject(zoneName);
        zone.transform.SetParent(parent);
        List<Light> lights = new List<Light>();

        for (int i = 0; i < houseCount; i++)
        {
            Vector3 pos = origin + new Vector3(i * 7f, 0f, (i % 2) * 3f);
            GameObject house = new GameObject($"House_{i + 1}");
            house.transform.SetParent(zone.transform);
            house.transform.position = pos;

            GameObject visuals = new GameObject("Visuals");
            visuals.transform.SetParent(house.transform, false);
            CreatePrimitive(PrimitiveType.Cube, "Walls", visuals.transform, new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 4f), matWall, true);
            GameObject roof = CreatePrimitive(PrimitiveType.Cube, "Roof", visuals.transform, new Vector3(0f, 3.4f, 0f), new Vector3(4.6f, 0.9f, 4.6f), matRoof, true);
            roof.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            // Street Lamp beside each house (OFF initially, turned on by BuyPad)
            GameObject lamp = new GameObject($"StreetLamp_{i + 1}");
            lamp.transform.SetParent(house.transform, false);
            lamp.transform.localPosition = new Vector3(2.8f, 0f, -2.2f);
            CreatePrimitive(PrimitiveType.Cylinder, "Pole", lamp.transform, new Vector3(0f, 2f, 0f), new Vector3(0.18f, 2f, 0.18f), matPole, true);
            GameObject bulb = CreatePrimitive(PrimitiveType.Sphere, "Bulb", lamp.transform, new Vector3(0f, 4.1f, 0f), Vector3.one * 0.45f, matWall, false);
            Light pt = bulb.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1f, 0.92f, 0.65f);
            pt.intensity = 2.5f;
            pt.range = 14f;
            pt.enabled = false;
            lights.Add(pt);
        }

        return lights.ToArray();
    }

    // ===================== CUSTOM STRUCTURES =====================

    private static GameObject BuildSolarPlant(Transform parent, Vector3 pos, Material matMetal, Material matSolar)
    {
        GameObject root = new GameObject("PanelSurya_Custom");
        root.transform.SetParent(parent);
        root.transform.position = pos;

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(root.transform, false);

        for (int i = -1; i <= 1; i++)
        {
            GameObject unit = new GameObject($"SolarUnit_{i + 2}");
            unit.transform.SetParent(visuals.transform, false);
            unit.transform.localPosition = new Vector3(i * 3.5f, 0f, 0f);

            CreatePrimitive(PrimitiveType.Cylinder, "Pole", unit.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.22f, 0.9f, 0.22f), matMetal, true);
            GameObject frame = CreatePrimitive(PrimitiveType.Cube, "PanelFrame", unit.transform, new Vector3(0f, 1.9f, 0f), new Vector3(2.6f, 0.12f, 1.7f), matMetal, true);
            frame.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            GameObject cells = CreatePrimitive(PrimitiveType.Cube, "SolarCells", frame.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.92f, 0.35f, 0.92f), matSolar, false);
            cells.name = "SolarCells";
        }
        return root;
    }

    private static GameObject BuildWindTurbine(Transform parent, Vector3 pos, Material matMetal, Material matDark)
    {
        GameObject root = new GameObject("TurbinAngin_Custom");
        root.transform.SetParent(parent);
        root.transform.position = pos;

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(root.transform, false);

        CreatePrimitive(PrimitiveType.Cylinder, "Tower", visuals.transform, new Vector3(0f, 5.5f, 0f), new Vector3(0.75f, 5.5f, 0.75f), matMetal, true);
        CreatePrimitive(PrimitiveType.Cube, "Nacelle", visuals.transform, new Vector3(0f, 11.2f, -0.3f), new Vector3(1.1f, 1.1f, 2.2f), matDark, true);

        GameObject rotorPivot = new GameObject("RotorPivot");
        rotorPivot.transform.SetParent(visuals.transform, false);
        rotorPivot.transform.localPosition = new Vector3(0f, 11.2f, -1.5f);

        Rotate rot = rotorPivot.AddComponent<Rotate>();
        rot.rotationAxis = Vector3.forward;
        rot.rotationSpeed = 120f;
        rot.scaleWithWindSpeed = true;

        CreatePrimitive(PrimitiveType.Sphere, "Hub", rotorPivot.transform, Vector3.zero, Vector3.one * 0.8f, matMetal, false);
        for (int i = 0; i < 3; i++)
        {
            GameObject bladeHolder = new GameObject($"BladeHolder_{i + 1}");
            bladeHolder.transform.SetParent(rotorPivot.transform, false);
            bladeHolder.transform.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
            CreatePrimitive(PrimitiveType.Cube, "Blade", bladeHolder.transform, new Vector3(0f, 2.4f, 0f), new Vector3(0.32f, 4.4f, 0.1f), matMetal, false);
        }

        return root;
    }

    private static GameObject BuildMicroHydro(Transform parent, Vector3 pos, Material matHouse, Material matWood, Material matMetal)
    {
        GameObject root = new GameObject("Mikrohidro_Custom");
        root.transform.SetParent(parent);
        root.transform.position = pos;

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(root.transform, false);

        CreatePrimitive(PrimitiveType.Cube, "TurbineHouse", visuals.transform, new Vector3(2.8f, 1.3f, 0f), new Vector3(3.2f, 2.6f, 3.6f), matHouse, true);

        GameObject wheelPivot = new GameObject("WheelPivot");
        wheelPivot.transform.SetParent(visuals.transform, false);
        wheelPivot.transform.localPosition = new Vector3(0f, 1.3f, 0f);

        Rotate rot = wheelPivot.AddComponent<Rotate>();
        rot.rotationAxis = Vector3.right;
        rot.rotationSpeed = 100f;
        rot.scaleWithWindSpeed = false;

        GameObject axle = CreatePrimitive(PrimitiveType.Cylinder, "Axle", wheelPivot.transform, new Vector3(0.8f, 0f, 0f), new Vector3(0.35f, 1.4f, 0.35f), matMetal, false);
        axle.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        for (int i = 0; i < 6; i++)
        {
            GameObject paddleHolder = new GameObject($"Paddle_{i + 1}");
            paddleHolder.transform.SetParent(wheelPivot.transform, false);
            paddleHolder.transform.localRotation = Quaternion.Euler(i * 60f, 0f, 0f);
            CreatePrimitive(PrimitiveType.Cube, "Blade", paddleHolder.transform, new Vector3(0f, 1.25f, 0f), new Vector3(1.1f, 0.8f, 0.15f), matWood, false);
        }

        return root;
    }

    private static GameObject BuildSmartGrid(Transform parent, Vector3 pos, Material matDark, Material matGlow, TMP_FontAsset font)
    {
        GameObject root = new GameObject("GarduPintar_Custom");
        root.transform.SetParent(parent);
        root.transform.position = pos;

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(root.transform, false);

        CreatePrimitive(PrimitiveType.Cube, "SubstationBuilding", visuals.transform, new Vector3(0f, 1.6f, 0f), new Vector3(5f, 3.2f, 3.8f), matDark, true);
        for (int i = -1; i <= 1; i++)
        {
            CreatePrimitive(PrimitiveType.Cylinder, $"BatteryUnit_{i + 2}", visuals.transform, new Vector3(i * 1.4f, 1.2f, 2.6f), new Vector3(0.9f, 1.2f, 0.9f), matGlow, true);
        }

        CreateFloating3DLabel(visuals.transform, "StatusSign", new Vector3(0f, 4.2f, 0f), "<b>SMART GRID</b>\n<color=#80FFAA>AKTIF</color>", 4.5f, font);
        return root;
    }

    private static GameObject BuildCleanMonument(Transform parent, Vector3 pos, Material matMetal, Material matGlow, TMP_FontAsset font)
    {
        GameObject root = new GameObject("Monumen_EnergiBersih");
        root.transform.SetParent(parent);
        root.transform.position = pos;

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(root.transform, false);

        CreatePrimitive(PrimitiveType.Cylinder, "Pedestal", visuals.transform, new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 0.5f, 3.2f), matMetal, true);
        CreatePrimitive(PrimitiveType.Sphere, "CleanCore", visuals.transform, new Vector3(0f, 2.5f, 0f), Vector3.one * 1.8f, matGlow, false);
        CreateFloating3DLabel(visuals.transform, "Sign", new Vector3(0f, 4.5f, 0f), "<b>SDG 7 TERCAPAI</b>\n<color=#80FFAA>100% ENERGI BERSIH</color>", 5f, font);
        return root;
    }

    private static void BuildCoalPlant(Transform parent, Vector3 pos, Material matCoal, Material matDark, out ParticleSystem[] smokes)
    {
        GameObject root = new GameObject("PLTU_Fosil_Custom");
        root.transform.SetParent(parent);
        root.transform.position = pos;

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(root.transform, false);

        CreatePrimitive(PrimitiveType.Cube, "FactoryMain", visuals.transform, new Vector3(0f, 2.5f, 0f), new Vector3(8f, 5f, 6f), matCoal, true);
        CreatePrimitive(PrimitiveType.Cylinder, "Chimney_1", visuals.transform, new Vector3(-2f, 6.5f, 0f), new Vector3(1.4f, 4f, 1.4f), matDark, true);
        CreatePrimitive(PrimitiveType.Cylinder, "Chimney_2", visuals.transform, new Vector3(2f, 6.5f, 0f), new Vector3(1.4f, 4f, 1.4f), matDark, true);

        smokes = new[]
        {
            CreateSmokeEmitter(root.transform, "CoalSmoke_1", new Vector3(-2f, 10.6f, 0f)),
            CreateSmokeEmitter(root.transform, "CoalSmoke_2", new Vector3(2f, 10.6f, 0f))
        };
    }

    private static ParticleSystem CreateSmokeEmitter(Transform parent, string name, Vector3 localPos)
    {
        GameObject smokeObj = new GameObject(name);
        smokeObj.transform.SetParent(parent, false);
        smokeObj.transform.localPosition = localPos;
        smokeObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem ps = smokeObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 4.5f;
        main.startSpeed = 2.4f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
        main.startColor = new Color(0.24f, 0.24f, 0.26f, 0.72f);
        main.maxParticles = 120;

        var emission = ps.emission;
        emission.rateOverTime = 16f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.5f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));

        ParticleSystemRenderer psr = smokeObj.GetComponent<ParticleSystemRenderer>();
        Material defaultParticle = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        if (defaultParticle != null)
        {
            psr.sharedMaterial = defaultParticle;
        }

        return ps;
    }

    // ===================== PADS & ORBS =====================

    private static void BuildCollectorPad(Transform parent, Vector3 pos, Material matBase, TMP_FontAsset font)
    {
        GameObject padObj = new GameObject("EnergyCollectorPad");
        padObj.transform.SetParent(parent);
        padObj.transform.position = pos;

        BoxCollider trigger = padObj.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(3.4f, 2.2f, 3.4f);
        trigger.center = new Vector3(0f, 1.1f, 0f);

        GameObject plate = CreatePrimitive(PrimitiveType.Cube, "PadPlate", padObj.transform, new Vector3(0f, 0.1f, 0f), new Vector3(3.2f, 0.2f, 3.2f), matBase, false);
        TMP_Text label = CreateFloating3DLabel(padObj.transform, "CollectorLabel", new Vector3(0f, 2.2f, 0f), "<b>COLLECTOR ENERGI</b>\n0 EcoCoin", 4.5f, font);

        EnergyCollectorPad collector = padObj.AddComponent<EnergyCollectorPad>();
        collector.tickInterval = 2f;
        collector.maxStorage = 1000;
        collector.collectorLabel = label;
        collector.padRenderer = plate.GetComponent<Renderer>();
    }

    private static GameObject BuildBuyPad(
        Transform parent, string objName, Vector3 pos,
        string title, EnergyType type, int cost, int income, float cleanBonus,
        string eduFact, string nextObjHint,
        GameObject unlockTarget, Light[] lightsToEnable, ParticleSystem[] smokesToStop,
        Material matBase, TMP_FontAsset font)
    {
        GameObject padObj = new GameObject(objName);
        padObj.transform.SetParent(parent);
        padObj.transform.position = pos;

        BoxCollider trigger = padObj.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(3.4f, 2.2f, 3.4f);
        trigger.center = new Vector3(0f, 1.1f, 0f);

        GameObject plate = CreatePrimitive(PrimitiveType.Cube, "PadPlate", padObj.transform, new Vector3(0f, 0.1f, 0f), new Vector3(3.2f, 0.2f, 3.2f), matBase, false);
        TMP_Text label = CreateFloating3DLabel(padObj.transform, "PadLabel", new Vector3(0f, 2.2f, 0f), $"<b>{title}</b>\n{cost} EcoCoin", 4.5f, font);

        TycoonBuyPad buyPad = padObj.AddComponent<TycoonBuyPad>();
        buyPad.buildTitle = title;
        buyPad.energyType = type;
        buyPad.cost = cost;
        buyPad.incomeBonus = income;
        buyPad.cleanEnergyBonus = cleanBonus;
        buyPad.educationFact = eduFact;
        buyPad.nextObjectiveHint = nextObjHint;
        buyPad.objectToUnlock = unlockTarget;
        buyPad.villageLightsToTurnOn = lightsToEnable;
        buyPad.smokeToDisable = smokesToStop;
        buyPad.padRenderer = plate.GetComponent<Renderer>();
        buyPad.padLabel = label;

        return padObj;
    }

    private static void BuildEnergyOrb(Transform parent, string name, Vector3 pos, Material matOrb)
    {
        GameObject orb = CreatePrimitive(PrimitiveType.Sphere, name, parent, pos, Vector3.one * 0.85f, matOrb, false);
        SphereCollider sc = orb.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 1.15f;

        EnergyOrbPickup pickup = orb.AddComponent<EnergyOrbPickup>();
        pickup.coinValue = 25;
    }

    // ===================== HUD CANVAS =====================

    private static HUDManager BuildHUDCanvas(TMP_FontAsset font)
    {
        GameObject canvasObj = new GameObject("HUD_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        HUDManager hud = canvasObj.AddComponent<HUDManager>();

        // Top-Left Stats Panel
        RectTransform statsPanel = CreateUIPanel(canvasObj.transform, "StatsPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(540f, 260f), new Color(0.06f, 0.09f, 0.13f, 0.82f));
        hud.coinsText = CreateUIText(statsPanel, "CoinsText", "EcoCoin: 100", 34, TextAlignmentOptions.Left, new Vector2(20f, -18f), new Vector2(500f, 44f), new Color(1f, 0.88f, 0.35f), font);
        hud.incomeText = CreateUIText(statsPanel, "IncomeText", "Pendapatan: +0 / 2 dtk", 24, TextAlignmentOptions.Left, new Vector2(20f, -64f), new Vector2(500f, 34f), new Color(0.68f, 0.95f, 0.78f), font);
        hud.energyPercentText = CreateUIText(statsPanel, "EnergyPercentText", "Energi Bersih: 0% (0/5)", 24, TextAlignmentOptions.Left, new Vector2(20f, -104f), new Vector2(500f, 34f), Color.white, font);
        hud.energySlider = CreateProgressSlider(statsPanel, "EnergySlider", new Vector2(20f, -148f), new Vector2(500f, 24f));
        hud.objectiveText = CreateUIText(statsPanel, "ObjectiveText", "Langkah 1: Injak Pad Hijau untuk membangun Panel Surya pertama!", 20, TextAlignmentOptions.TopLeft, new Vector2(20f, -182f), new Vector2(500f, 68f), new Color(0.88f, 0.94f, 1f), font);

        // Top-Right Weather Panel
        RectTransform weatherPanel = CreateUIPanel(canvasObj.transform, "WeatherPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(620f, 96f), new Color(0.06f, 0.09f, 0.13f, 0.82f));
        hud.weatherText = CreateUIText(weatherPanel, "WeatherText", "Memuat cuaca Depok...", 21, TextAlignmentOptions.TopRight, new Vector2(-20f, -14f), new Vector2(580f, 70f), new Color(0.78f, 0.92f, 1f), font, true);

        // Bottom-Left Controls Hint
        RectTransform hintPanel = CreateUIPanel(canvasObj.transform, "ControlsHintPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(540f, 44f), new Color(0.06f, 0.09f, 0.13f, 0.65f));
        CreateUIText(hintPanel, "ControlsHintText", "WASD: Gerak  |  Shift: Lari  |  Space: Lompat  |  ESC: Kursor", 18, TextAlignmentOptions.Left, new Vector2(16f, -8f), new Vector2(510f, 30f), new Color(0.85f, 0.88f, 0.92f), font);

        // Bottom-Center Education Toast
        RectTransform toastPanel = CreateUIPanel(canvasObj.transform, "ToastPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(880f, 110f), new Color(0.08f, 0.25f, 0.18f, 0.92f));
        hud.toastPanel = toastPanel.gameObject;
        hud.toastText = CreateUITextCentered(toastPanel, "ToastText", "Fakta SDG 7", 24, new Vector2(830f, 90f), Color.white, font);
        toastPanel.gameObject.SetActive(false);

        // Center Victory Panel
        RectTransform victoryPanel = CreateUIPanel(canvasObj.transform, "VictoryPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 460f), new Color(0.05f, 0.14f, 0.12f, 0.96f));
        hud.victoryPanel = victoryPanel.gameObject;
        hud.victorySummaryText = CreateUITextCentered(victoryPanel, "VictorySummaryText", "DESA 100% ENERGI BERSIH!", 28, new Vector2(700f, 280f), Color.white, font);
        hud.victorySummaryText.rectTransform.anchoredPosition = new Vector2(0f, 48f);

        // Restart Button
        GameObject btnObj = new GameObject("RestartButton");
        btnObj.transform.SetParent(victoryPanel, false);
        RectTransform btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0f);
        btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 38f);
        btnRt.sizeDelta = new Vector2(280f, 64f);

        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0.16f, 0.72f, 0.4f);
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        UnityEventTools.AddPersistentListener(btn.onClick, hud.RestartGame);

        CreateUITextCentered(btnRt, "Label", "MAIN LAGI (RESTART)", 24, new Vector2(260f, 50f), Color.white, font);
        victoryPanel.gameObject.SetActive(false);

        return hud;
    }

    private static void BuildEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    // ===================== HELPERS =====================

    private static GameObject CreatePrimitive(
        PrimitiveType type, string name, Transform parent,
        Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;

        if (!keepCollider)
        {
            Collider col = obj.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }

        if (mat != null)
        {
            Renderer r = obj.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
        return obj;
    }

    private static void CreateInvisibleWall(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent);
        wall.transform.position = pos;
        BoxCollider bc = wall.AddComponent<BoxCollider>();
        bc.size = size;
    }

    private static TMP_Text CreateFloating3DLabel(
        Transform parent, string name, Vector3 localPos, string text, float fontSize, TMP_FontAsset font)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;

        TextMeshPro tmp = obj.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        if (font != null) tmp.font = font;

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(8f, 3f);

        obj.AddComponent<BillboardText>();
        return tmp;
    }

    private static RectTransform CreateUIPanel(
        Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 size, Color bgColor)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.color = bgColor;
        return rt;
    }

    private static TMP_Text CreateUIText(
        RectTransform parent, string name, string text, float fontSize, TextAlignmentOptions align,
        Vector2 anchoredPos, Vector2 size, Color color, TMP_FontAsset font, bool anchorRight = false)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorRight ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
        rt.anchorMax = anchorRight ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
        rt.pivot = anchorRight ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = color;
        tmp.enableWordWrapping = true;
        if (font != null) tmp.font = font;
        return tmp;
    }

    private static TMP_Text CreateUITextCentered(
        RectTransform parent, string name, string text, float fontSize, Vector2 size, Color color, TMP_FontAsset font)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.enableWordWrapping = true;
        if (font != null) tmp.font = font;
        return tmp;
    }

    private static Slider CreateProgressSlider(RectTransform parent, string name, Vector2 anchoredPos, Vector2 size)
    {
        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.SetParent(parent, false);
        RectTransform rt = sliderObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image bg = sliderObj.AddComponent<Image>();
        bg.color = new Color(0.18f, 0.22f, 0.28f, 1f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
        fillAreaRt.anchorMin = Vector2.zero;
        fillAreaRt.anchorMax = Vector2.one;
        fillAreaRt.offsetMin = new Vector2(2f, 2f);
        fillAreaRt.offsetMax = new Vector2(-2f, -2f);

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRt = fill.AddComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.18f, 0.85f, 0.45f, 1f);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fillRt;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        return slider;
    }

    private static Material GetOrCreateMaterial(
        string name, Color color, float metallic, float smoothness, Color? emission = null)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = color;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static TMP_FontAsset FindDefaultTmpFont()
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (guids != null && guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }
        return null;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
        string child = Path.GetFileName(folderPath);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, child);
    }

    private static void RegisterSceneInBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != scenePath)
                scenes.Add(existing);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
