#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu editor non-dialog: menaruh Pak Kades di plaza dan memasang ExtendedDisasterManager pada GameManager.
/// </summary>
public static class FaseFWorldSetup
{
    const string MenuPath = "Tools/Energi Bersih Quest/Setup Fase F NPC & Mitigasi";

    [MenuItem(MenuPath, true)]
    static bool ValidateSetupFaseFWorld()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem(MenuPath)]
    public static void SetupFaseFWorld()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[FaseFWorldSetup] Hentikan Play Mode sebelum menjalankan Setup Fase F.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup Fase F NPC & Mitigasi");

        bool placedNpc = EnsurePakKades();
        bool addedManager = EnsureDisasterManager(out string hostName);

        AssetDatabase.SaveAssets();
        Undo.CollapseUndoOperations(undoGroup);

        string npcNote = placedNpc ? "Pak Kades ditempatkan di plaza" : "Pak Kades sudah ada";
        string managerNote = addedManager
            ? "ExtendedDisasterManager ditambahkan ke " + hostName
            : "ExtendedDisasterManager sudah ada di " + hostName;
        Debug.Log("[FaseFWorldSetup] Selesai: " + npcNote + ", " + managerNote + ".");
    }

    static bool EnsurePakKades()
    {
        PakKadesNPC existing = UnityEngine.Object.FindObjectOfType<PakKadesNPC>(true);
        if (existing != null) return false;

        GameObject go = new GameObject("PakKades");
        Undo.RegisterCreatedObjectUndo(go, "Setup Fase F NPC & Mitigasi");
        Undo.AddComponent<PakKadesNPC>(go);
        go.transform.position = PakKadesNPC.PlazaWorldPosition();
        EditorSceneManager.MarkSceneDirty(go.scene);
        return true;
    }

    static bool EnsureDisasterManager(out string hostName)
    {
        ExtendedDisasterManager existing = UnityEngine.Object.FindObjectOfType<ExtendedDisasterManager>(true);
        if (existing != null)
        {
            hostName = existing.gameObject.name;
            return false;
        }

        GameObject host = GameObject.Find("GameManager");
        if (host == null)
        {
            TycoonManager tycoon = UnityEngine.Object.FindObjectOfType<TycoonManager>(true);
            if (tycoon != null) host = tycoon.gameObject;
        }

        if (host == null)
        {
            hostName = "(tidak ada)";
            Debug.LogWarning("[FaseFWorldSetup] GameManager tidak ditemukan di scene aktif. ExtendedDisasterManager dilewati.");
            return false;
        }

        Undo.AddComponent<ExtendedDisasterManager>(host);
        EditorSceneManager.MarkSceneDirty(host.scene);
        hostName = host.name;
        return true;
    }
}
#endif
