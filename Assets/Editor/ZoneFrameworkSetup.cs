using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ZoneFrameworkSetup
{
    const string SetupName = "Setup Fase A (Progression & Zone Gates)";
    const string GateMaterialPath = "Assets/Materials/System/Mat_ZoneGate.mat";

    [MenuItem("Tools/Energi Bersih Quest/" + SetupName)]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        var tycoon = scene.GetRootGameObjects()
            .Select(root => root.GetComponentInChildren<TycoonManager>(true))
            .FirstOrDefault(manager => manager != null);
        if (tycoon == null)
        {
            Debug.LogError("Buka scene permainan yang memiliki TycoonManager.");
            return;
        }

        Material material = GetGateMaterial();
        if (material == null) return;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(SetupName);

        if (tycoon.GetComponent<PlayerProgressionManager>() == null)
            Undo.AddComponent<PlayerProgressionManager>(tycoon.gameObject);
        if (tycoon.GetComponent<ZoneManager>() == null)
            Undo.AddComponent<ZoneManager>(tycoon.gameObject);

        Transform gates = tycoon.transform.Find("Gerbang Zona");
        if (gates == null)
        {
            gates = new GameObject("Gerbang Zona").transform;
            gates.SetParent(tycoon.transform, false);
            Undo.RegisterCreatedObjectUndo(gates.gameObject, SetupName);
        }

        var terrain = Terrain.activeTerrains.FirstOrDefault(item => item.gameObject.scene == scene);
        // Posisi awal gerbang menyisakan ruang untuk rute pembangunan desa.
        CreateGate(gates, terrain, material, ZoneManager.Zones[1], new Vector2(20f, 17f), 90f, 6f);
        CreateGate(gates, terrain, material, ZoneManager.Zones[2], new Vector2(-22f, 4f), 90f, 5f);
        CreateGate(gates, terrain, material, ZoneManager.Zones[3], new Vector2(0f, -31f), 0f, 8f);
        CreateGate(gates, terrain, material, ZoneManager.Zones[4], new Vector2(-25f, 26f), -25f, 7f);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = gates.gameObject;
        Debug.Log("Fase A siap. Simpan scene untuk menyimpan gerbang zona.");
    }

    [MenuItem("Tools/Energi Bersih Quest/" + SetupName, true)]
    static bool CanSetup() => !EditorApplication.isPlayingOrWillChangePlaymode;

    static Material GetGateMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(GateMaterialPath);
        if (material != null) return material;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("Shader Sprites/Default untuk gerbang zona tidak ditemukan.");
            return null;
        }
        material = new Material(shader) { color = new Color(0.95f, 0.55f, 0.18f, 0.28f) };
        AssetDatabase.CreateAsset(material, GateMaterialPath);
        return material;
    }

    static void CreateGate(Transform parent, Terrain terrain, Material material, ZoneDefinition zone,
        Vector2 location, float rotation, float width)
    {
        if (parent.Find(zone.Label) != null) return;

        var root = new GameObject(zone.Label);
        root.transform.SetParent(parent, false);
        var position = new Vector3(location.x, 0f, location.y);
        if (terrain != null) position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
        Undo.RegisterCreatedObjectUndo(root, SetupName);

        var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barrier.name = "Penghalang";
        barrier.transform.SetParent(root.transform, false);
        barrier.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        barrier.transform.localScale = new Vector3(width, 4f, 0.22f);
        var renderer = barrier.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Undo.RegisterCreatedObjectUndo(barrier, SetupName);

        var label = new GameObject("Syarat Akses", typeof(RectTransform), typeof(TextMeshPro), typeof(BillboardText));
        label.transform.SetParent(root.transform, false);
        label.transform.localPosition = new Vector3(0f, 4.1f, 0f);
        var text = label.GetComponent<TextMeshPro>();
        text.rectTransform.sizeDelta = new Vector2(10f, 2.2f);
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 3.5f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(1f, 0.93f, 0.78f);
        text.enableWordWrapping = false;
        Undo.RegisterCreatedObjectUndo(label, SetupName);

        var gate = Undo.AddComponent<ZoneGate>(root);
        Undo.RecordObject(gate, SetupName);
        Undo.RecordObject(text, SetupName);
        gate.Configure(zone.Id, barrier.GetComponent<Collider>(), renderer, text);
    }
}
