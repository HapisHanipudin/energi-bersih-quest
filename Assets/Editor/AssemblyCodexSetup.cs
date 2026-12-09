#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Utilitas Editor untuk membuat aset ScriptableObject GeneratorRecipe (Komersial, Pilot, Riset)
/// serta menempatkan demo Build Site PLTS Silikon di scene aktif untuk pengujian.
/// </summary>
public static class AssemblyCodexSetup
{
    private const string RecipesFolder = "Assets/Data/Recipes";
    private const string PltsRecipeAssetPath = "Assets/Data/Recipes/Recipe_PLTS_Silikon.asset";

    [MenuItem("Tools/Energi Bersih Quest/Create Default Generator Recipes (Asset)")]
    public static void CreateDefaultGeneratorRecipes()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder(RecipesFolder);

        GeneratorRecipe[] commercial =
        {
            CommercialRecipesFactory.CreatePltsSilikonRecipe(),
            CommercialRecipesFactory.CreatePltbAnginRecipe(),
            CommercialRecipesFactory.CreatePltmhMikrohidroRecipe(),
            CommercialRecipesFactory.CreatePltpKonvensionalRecipe()
        };
        foreach (GeneratorRecipe recipe in commercial)
            SaveOrReplaceRecipeAsset(recipe, $"{RecipesFolder}/{recipe.name}.asset");
        int createdOrUpdated = commercial.Length;

        // 4. Pilot: Panel Tandem Perovskite
        createdOrUpdated += SaveRecipe(
            "Recipe_Perovskite_Tandem.asset",
            "perovskite_tandem", "Panel Tandem Perovskite", 3, EnergyType.Solar, MaturityTier.Pilot, false,
            3, 280, 40, 48, 15f, 120,
            new List<AssemblyStepData>
            {
                Step(0, "pondasi", "Pondasi Presisi", "Pasang pondasi datar untuk modul tandem generasi baru.", "Modul tandem membutuhkan rangka bebas puntir untuk menjaga segel kelembapan.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f)),
                Step(1, "rangka", "Rangka Penyangga", "Pasang rangka aluminium penopang array tandem.", "Rangka menjaga sirkulasi udara di bawah modul agar suhu kerja tetap rendah.", MiniPuzzleType.None, new Vector3(0f, 0.28f, 0f)),
                Step(2, "panel_perovskite", "Tumpukan Sel Tandem", "Susun lapisan sel Perovskite dan Silikon dengan urutan tepat (LayerStack).", "Sel tandem perovskite-silikon mencapai efisiensi lab 35,5% (LONGi, 2026) vs 22-24% silikon tunggal.", MiniPuzzleType.LayerStack, new Vector3(0f, 0.95f, 0f)),
                Step(3, "inverter", "Inverter Efisiensi Tinggi", "Pasang inverter dan hubungkan terminal kabel (WireColor).", "Inverter MPPT memaksimalkan keluaran tegangan tinggi dari modul tandem.", MiniPuzzleType.WireColor, new Vector3(-1.2f, 0.08f, -0.3f)),
                Step(4, "saklar_uji", "Saklar Uji Tandem", "Pasang saklar uji lalu tekan [E] untuk uji nyala modul pilot.", "Tahap pilot memantau ketahanan modul perovskite di iklim tropis lembap.", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.4f))
            });

        // 5. Pilot: EGS (Enhanced Geothermal System)
        createdOrUpdated += SaveRecipe(
            "Recipe_EGS_Geothermal.asset",
            "egs_geothermal", "EGS Panas Bumi Lanjut", 4, EnergyType.General, MaturityTier.Pilot, false,
            3, 340, 60, 55, 15f, 130,
            new List<AssemblyStepData>
            {
                Step(0, "pondasi", "Kepala Sumur Injeksi", "Pasang pondasi kepala sumur untuk sirkulasi fluida bawah tanah.", "EGS mengebor batuan panas kering dalam dan merekahkannya secara terkontrol.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f)),
                Step(1, "pipa_reservoir", "Kontrol Tekanan Reservoir", "Pasang katup sirkulasi dan atur tekanan injeksi (PressureControl).", "Fervo Energy Cape Station Utah (Sept 2026) mengoperasikan 100 MW menuju target 500 MW.", MiniPuzzleType.PressureControl, new Vector3(-0.8f, 0.25f, 0f)),
                Step(2, "penukar_panas", "Penukar Panas Biner", "Pasang modul penukar panas siklus biner.", "Panas bumi memanaskan fluida kerja sekunder untuk memutar turbin secara tertutup.", MiniPuzzleType.None, new Vector3(0.6f, 0.3f, 0f)),
                Step(3, "saklar_uji", "Saklar Uji EGS", "Pasang saklar uji lalu tekan [E] untuk mengaktifkan pembangkit pilot EGS.", "EGS berpotensi menghasilkan listrik bersih baseload 24/7 di luar zona vulkanik.", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.4f))
            });

        // 6. Pilot: Osmotik (Blue Energy)
        createdOrUpdated += SaveRecipe(
            "Recipe_Osmotik_BlueEnergy.asset",
            "osmotik", "Pembangkit Osmotik", 4, EnergyType.Hydro, MaturityTier.Pilot, false,
            3, 300, 50, 38, 10f, 115,
            new List<AssemblyStepData>
            {
                Step(0, "pondasi", "Bak Penampung Muara", "Pasang bak pemisah saluran air tawar dan air laut.", "Pembangkit osmotik beroperasi di pertemuan air sungai tawar dan laut asin.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f)),
                Step(1, "membran_osmotik", "Susunan Membran PRO", "Susun kompartemen air tawar, membran, dan air laut (MembraneOrder).", "Tekanan osmotik muncul saat air tawar berdifusi menembus membran ke kompartemen air asin.", MiniPuzzleType.MembraneOrder, new Vector3(0f, 0.4f, 0f)),
                Step(2, "kabel", "Generator Hidroturbin", "Pasang sambungan daya dari hidroturbin tekanan osmotik.", "Fasilitas osmotik di Denmark (2023) & Fukuoka Jepang (Agu 2025, 880.000 kWh/thn).", MiniPuzzleType.None, new Vector3(1.1f, 0.08f, -0.3f)),
                Step(3, "saklar_uji", "Saklar Uji Osmotik", "Pasang saklar uji lalu tekan [E] untuk uji nyala osmotik.", "Menghasilkan listrik kontinu tanpa tergantung cuaca matahari maupun angin.", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.4f))
            });

        // 7. Pilot: AWE (Airborne Wind Energy)
        createdOrUpdated += SaveRecipe(
            "Recipe_AWE_SkyKite.asset",
            "awe_skykite", "AWE Layang-Layang Angin", 4, EnergyType.Wind, MaturityTier.Pilot, false,
            3, 260, 45, 35, 10f, 110,
            new List<AssemblyStepData>
            {
                Step(0, "pondasi", "Stasiun Tambat Darat", "Pasang stasiun winch tambat layang-layang di darat.", "Stasiun darat mengubah tarikan kabel layang-layang menjadi energi listrik.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f)),
                Step(1, "layang_awe", "Lintasan Layang Otonom", "Kalibrasi ketinggian lintasan angin atas (KitePath).", "Contoh nyata AWE: SkySails di Mauritius (2021) untuk suplai listrik pulau.", MiniPuzzleType.KitePath, new Vector3(0f, 0.65f, 0f)),
                Step(2, "baterai", "Penyangga Daya (Buffer)", "Pasang baterai penyangga untuk meratakan siklus tarik-gulung kabel.", "Baterai LFP menjaga suplai daya ke grid tetap halus di antara fase penarikan.", MiniPuzzleType.None, new Vector3(1.1f, 0.08f, -0.3f)),
                Step(3, "saklar_uji", "Saklar Uji AWE", "Pasang saklar uji lalu tekan [E] untuk menerbangkan sistem AWE.", "AWE menghemat material menara dibanding turbin angin konvensional.", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.4f))
            });

        // 8. Riset: SBSP (Space-Based Solar Power)
        createdOrUpdated += SaveRecipe(
            "Recipe_SBSP_Orbital.asset",
            "sbsp_orbital", "SBSP Antena Penerima (Riset)", 5, EnergyType.Solar, MaturityTier.Riset, false,
            4, 480, 120, 70, 15f, 160,
            new List<AssemblyStepData>
            {
                Step(0, "pondasi", "Landasan Rectenna Bumi", "Pasang landasan penerima gelombang mikro (rectenna) di Bumi.", "SBSP menangkap sinar matahari di orbit tanpa gangguan awan maupun malam.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f)),
                Step(1, "panel_rectenna", "Array Penerima Gelombang", "Pasang elemen antena penyearah (rectenna) pengubah RF ke DC.", "Caltech MAPLE dan uji di China (efisiensi 20,8% pada jarak 100 m) meneliti transmisi nirkabel ini.", MiniPuzzleType.None, new Vector3(0f, 0.55f, 0f)),
                Step(2, "inverter", "Inverter Sinkronisasi Grid", "Pasang inverter & cocokkan kabel distribusi daya (WireColor).", "Status Riset — Belum komersial; memerlukan teknologi peluncuran & keamanan pancaran lanjut.", MiniPuzzleType.WireColor, new Vector3(-1.1f, 0.08f, -0.3f)),
                Step(3, "saklar_uji", "Saklar Uji Riset SBSP", "Pasang saklar uji lalu tekan [E] untuk simulasi penerimaan daya orbital.", "Data per Desember 2026, teknologi SBSP masih dalam tahap riset eksperimental.", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.4f))
            });

        // 9. Riset: Fusi Nuklir / SMR ("Bersih, bukan terbarukan")
        createdOrUpdated += SaveRecipe(
            "Recipe_Fusi_SMR.asset",
            "fusi_smr", "Fusi Nuklir / SMR (Riset)", 5, EnergyType.General, MaturityTier.Riset, true,
            4, 520, 150, 85, 15f, 180,
            new List<AssemblyStepData>
            {
                Step(0, "pondasi", "Perisai Kontainmen Modular", "Pasang struktur perisai kontainmen berstandar keselamatan tinggi.", "Teknologi nuklir generasi baru dirancang sebagai sistem kompak rendah emisi karbon.", MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f)),
                Step(1, "inti_reaktor", "Kontrol Tekanan & Plasma", "Kalibrasi parameter operasi inti energi bersih (PressureControl).", "Helion menargetkan fusi 2028; SMR Linglong One menuju operasi akhir 2026.", MiniPuzzleType.PressureControl, new Vector3(0f, 0.5f, 0f)),
                Step(2, "kabel", "Sistem Penyaluran Daya", "Pasang jalur daya berkapasitas tinggi ke gardu induk.", "Catatan penting: Fusi/SMR berstatus \"Bersih, bukan terbarukan\" karena memakai bahan bakar isotop.", MiniPuzzleType.None, new Vector3(1.1f, 0.08f, -0.3f)),
                Step(3, "saklar_uji", "Saklar Uji Simulasi Fusi/SMR", "Pasang saklar uji lalu tekan [E] untuk uji pembangkit riset.", "Data per Desember 2026, fusi masih tahap riset (belum komersial).", MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.4f))
            });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Energi Bersih Quest] Berhasil membuat/memperbarui {createdOrUpdated} aset GeneratorRecipe di '{RecipesFolder}'.");
    }

    private const string SetupMenu = "Tools/Energi Bersih Quest/Setup Fase B & C (Wire BuyPads, Recipes & Zona 5 PLTP)";

    [MenuItem(SetupMenu, true)]
    private static bool CanSetup() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(SetupMenu)]
    public static void SetupFaseBC()
    {
        if (!CanSetup()) return;
        var scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        var tycoon = roots.Select(root => root.GetComponentInChildren<TycoonManager>(true))
            .FirstOrDefault(manager => manager != null);
        if (tycoon == null)
        {
            Debug.LogError("Buka scene desa yang memiliki TycoonManager untuk menyiapkan Fase B dan C.");
            return;
        }
        const string modelPath = "Assets/Models/Expansion/GeothermalPlant.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null)
        {
            Debug.LogError($"Model untuk Zona 5 tidak ditemukan di {modelPath}.");
            return;
        }

        CreateDefaultGeneratorRecipes();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        const string action = "Siapkan Perakitan Desa";
        Undo.SetCurrentGroupName(action);
        var pads = roots.SelectMany(root => root.GetComponentsInChildren<TycoonBuyPad>(true)).ToArray();
        WirePad(pads, "Pad_1_PanelSurya", "Recipe_PLTS_Silikon");
        WirePad(pads, "Pad_2_TurbinAngin", "Recipe_PLTB_Angin");
        WirePad(pads, "Pad_3_Mikrohidro", "Recipe_PLTMH_Mikrohidro");

        if (!roots.Any(root => root.GetComponentInChildren<ZoneManager>(true) != null))
            Undo.AddComponent<ZoneManager>(tycoon.gameObject);

        const string siteName = "Zone5_PLTP_Konvensional";
        GameObject site = roots.FirstOrDefault(root => root.name == siteName);
        if (site == null)
        {
            site = new GameObject(siteName);
            Undo.RegisterCreatedObjectUndo(site, action);
        }
        Undo.RecordObject(site.transform, action);
        site.transform.position = new Vector3(32f, 0f, -24f);
        var geothermal = site.GetComponent<Zone5GeothermalSite>();
        if (geothermal == null) geothermal = Undo.AddComponent<Zone5GeothermalSite>(site);
        Undo.RecordObject(geothermal, action);
        geothermal.geothermalModel = model;
        geothermal.recipe = LoadRecipe("Recipe_PLTP_Konvensional");
        EditorUtility.SetDirty(geothermal);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group);
        Debug.Log("Tapak PLTP Zona 5 siap. Simpan scene untuk menyimpan perubahan.");
    }

    private static GeneratorRecipe LoadRecipe(string name) =>
        AssetDatabase.LoadAssetAtPath<GeneratorRecipe>($"{RecipesFolder}/{name}.asset");

    private static void WirePad(TycoonBuyPad[] pads, string padName, string recipeName)
    {
        var pad = System.Array.Find(pads, item => item.name == padName);
        if (pad == null)
        {
            Debug.LogWarning($"Pad {padName} tidak ditemukan di scene aktif.");
            return;
        }
        var so = new SerializedObject(pad);
        var property = so.FindProperty("assemblyRecipe");
        if (property == null)
        {
            Debug.LogWarning($"Pasang Fase B lalu ulangi penyiapan untuk menghubungkan {padName}.", pad);
            return;
        }
        property.objectReferenceValue = LoadRecipe(recipeName);
        so.ApplyModifiedProperties();
    }

    [MenuItem("Tools/Energi Bersih Quest/Spawn PLTS BuildSite Demo")]
    public static void SpawnPltsBuildSiteDemo()
    {
        GeneratorRecipe pltsRecipe = AssetDatabase.LoadAssetAtPath<GeneratorRecipe>(PltsRecipeAssetPath);
        if (pltsRecipe == null)
        {
            CreateDefaultGeneratorRecipes();
            pltsRecipe = AssetDatabase.LoadAssetAtPath<GeneratorRecipe>(PltsRecipeAssetPath);
        }

        BuildSiteController existing = Object.FindObjectOfType<BuildSiteController>();
        if (existing != null)
        {
            existing.recipe = pltsRecipe;
            existing.InitializeBuildSite();
            Selection.activeGameObject = existing.gameObject;
            EditorSceneManager.MarkSceneDirty(existing.gameObject.scene);
            Debug.Log("[Energi Bersih Quest] BuildSite demo sudah ada dan di-refresh dengan Recipe_PLTS_Silikon.");
            return;
        }

        Vector3 spawnPos = new Vector3(8f, 0f, 4f);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            spawnPos = player.transform.position + new Vector3(6f, 0f, 6f);
        }
        if (Terrain.activeTerrain != null)
        {
            spawnPos.y = Terrain.activeTerrain.SampleHeight(spawnPos) + Terrain.activeTerrain.transform.position.y;
        }

        GameObject siteGo = new GameObject("BuildSite_PLTS_Silikon_Demo");
        siteGo.transform.position = spawnPos;
        BuildSiteController ctrl = siteGo.AddComponent<BuildSiteController>();
        ctrl.recipe = pltsRecipe;
        ctrl.autoCreatePltsIfNoRecipe = true;
        ctrl.buildSiteOnStart = true;

        // Pastikan EnergyCodexUI tersedia di scene agar Tab/B langsung aktif saat Play
        EnergyCodexUI.EnsureExists();

        Selection.activeGameObject = siteGo;
        EditorSceneManager.MarkSceneDirty(siteGo.scene);
        Debug.Log($"[Energi Bersih Quest] BuildSite_PLTS_Silikon_Demo ditempatkan di {spawnPos}. Tekan Play, dekati komponen [E] untuk merakit, atau tekan [Tab]/[B] untuk Energy Codex!");
    }

    private static int SaveRecipe(
        string fileName,
        string recipeId,
        string displayName,
        int zoneIndex,
        EnergyType energyType,
        MaturityTier maturity,
        bool isNonRenewableClean,
        int requiredLevel,
        int coinCost,
        int researchCost,
        int baseOutput,
        float cleanPercent,
        int xp,
        List<AssemblyStepData> steps)
    {
        GeneratorRecipe asset = ScriptableObject.CreateInstance<GeneratorRecipe>();
        asset.recipeId = recipeId;
        asset.displayName = displayName;
        asset.zoneIndex = zoneIndex;
        asset.energyType = energyType;
        asset.maturityTier = maturity;
        asset.isNonRenewableClean = isNonRenewableClean;
        asset.requiredLevel = requiredLevel;
        asset.coinCost = coinCost;
        asset.researchPointCost = researchCost;
        asset.baseOutput = baseOutput;
        asset.cleanEnergyPercent = cleanPercent;
        asset.assemblyXP = xp;
        asset.star1Factor = 0.8f;
        asset.star2Factor = 1.0f;
        asset.star3Factor = 1.15f;
        asset.steps = steps;

        SaveOrReplaceRecipeAsset(asset, $"{RecipesFolder}/{fileName}");
        return 1;
    }

    private static AssemblyStepData Step(
        int index, string id, string name, string instruction, string edu, MiniPuzzleType puzzle, Vector3 offset)
    {
        return new AssemblyStepData
        {
            stepIndex = index,
            componentId = id,
            componentName = name,
            instruction = instruction,
            educationText = edu,
            miniPuzzle = puzzle,
            localOffset = offset
        };
    }

    private static void SaveOrReplaceRecipeAsset(GeneratorRecipe source, string assetPath)
    {
        source.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        GeneratorRecipe existing = AssetDatabase.LoadAssetAtPath<GeneratorRecipe>(assetPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(source, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(source);
        }
        else
        {
            AssetDatabase.CreateAsset(source, assetPath);
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int lastSlash = path.LastIndexOf('/');
        if (lastSlash <= 0) return;
        string parent = path.Substring(0, lastSlash);
        string folderName = path.Substring(lastSlash + 1);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif
