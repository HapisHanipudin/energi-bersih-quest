using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Swaps the primitive blockouts for the Blender models in Assets/Models and decorates the island.
// Gameplay objects (pads, triggers, scripts on structure roots) are untouched: models only go
// under each structure's "Visuals" child, which is the designer handoff slot.
public static class ModelIntegrator
{
    const string ModelDir = "Assets/Models/";
    const string MatDir = "Assets/Models/Materials";

    static readonly Dictionary<string, string> StructureModels = new Dictionary<string, string>
    {
        { "PanelSurya_Custom", "SolarArray" },
        { "TurbinAngin_Custom", "WindTurbine" },
        { "Mikrohidro_Custom", "MicroHydro" },
        { "GarduPintar_Custom", "SmartSubstation" },
        { "Monumen_EnergiBersih", "CleanEnergyMonument" },
        { "PLTU_Fosil_Custom", "CoalPlant" },
    };

    [MenuItem("Tools/Energi Bersih Quest/Apply 3D Models")]
    public static void Apply()
    {
        ExtractMaterials();

        foreach (var kv in StructureModels)
        {
            var root = FindAny(kv.Key);
            if (root == null) { Debug.LogWarning("Structure not found: " + kv.Key); continue; }
            var visuals = root.transform.Find("Visuals");
            var model = ReplaceChildren(visuals, kv.Value);
            MoveRotate(visuals, model, "Rotor", "RotorPivot");
            MoveRotate(visuals, model, "Wheel", "WheelPivot");
        }

        foreach (var zone in new[] { "Village_Zone1", "Village_Zone2", "Village_Zone3" })
        {
            var z = GameObject.Find(zone);
            if (z == null) continue;
            foreach (Transform house in z.transform)
            {
                // Only swap the Visuals child; the StreetLamp sibling must survive.
                var vis = house.Find("Visuals");
                if (vis == null) { vis = new GameObject("Visuals").transform; vis.SetParent(house, false); }
                ReplaceChildren(vis, "VillageHouse");
                // Front door (-Z) faces the plaza.
                Vector3 toPlaza = -house.position; toPlaza.y = 0;
                house.rotation = Quaternion.LookRotation(-toPlaza.normalized, Vector3.up);
            }
        }
        RestoreStreetLamps();

        Decorate();
        PolishEnvironment();
        RenderSettings.fog = true;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("[Energi Bersih Quest] 3D models applied.");
    }

    // Earlier runs replaced whole houses and deleted their lamps. Rebuild one lamp per
    // house (off until its pad is bought) and relink each zone to its pad.
    public static void RestoreStreetLamps()
    {
        var map = new[] { new[] { "Village_Zone1", "Pad_2_TurbinAngin" }, new[] { "Village_Zone2", "Pad_3_Mikrohidro" }, new[] { "Village_Zone3", "Pad_4_GarduPintar" } };
        var pole = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/System/Mat_DarkMetal.mat");
        var bulbMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/System/Mat_HouseWall.mat"); // plain white while off
        foreach (var m in map)
        {
            var zone = FindAny(m[0]); var padGo = FindAny(m[1]);
            if (zone == null || padGo == null) continue;
            var lights = new List<Light>();
            int i = 0;
            foreach (Transform house in zone.transform)
            {
                i++;
                var lampT = house.Find("StreetLamp_" + i);
                if (lampT == null)
                {
                    lampT = new GameObject("StreetLamp_" + i).transform;
                    lampT.SetParent(house, false);
                    lampT.localPosition = new Vector3(2.8f, 0f, -2.6f);
                    var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    p.name = "Pole"; p.transform.SetParent(lampT, false);
                    p.transform.localPosition = new Vector3(0, 2f, 0); p.transform.localScale = new Vector3(0.16f, 2f, 0.16f);
                    if (pole) p.GetComponent<Renderer>().sharedMaterial = pole;
                    var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    b.name = "Bulb"; b.transform.SetParent(lampT, false);
                    b.transform.localPosition = new Vector3(0, 4.1f, 0); b.transform.localScale = Vector3.one * 0.45f;
                    Object.DestroyImmediate(b.GetComponent<Collider>());
                    if (bulbMat) b.GetComponent<Renderer>().sharedMaterial = bulbMat;
                    var l = b.AddComponent<Light>();
                    l.type = LightType.Point; l.color = new Color(1f, 0.84f, 0.48f); l.intensity = 2.2f; l.range = 12f; l.enabled = false;
                }
                lights.Add(lampT.GetComponentInChildren<Light>(true));
            }
            var pad = padGo.GetComponent<TycoonBuyPad>();
            pad.villageLightsToTurnOn = lights.ToArray();
            EditorUtility.SetDirty(pad);
        }
    }

    static GameObject FindAny(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == name && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    static GameObject ReplaceChildren(Transform parent, string model)
    {
        var keep = new List<Transform>();
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var c = parent.GetChild(i);
            if (c.GetComponent<Rotate>() != null) { keep.Add(c); continue; } // moved below, then removed
            Object.DestroyImmediate(c.gameObject);
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + model + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            string n = mf.gameObject.name;
            if (n == "Rotor" || n == "Wheel") continue;
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        return go;
    }

    static void MoveRotate(Transform visuals, GameObject model, string target, string oldPivot)
    {
        var dst = model.transform.Find(target);
        var old = visuals.Find(oldPivot);
        if (dst == null) { if (old != null) Object.DestroyImmediate(old.gameObject); return; }
        var r = dst.gameObject.AddComponent<Rotate>();
        // Same values the scene builder uses; re-runs no longer have the old pivot to copy from.
        bool rotor = target == "Rotor";
        r.rotationAxis = rotor ? Vector3.forward : Vector3.right;
        r.rotationSpeed = rotor ? 120f : 100f;
        r.scaleWithWindSpeed = rotor;
        if (old != null) Object.DestroyImmediate(old.gameObject);
    }

    // Pull materials out of the FBX files so they can be tuned (emission, smoothness).
    static void ExtractMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Models", "Materials");
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            bool changed = false;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(obj is Material m)) continue;
                string matPath = $"{MatDir}/{m.name}.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (existing == null)
                {
                    AssetDatabase.ExtractAsset(m, matPath);
                    existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                }
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), existing);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { MatDir }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            m.SetFloat("_Glossiness", m.name.Contains("Glass") ? 0.75f : 0.12f);
            m.SetFloat("_Metallic", m.name.Contains("Steel") ? 0.35f : 0f);
            if (m.name == "M_WindowGlow" || m.name == "M_BatteryGreen")
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                Color c = m.name == "M_WindowGlow" ? new Color(1f, 0.78f, 0.42f) : new Color(0.25f, 1f, 0.5f);
                m.SetColor("_EmissionColor", c * 1.2f);
            }
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
    }

    // Ocean to the horizon, sky ground tinted like the sea, warm paving for plaza and paths.
    static void PolishEnvironment()
    {
        var ocean = GameObject.Find("Ocean_Water");
        if (ocean != null) ocean.transform.localScale = new Vector3(200f, 1f, 200f); // 2 km plane
        var sky = RenderSettings.skybox;
        if (sky != null && sky.HasProperty("_GroundColor"))
        {
            sky = new Material(sky) { name = "Sky_EnergiBersih" };
            sky.SetColor("_GroundColor", new Color(0.16f, 0.36f, 0.55f));
            AssetDatabase.CreateAsset(sky, "Assets/Art/Sky_EnergiBersih.mat");
            RenderSettings.skybox = sky;
        }
        var paving = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/M_Paving.mat");
        if (paving == null)
        {
            paving = new Material(Shader.Find("Standard")) { color = new Color(0.78f, 0.70f, 0.58f) };
            paving.SetFloat("_Glossiness", 0.08f);
            AssetDatabase.CreateAsset(paving, "Assets/Art/M_Paving.mat");
        }
        var water = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/M_Water.mat");
        if (water == null)
        {
            water = new Material(Shader.Find("Standard")) { color = new Color(0.16f, 0.55f, 0.72f) };
            water.SetFloat("_Glossiness", 0.92f);
            water.SetFloat("_Metallic", 0.1f);
            AssetDatabase.CreateAsset(water, "Assets/Art/M_Water.mat");
        }
        foreach (var n in new[] { "Ocean_Water", "River_Water" })
        {
            var g = GameObject.Find(n);
            if (g != null) g.GetComponent<Renderer>().sharedMaterial = water;
        }
        foreach (var n in new[] { "PosPusat_Plaza", "Path_North", "Path_East", "Path_West", "Path_SouthWest" })
        {
            var g = GameObject.Find(n);
            if (g != null) g.GetComponent<Renderer>().sharedMaterial = paving;
        }
    }

    // Deterministic scatter of trees and rocks on open grass.
    static void Decorate()
    {
        var old = GameObject.Find("Decor_Nature");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Decor_Nature").transform;
        var env = GameObject.Find("Environment_DesignSlot");
        if (env != null) root.SetParent(env.transform, false);

        var terrain = Object.FindObjectOfType<Terrain>();
        if (terrain == null) return;

        // Keep-out zones: plaza, paths, pads, structures, houses, river.
        var blockers = new List<Vector4>(); // xyz = position, w = keep-out radius
        foreach (var p in Object.FindObjectsOfType<TycoonBuyPad>(true)) { var q = p.transform.position; blockers.Add(new Vector4(q.x, q.y, q.z, 5f)); }
        foreach (var s in new[] { "Tycoon_Structures", "Village_Zone1", "Village_Zone2", "Village_Zone3" })
        {
            var g = GameObject.Find(s);
            if (g == null) continue;
            foreach (Transform c in g.transform)
                blockers.Add(new Vector4(c.position.x, c.position.y, c.position.z, c.name.StartsWith("PLTU") ? 16f : 7f));
        }

        var rng = new System.Random(7);
        var tA = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Tree_A.fbx");
        var tB = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Tree_B.fbx");
        var rock = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Rock_A.fbx");
        int placed = 0, tries = 0;
        var used = new List<Vector3>();
        while (placed < 55 && tries++ < 3000)
        {
            float x = (float)(rng.NextDouble() * 76 - 38), z = (float)(rng.NextDouble() * 76 - 38);
            var pos = new Vector3(x, 0, z);
            float y = terrain.SampleHeight(pos) + terrain.transform.position.y;
            if (y < -0.3f) continue;                                // beach / river
            if (Mathf.Abs(x + 16f) < 5f) continue;                  // river banks
            if (new Vector2(x, z).magnitude < 11f) continue;        // plaza
            if (Mathf.Abs(x) < 3.5f && z > -2 && z < 16) continue;  // north path
            if (Mathf.Abs(z - 4.5f) < 3f && x > -17 && x < 18) continue; // east/west paths
            if (Mathf.Abs(x + 6f) < 3f && z < -1 && z > -16) continue;   // south-west path
            bool blocked = false;
            foreach (var b in blockers) if (new Vector2(b.x - x, b.z - z).magnitude < b.w) { blocked = true; break; }
            foreach (var u in used) if (new Vector2(u.x - x, u.z - z).magnitude < 4f) { blocked = true; break; }
            if (blocked) continue;

            bool isRock = placed % 5 == 4;
            var prefab = isRock ? rock : (rng.NextDouble() < 0.55 ? tA : tB);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            go.transform.position = new Vector3(x, y - 0.05f, z);
            go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            float s = isRock ? 0.7f + (float)rng.NextDouble() * 0.8f : 0.85f + (float)rng.NextDouble() * 0.4f;
            go.transform.localScale = Vector3.one * s;
            go.isStatic = true;
            if (isRock) { var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.45f, 0); bc.size = new Vector3(1.5f, 0.9f, 1.2f); }
            else { var cc = go.AddComponent<CapsuleCollider>(); cc.radius = 0.35f; cc.height = 4f; cc.center = new Vector3(0, 2f, 0); }
            used.Add(go.transform.position);
            placed++;
        }

        // Bushes: small sunk Tree_A canopies that fill bare lawns around houses and plaza edges.
        int bushes = 0; tries = 0;
        while (bushes < 32 && tries++ < 3000)
        {
            float x = (float)(rng.NextDouble() * 70 - 35), z = (float)(rng.NextDouble() * 70 - 35);
            var pos = new Vector3(x, 0, z);
            float y = terrain.SampleHeight(pos) + terrain.transform.position.y;
            if (y < -0.2f || Mathf.Abs(x + 16f) < 4f || new Vector2(x, z).magnitude < 10f) continue;
            if (Mathf.Abs(x) < 3f && z > -2 && z < 16) continue;
            if (Mathf.Abs(z - 4.5f) < 2.5f && x > -17 && x < 18) continue;
            if (Mathf.Abs(x + 6f) < 2.5f && z < -1 && z > -16) continue;
            bool blocked = false;
            foreach (var b in blockers) if (new Vector2(b.x - x, b.z - z).magnitude < b.w * 0.6f) { blocked = true; break; }
            foreach (var u in used) if (new Vector2(u.x - x, u.z - z).magnitude < 2.5f) { blocked = true; break; }
            if (blocked) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(tA, root);
            go.name = "Bush";
            float s = 0.45f + (float)rng.NextDouble() * 0.2f;
            go.transform.position = new Vector3(x, y - 1.4f * s, z);
            go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            go.transform.localScale = new Vector3(s * 1.2f, s, s * 1.2f);
            go.isStatic = true;
            used.Add(go.transform.position);
            bushes++;
        }

        // Rock clusters along both river banks.
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -26f + i * 9f + (float)rng.NextDouble() * 3f;
            if (z > 4f && z < 14f) continue; // keep the micro hydro clear
            for (int k = 0; k < 2 + rng.Next(2); k++)
            {
                float x = -16f + side * (3.6f + (float)rng.NextDouble() * 1.2f);
                var pos = new Vector3(x, 0, z + k * 1.3f);
                float y = terrain.SampleHeight(pos) + terrain.transform.position.y;
                if (y < -0.6f) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(rock, root);
                go.transform.position = new Vector3(pos.x, y - 0.1f, pos.z);
                go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                float s = 0.5f + (float)rng.NextDouble() * 0.5f;
                go.transform.localScale = new Vector3(s, s * 0.65f, s);
                go.isStatic = true;
            }
        }
    }

    [MenuItem("Tools/Energi Bersih Quest/Re-scatter Nature")]
    public static void ScatterOnly()
    {
        Decorate();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
}
