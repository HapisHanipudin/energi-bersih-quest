#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Utilitas Editor non-dialog untuk menyiapkan Fase D:
/// TechTreeManager pada GameManager, aset Recipe_Gelombang_Laut (8 langkah), dan 5 tapak PilotSiteController.
/// </summary>
public static class TechTreeSetup
{
    private const string MenuPath = "Tools/Energi Bersih Quest/Setup Fase D (Tech Tree & 5 Pilot Sites)";
    private const string RecipesFolder = "Assets/Data/Recipes";
    private const string WaveRecipePath = RecipesFolder + "/Recipe_Gelombang_Laut.asset";

    [MenuItem(MenuPath, true)]
    private static bool CanSetupFaseD() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(MenuPath)]
    public static void SetupFaseD()
    {
        if (!CanSetupFaseD()) return;

        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        TycoonManager tycoon = roots
            .Select(root => root.GetComponentInChildren<TycoonManager>(true))
            .FirstOrDefault(m => m != null);

        if (tycoon == null)
        {
            Debug.LogError("[TechTreeSetup] Buka scene desa yang memiliki TycoonManager sebelum menjalankan Setup Fase D.");
            return;
        }

        GeneratorRecipe waveRecipe = EnsureWaveRecipeAsset();
        GeneratorRecipe tandemRecipe = LoadRecipe("Recipe_Perovskite_Tandem");
        GeneratorRecipe aweRecipe = LoadRecipe("Recipe_AWE_SkyKite");
        GeneratorRecipe osmotikRecipe = LoadRecipe("Recipe_Osmotik_BlueEnergy");
        GeneratorRecipe egsRecipe = LoadRecipe("Recipe_EGS_Geothermal");

        GameObject tandemModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Expansion/PerovskiteTandemPanel.fbx");
        GameObject waveModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Expansion/WaveBuoy.fbx");
        GameObject egsModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Expansion/GeothermalPlant.fbx");

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        const string actionName = "Setup Fase D (Tech Tree & 5 Pilot Sites)";
        Undo.SetCurrentGroupName(actionName);

        if (tycoon.GetComponent<TechTreeManager>() == null)
        {
            Undo.AddComponent<TechTreeManager>(tycoon.gameObject);
        }

        GameObject pilotContainer = roots.FirstOrDefault(r => r.name == "Pilot_Sites");
        if (pilotContainer == null)
        {
            pilotContainer = new GameObject("Pilot_Sites");
            Undo.RegisterCreatedObjectUndo(pilotContainer, actionName);
        }

        Terrain terrain = Terrain.activeTerrains.FirstOrDefault(t => t.gameObject.scene == scene);
        if (terrain == null) terrain = Terrain.activeTerrain;

        CreateOrUpdatePilotSite(
            pilotContainer.transform, terrain,
            "Pilot_Tandem_Zona1", "perovskite_tandem", 1,
            new Vector3(7f, 0f, 3f), tandemRecipe, tandemModel,
            EnergyType.Solar, 280, 48, 120, actionName);

        CreateOrUpdatePilotSite(
            pilotContainer.transform, terrain,
            "Pilot_AWE_Zona2", "awe_skykite", 2,
            new Vector3(25f, 0f, 6f), aweRecipe, null,
            EnergyType.Wind, 260, 35, 110, actionName);

        CreateOrUpdatePilotSite(
            pilotContainer.transform, terrain,
            "Pilot_Gelombang_Zona4", "gelombang_laut", 4,
            new Vector3(6f, 0f, -35f), waveRecipe, waveModel,
            EnergyType.Wave, 320, 42, 125, actionName);

        CreateOrUpdatePilotSite(
            pilotContainer.transform, terrain,
            "Pilot_Osmotik_Zona4", "osmotik", 4,
            new Vector3(-13f, 0f, -33f), osmotikRecipe, null,
            EnergyType.Hydro, 300, 38, 115, actionName);

        CreateOrUpdatePilotSite(
            pilotContainer.transform, terrain,
            "Pilot_EGS_Zona5", "egs_geothermal", 5,
            new Vector3(-29f, 0f, 29f), egsRecipe, egsModel,
            EnergyType.Geothermal, 340, 55, 130, actionName);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = pilotContainer;

        Debug.Log("[Energi Bersih Quest] Setup Fase D selesai: TechTreeManager terpasang di GameManager, Recipe_Gelombang_Laut.asset siap, dan 5 PilotSiteController ditempatkan.");
    }

    private static void CreateOrUpdatePilotSite(
        Transform parent,
        Terrain terrain,
        string objectName,
        string nodeId,
        int zoneId,
        Vector3 position,
        GeneratorRecipe recipe,
        GameObject modelPrefab,
        EnergyType fallbackType,
        int fallbackCost,
        int fallbackOutput,
        int fallbackXp,
        string actionName)
    {
        if (terrain != null)
        {
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        }

        Transform existing = parent.Find(objectName);
        GameObject siteGo;
        if (existing != null)
        {
            siteGo = existing.gameObject;
        }
        else
        {
            siteGo = new GameObject(objectName);
            siteGo.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(siteGo, actionName);
        }

        Undo.RecordObject(siteGo.transform, actionName);
        siteGo.transform.position = position;
        siteGo.transform.rotation = Quaternion.identity;

        PilotSiteController ctrl = siteGo.GetComponent<PilotSiteController>();
        if (ctrl == null)
        {
            ctrl = Undo.AddComponent<PilotSiteController>(siteGo);
        }

        Undo.RecordObject(ctrl, actionName);
        ctrl.techNodeId = nodeId;
        ctrl.requiredZoneId = zoneId;
        ctrl.recipe = recipe;
        ctrl.modelPrefab = modelPrefab;
        ctrl.modelScale = Vector3.one;
        ctrl.fallbackEnergyType = fallbackType;
        ctrl.fallbackCoinCost = fallbackCost;
        ctrl.fallbackOutput = fallbackOutput;
        ctrl.fallbackXP = fallbackXp;
        EditorUtility.SetDirty(ctrl);
    }

    private static GeneratorRecipe LoadRecipe(string assetName)
    {
        return AssetDatabase.LoadAssetAtPath<GeneratorRecipe>($"{RecipesFolder}/{assetName}.asset");
    }

    private static GeneratorRecipe EnsureWaveRecipeAsset()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder(RecipesFolder);

        GeneratorRecipe existing = AssetDatabase.LoadAssetAtPath<GeneratorRecipe>(WaveRecipePath);
        if (existing != null && existing.steps != null && existing.steps.Count == 8)
        {
            return existing;
        }

        GeneratorRecipe recipe = ScriptableObject.CreateInstance<GeneratorRecipe>();
        recipe.name = "Recipe_Gelombang_Laut";
        recipe.recipeId = "gelombang_laut";
        recipe.displayName = "Pembangkit Gelombang Laut";
        recipe.zoneIndex = 3;
        recipe.energyType = EnergyType.Wave;
        recipe.maturityTier = MaturityTier.Pilot;
        recipe.isNonRenewableClean = false;
        recipe.requiredLevel = 9;
        recipe.coinCost = 320;
        recipe.researchPointCost = 25;
        recipe.baseOutput = 42;
        recipe.cleanEnergyPercent = 10f;
        recipe.assemblyXP = 125;
        recipe.star1Factor = 0.8f;
        recipe.star2Factor = 1.0f;
        recipe.star3Factor = 1.15f;
        recipe.steps = new List<AssemblyStepData>
        {
            Step(0, "pondasi", "Jangkar Dasar Laut",
                "Pasang jangkar penambat dasar laut di titik tengah tapak pesisir.",
                "Jangkar menahan pelampung konverter agar stabil menghadapi arus gelombang Samudra Hindia.",
                MiniPuzzleType.None, new Vector3(0f, 0.05f, 0f)),
            Step(1, "pelampung_utama", "Pelampung Osilasi (WaveBuoy)",
                "Pasang pelampung penangkap gelombang yang bergerak naik-turun bersama ombak.",
                "Proyek uji pra-komersial MARMOK-A-5 di BiMEP (2026) & PacWave South (Agu 2026) menguji konverter pelampung.",
                MiniPuzzleType.None, new Vector3(0f, 0.45f, 0f)),
            Step(2, "pipa_hidrolik", "Silinder Piston Hidrolik",
                "Pasang silinder hidrolik dan atur tekanan kerja fluida (PressureControl).",
                "Gerak naik-turun pelampung memompa fluida bertekanan tinggi menuju akumulator.",
                MiniPuzzleType.PressureControl, new Vector3(-0.75f, 0.35f, 0f)),
            Step(3, "akumulator", "Tangki Akumulator Tekanan",
                "Pasang tangki akumulator untuk meratakan fluktuasi tenaga antar puncak gelombang.",
                "Akumulator menjaga putaran turbin tetap halus meski periode ombak berubah-ubah.",
                MiniPuzzleType.None, new Vector3(0.75f, 0.35f, 0f)),
            Step(4, "turbin_laut", "Turbin & Generator Kedap Air",
                "Pasang modul turbin hidrolik dan generator laut bersegel anti-korosi.",
                "Fluida bertekanan memutar turbin untuk membangkitkan listrik bersih pesisir.",
                MiniPuzzleType.None, new Vector3(0f, 0.95f, 0f)),
            Step(5, "inverter", "Inverter Sinkronisasi Pesisir",
                "Pasang inverter dan cocokkan warna terminal kabel daya (WireColor).",
                "Inverter menyelaraskan tegangan dan frekuensi keluaran sebelum masuk jaringan desa.",
                MiniPuzzleType.WireColor, new Vector3(-1.2f, 0.08f, -0.35f)),
            Step(6, "kabel_bawah_laut", "Kabel Bawah Laut Berpelindung",
                "Sambungkan kabel berlapis baja pelindung dari generator menuju gardu pantai.",
                "Kabel bawah laut tahan abrasi pasir dan salinitas tinggi di pantai selatan Indonesia.",
                MiniPuzzleType.None, new Vector3(1.1f, 0.08f, -0.35f)),
            Step(7, "saklar_uji", "Saklar Uji Gelombang Laut",
                "Pasang saklar uji di depan tapak lalu tekan [E] untuk uji nyala pembangkit gelombang.",
                "Pembangkit gelombang laut berada di tahap Pilot dengan potensi besar di pantai selatan Jawa.",
                MiniPuzzleType.None, new Vector3(0f, 0.08f, -1.45f))
        };

        if (existing != null)
        {
            EditorUtility.CopySerialized(recipe, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(recipe);
            AssetDatabase.SaveAssets();
            return existing;
        }

        AssetDatabase.CreateAsset(recipe, WaveRecipePath);
        AssetDatabase.SaveAssets();
        return recipe;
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
