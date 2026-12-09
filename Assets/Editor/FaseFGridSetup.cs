#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Utilitas Editor non-dialog untuk menyiapkan sistem Fase F (PowerGridManager,
/// PowerPlantUpgradeManager, VillageGrowthController) dan memasang prop FBX Blender
/// ke GeneratorRecipe / TycoonBuyPad yang cocok tanpa menimpa prefab yang sudah terisi.
/// </summary>
public static class FaseFGridSetup
{
    private const string MenuPath = "Tools/Energi Bersih Quest/Setup Fase F Grid & Assembly Props";
    private const string RecipesFolder = "Assets/Data/Recipes";
    private const string ExpansionModelsFolder = "Assets/Models/Expansion";

    private sealed class AssemblyPropBank
    {
        public GameObject solarFoundation;
        public GameObject turbineBlade;
        public GameObject penstockPipe;
        public GameObject steamSeparator;
        public GameObject inverterBox;
        public GameObject batteryPack;
        public GameObject perovskiteTandemPanel;
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateSetupFaseFGrid() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(MenuPath)]
    public static void SetupFaseFGrid()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[FaseFGridSetup] Hentikan Play Mode sebelum menjalankan Setup Fase F.");
            return;
        }

        int componentsAdded = EnsureManagersOnGameManager();
        AssemblyPropBank bank = LoadPropBank();

        int recipesScanned = 0;
        int recipeSlotsAssigned = AssignPropsToRecipes(bank, out recipesScanned, out bool hasComponentPrefabField);
        int padSlotsAssigned = AssignPropsToSceneBuyPads(bank);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string fieldNote = hasComponentPrefabField
            ? $"{recipeSlotsAssigned} slot AssemblyStepData.componentPrefab diisi pada {recipesScanned} resep"
            : $"field AssemblyStepData.componentPrefab belum ada di GeneratorRecipe.cs ({recipesScanned} resep dipindai)";

        Debug.Log(
            $"[FaseFGridSetup] Selesai: {componentsAdded} komponen ditambahkan ke GameManager, " +
            $"{fieldNote}, dan {padSlotsAssigned} slot componentPrefabOverrides diisi pada TycoonBuyPad.");
    }

    private static int EnsureManagersOnGameManager()
    {
        GameObject host = GameObject.Find("GameManager");
        if (host == null)
        {
            TycoonManager tycoon = UnityEngine.Object.FindObjectOfType<TycoonManager>(true);
            if (tycoon != null) host = tycoon.gameObject;
        }

        if (host == null)
        {
            Debug.LogWarning("[FaseFGridSetup] GameManager tidak ditemukan di scene aktif; komponen runtime dilewati.");
            return 0;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        const string actionName = "Setup Fase F Grid & Upgrades";
        Undo.SetCurrentGroupName(actionName);

        int added = 0;
        added += EnsureComponent<PowerGridManager>(host);
        added += EnsureComponent<PowerPlantUpgradeManager>(host);
        added += EnsureComponent<VillageGrowthController>(host);

        if (added > 0)
            EditorSceneManager.MarkSceneDirty(host.scene);

        Undo.CollapseUndoOperations(undoGroup);
        return added;
    }

    private static int EnsureComponent<T>(GameObject host) where T : Component
    {
        if (host.GetComponent<T>() != null) return 0;
        Undo.AddComponent<T>(host);
        return 1;
    }

    private static AssemblyPropBank LoadPropBank()
    {
        return new AssemblyPropBank
        {
            solarFoundation = LoadFbx("SolarFoundation.fbx"),
            turbineBlade = LoadFbx("TurbineBlade.fbx"),
            penstockPipe = LoadFbx("PenstockPipe.fbx"),
            steamSeparator = LoadFbx("SteamSeparator.fbx"),
            inverterBox = LoadFbx("InverterBox.fbx"),
            batteryPack = LoadFbx("BatteryPack.fbx"),
            perovskiteTandemPanel = LoadFbx("PerovskiteTandemPanel.fbx")
        };
    }

    private static GameObject LoadFbx(string fileName)
    {
        string path = $"{ExpansionModelsFolder}/{fileName}";
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
            Debug.LogWarning($"[FaseFGridSetup] Model FBX tidak ditemukan di '{path}'.");
        return asset;
    }

    private static int AssignPropsToRecipes(
        AssemblyPropBank bank,
        out int scannedCount,
        out bool hasComponentPrefabField)
    {
        FieldInfo prefabField = typeof(AssemblyStepData).GetField(
            "componentPrefab",
            BindingFlags.Public | BindingFlags.Instance);
        hasComponentPrefabField = prefabField != null && typeof(GameObject).IsAssignableFrom(prefabField.FieldType);

        string[] guids = AssetDatabase.FindAssets("t:GeneratorRecipe", new[] { RecipesFolder });
        scannedCount = guids.Length;
        if (!hasComponentPrefabField)
            return 0;

        int assignedCount = 0;
        for (int g = 0; g < guids.Length; g++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[g]);
            GeneratorRecipe recipe = AssetDatabase.LoadAssetAtPath<GeneratorRecipe>(assetPath);
            if (recipe == null || recipe.steps == null) continue;

            bool dirty = false;
            for (int i = 0; i < recipe.steps.Count; i++)
            {
                AssemblyStepData step = recipe.steps[i];
                if (step == null) continue;

                UnityEngine.Object current = prefabField.GetValue(step) as UnityEngine.Object;
                if (current != null) continue;

                GameObject matched = MatchAssemblyProp(bank, step.componentId, step.componentName);
                if (matched == null) continue;

                prefabField.SetValue(step, matched);
                assignedCount++;
                dirty = true;
            }

            if (dirty)
                EditorUtility.SetDirty(recipe);
        }

        return assignedCount;
    }

    private static int AssignPropsToSceneBuyPads(AssemblyPropBank bank)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded) return 0;

        int assignedCount = 0;
        TycoonBuyPad[] pads = UnityEngine.Object.FindObjectsOfType<TycoonBuyPad>(true);
        for (int p = 0; p < pads.Length; p++)
        {
            TycoonBuyPad pad = pads[p];
            if (pad == null || pad.gameObject.scene != scene || pad.assemblyRecipe == null) continue;

            List<AssemblyStepData> steps = pad.assemblyRecipe.steps;
            if (steps == null || steps.Count == 0) continue;

            GameObject[] overrides = pad.componentPrefabOverrides;
            bool changed = false;
            if (overrides == null || overrides.Length < steps.Count)
            {
                GameObject[] resized = new GameObject[steps.Count];
                if (overrides != null)
                    Array.Copy(overrides, resized, overrides.Length);
                overrides = resized;
                changed = true;
            }

            for (int i = 0; i < steps.Count; i++)
            {
                if (overrides[i] != null) continue;
                AssemblyStepData step = steps[i];
                if (step == null) continue;

                GameObject matched = MatchAssemblyProp(bank, step.componentId, step.componentName);
                if (matched == null) continue;

                overrides[i] = matched;
                assignedCount++;
                changed = true;
            }

            if (changed)
            {
                Undo.RecordObject(pad, "Wire Fase F Assembly Props");
                pad.componentPrefabOverrides = overrides;
                EditorUtility.SetDirty(pad);
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        return assignedCount;
    }

    private static GameObject MatchAssemblyProp(AssemblyPropBank bank, string componentId, string componentName)
    {
        string key = ((componentId ?? "") + " " + (componentName ?? "")).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(key)) return null;

        if (key.Contains("perovskite") || key.Contains("tandem"))
            return bank.perovskiteTandemPanel;

        if (key.Contains("pondasi") || key.Contains("foundation") || key.Contains("landasan") || key.Contains("jangkar"))
            return bank.solarFoundation;

        if (key.Contains("bilah") || key.Contains("blade"))
            return bank.turbineBlade;

        if (key.Contains("pipa") || key.Contains("penstock") || key.Contains("pipe"))
            return bank.penstockPipe;

        if (key.Contains("separator") || (key.Contains("uap") && !key.Contains("turbin")))
            return bank.steamSeparator;

        if (key.Contains("inverter"))
            return bank.inverterBox;

        if (key.Contains("baterai") || key.Contains("battery") || key.Contains("akumulator"))
            return bank.batteryPack;

        return null;
    }
}
#endif
