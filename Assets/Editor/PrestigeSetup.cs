#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu editor Fase E: PrestigeManager, resep OTEC 10 langkah, dan tiga tapak riset.
/// </summary>
public static class PrestigeSetup
{
    const string MenuPath = "Tools/Energi Bersih Quest/Setup Fase E (Prestige & Endgame Research Sites)";
    const string RecipesFolder = "Assets/Data/Recipes";

    [MenuItem(MenuPath, true)]
    static bool ValidateSetupFaseE() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(MenuPath)]
    public static void SetupFaseE()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[REBIRTH] Hentikan Play Mode sebelum menyiapkan Fase E.");
            return;
        }

        EnsureFolder("Assets/Data");
        EnsureFolder(RecipesFolder);
        EnsureRecipe("Recipe_OTEC_Ocean.asset", EndgameResearchSite.CreateOtecRecipe, true);
        EnsureRecipe("Recipe_SBSP_Orbital.asset", EndgameResearchSite.CreateSbspRecipe, false);
        EnsureRecipe("Recipe_Fusi_SMR.asset", EndgameResearchSite.CreateFusiRecipe, false);
        AssetDatabase.SaveAssets();

        GameObject host = GameObject.Find("GameManager");
        if (host == null)
        {
            Debug.LogError("[REBIRTH] GameManager tidak ada di scene aktif. Buka scene desa lalu ulangi Setup Fase E.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup Fase E");
        if (host.GetComponent<PrestigeManager>() == null)
            Undo.AddComponent<PrestigeManager>(host);

        PlaceSite("Research_OTEC_Zona4", EndgameSiteKind.Otec, 4, "Recipe_OTEC_Ocean.asset", new Vector3(12f, 0f, -46f));
        PlaceSite("Research_SBSP_Endgame", EndgameSiteKind.Sbsp, 5, "Recipe_SBSP_Orbital.asset", new Vector3(-40f, 0f, 34f));
        PlaceSite("Research_Fusi_SMR_Endgame", EndgameSiteKind.Fusi, 5, "Recipe_Fusi_SMR.asset", new Vector3(-8f, 0f, 46f));

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Undo.CollapseUndoOperations(group);
        Debug.Log("[REBIRTH] Fase E siap. PrestigeManager, resep OTEC/SBSP/Fusi, dan 3 tapak riset sudah dipasang. Simpan scene.");
    }

    static void EnsureRecipe(string fileName, Func<GeneratorRecipe> factory, bool requireTenSteps)
    {
        string path = RecipesFolder + "/" + fileName;
        GeneratorRecipe existing = AssetDatabase.LoadAssetAtPath<GeneratorRecipe>(path);
        if (existing != null && (!requireTenSteps || (existing.steps != null && existing.steps.Count == 10)))
            return;

        GeneratorRecipe created = factory();
        created.name = Path.GetFileNameWithoutExtension(fileName);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(created, path);
            return;
        }

        EditorUtility.CopySerialized(created, existing);
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(created);
    }

    static void PlaceSite(string objectName, EndgameSiteKind kind, int zoneId, string recipeFile, Vector3 position)
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject siteObject = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == objectName)
            {
                siteObject = roots[i];
                break;
            }
        }

        bool created = siteObject == null;
        if (created)
        {
            siteObject = new GameObject(objectName);
            Undo.RegisterCreatedObjectUndo(siteObject, "Setup Fase E");
        }

        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        if (created)
        {
            Undo.RecordObject(siteObject.transform, "Setup Fase E");
            siteObject.transform.position = position;
        }

        EndgameResearchSite site = siteObject.GetComponent<EndgameResearchSite>();
        if (site == null)
            site = Undo.AddComponent<EndgameResearchSite>(siteObject);
        Undo.RecordObject(site, "Setup Fase E");
        site.kind = kind;
        site.zoneId = zoneId;
        site.recipe = AssetDatabase.LoadAssetAtPath<GeneratorRecipe>(RecipesFolder + "/" + recipeFile);
        EditorUtility.SetDirty(site);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        if (slash <= 0) return;
        string parent = path.Substring(0, slash);
        string folderName = path.Substring(slash + 1);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif
