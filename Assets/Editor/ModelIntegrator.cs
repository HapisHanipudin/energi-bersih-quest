using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Swaps primitive blockouts for 3D models, integrates the new Stylized Oak Tree,
// new PBR StreetLamp (day-off / night-on), and new Round Flat Glowing Buttons.
public static class ModelIntegrator
{
    const string ModelDir = "Assets/Models/";
    const string MatDir = "Assets/Models/Materials";
    const string SysMatDir = "Assets/Materials/System";

    public const string NewTreeFbxPath = "Assets/stylized-tree/source/oak 01.fbx";
    public const string NewTreeLeafTexPath = "Assets/stylized-tree/textures/leaf01.png";
    public const string NewTreeAoTexPath = "Assets/stylized-tree/textures/internal_ground_ao_texture.jpeg";

    public const string NewLampFbxPath = "Assets/street-lamp/source/StreetLamp/StreetLamp.fbx";
    public const string NewLampTexDir = "Assets/street-lamp/textures/";

    public const string NewButtonFbxPath = "Assets/button-round-flat/source/Button Round Flat/Button Round Flat/Buttons_Cyrcle_1.fbx";
    public const string NewButtonTexDir = "Assets/button-round-flat/source/Button Round Flat/Button Round Flat/";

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
            PowerPlantController.ConfigureStructure(root);
        }

        foreach (var zone in new[] { "Village_Zone1", "Village_Zone2", "Village_Zone3" })
        {
            var z = GameObject.Find(zone);
            if (z == null) continue;
            foreach (Transform house in z.transform)
            {
                var vis = house.Find("Visuals");
                if (vis == null) { vis = new GameObject("Visuals").transform; vis.SetParent(house, false); }
                ReplaceChildren(vis, "VillageHouse");
                Vector3 toPlaza = -house.position; toPlaza.y = 0;
                if (toPlaza.sqrMagnitude > 0.01f)
                    house.rotation = Quaternion.LookRotation(-toPlaza.normalized, Vector3.up);
            }
        }

        RestoreStreetLamps();
        ApplyPlazaStreetLamps();
        ApplyRoundButtonsToAllPads();
        Decorate();
        PolishEnvironment();
        UpgradePlayerCharacterAndCamera();

        RenderSettings.fog = true;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("[Energi Bersih Quest] Semua aset 3D baru (Pohon, Lampu Jalan, Tombol Bulat, Karakter & Label Pembangkit) berhasil diterapkan.");
    }

    static void EnsureFolderPath(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolderPath(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    static Texture2D LoadTexture(string path, bool isNormalMap = false)
    {
        if (isNormalMap)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ===================== NEW STREET LAMP ASSET =====================

    static Material GetOrCreateStreetLampMaterial()
    {
        EnsureFolderPath(SysMatDir);
        string matPath = SysMatDir + "/Mat_NewStreetLamp.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, matPath);
        }

        Texture2D baseCol = LoadTexture(NewLampTexDir + "StreetLamp_01 - Default_BaseColor.png");
        Texture2D metallic = LoadTexture(NewLampTexDir + "StreetLamp_01 - Default_Metallic.png");
        Texture2D normal = LoadTexture(NewLampTexDir + "StreetLamp_01 - Default_Normal.png", true);
        Texture2D ao = LoadTexture(NewLampTexDir + "StreetLamp_01 - Default_AO.png");

        mat.color = Color.white;
        if (baseCol != null) mat.SetTexture("_MainTex", baseCol);
        if (metallic != null)
        {
            mat.SetTexture("_MetallicGlossMap", metallic);
            mat.EnableKeyword("_METALLICGLOSSMAP");
        }
        mat.SetFloat("_Glossiness", 0.45f);
        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (ao != null)
        {
            mat.SetTexture("_OcclusionMap", ao);
        }
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material GetOrCreateLampBulbMaterial()
    {
        EnsureFolderPath(SysMatDir);
        string matPath = SysMatDir + "/Mat_StreetLampBulb.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        Color warm = new Color(1f, 0.88f, 0.56f);
        mat.color = warm;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", warm * 2.2f);
        mat.SetFloat("_Glossiness", 0.8f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static StreetLampController BuildStreetLampInstance(Transform parent, string name, Vector3 localPos, float targetHeight = 4.3f)
    {
        Transform old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject lampRoot = new GameObject(name);
        lampRoot.transform.SetParent(parent, false);
        lampRoot.transform.localPosition = localPos;
        lampRoot.transform.localRotation = Quaternion.identity;

        GameObject lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NewLampFbxPath);
        Material lampMat = GetOrCreateStreetLampMaterial();
        Material bulbMat = GetOrCreateLampBulbMaterial();

        Vector3 lanternCenterLocal = new Vector3(0f, targetHeight * 0.86f, 0f);

        if (lampPrefab != null)
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab, lampRoot.transform);
            model.name = "StreetLampModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in rends)
            {
                int count = Mathf.Max(1, r.sharedMaterials.Length);
                Material[] mats = new Material[count];
                for (int i = 0; i < count; i++) mats[i] = lampMat;
                r.sharedMaterials = mats;
            }

            // Normalisasi tinggi model ke targetHeight & pastikan dasar tiang tepat di tanah (y = 0)
            Bounds b = ComputeHierarchyWorldBounds(model);
            if (b.size.y > 0.001f)
            {
                float scaleFactor = targetHeight / b.size.y;
                model.transform.localScale = Vector3.one * scaleFactor;
                b = ComputeHierarchyWorldBounds(model);
                Vector3 worldOffset = lampRoot.transform.position - new Vector3(b.center.x, b.min.y, b.center.z);
                model.transform.position += worldOffset;

                // Cari titik kap lampu atas (Box030 / Cylinder003) jika ada untuk posisi bohlam presisi
                Transform lanternNode = FindChildRecursive(model.transform, "Box030");
                if (lanternNode == null) lanternNode = FindChildRecursive(model.transform, "Box029");
                if (lanternNode != null)
                {
                    lanternCenterLocal = lampRoot.transform.InverseTransformPoint(lanternNode.position);
                }
                else
                {
                    b = ComputeHierarchyWorldBounds(model);
                    lanternCenterLocal = new Vector3(0f, (b.max.y - lampRoot.transform.position.y) * 0.88f, 0f);
                }
            }

            CapsuleCollider poleCol = lampRoot.AddComponent<CapsuleCollider>();
            poleCol.radius = 0.18f;
            poleCol.height = targetHeight;
            poleCol.center = new Vector3(0f, targetHeight * 0.5f, 0f);
        }
        else
        {
            // Fallback jika FBX belum ter-import
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            pole.transform.SetParent(lampRoot.transform, false);
            pole.transform.localPosition = new Vector3(0f, 2f, 0f);
            pole.transform.localScale = new Vector3(0.16f, 2f, 0.16f);
        }

        // Bola lampu bercahaya + Point Light di kap atas StreetLamp
        GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulb.name = "LampBulbGlow";
        bulb.transform.SetParent(lampRoot.transform, false);
        bulb.transform.localPosition = lanternCenterLocal;
        bulb.transform.localScale = Vector3.one * 0.24f;
        Object.DestroyImmediate(bulb.GetComponent<Collider>());
        Renderer bulbRend = bulb.GetComponent<Renderer>();
        bulbRend.sharedMaterial = bulbMat;
        bulbRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Light pt = bulb.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1f, 0.88f, 0.56f);
        pt.intensity = 2.6f;
        pt.range = 15f;

        StreetLampController ctrl = lampRoot.AddComponent<StreetLampController>();
        ctrl.pointLight = pt;
        ctrl.bulbRenderer = bulbRend;
        ctrl.isPowered = true;
        ctrl.RefreshLampState(StreetLampController.IsCurrentlyNight());

        return ctrl;
    }

    public static void RestoreStreetLamps()
    {
        var map = new[]
        {
            new[] { "Village_Zone1", "Pad_2_TurbinAngin" },
            new[] { "Village_Zone2", "Pad_3_Mikrohidro" },
            new[] { "Village_Zone3", "Pad_4_GarduPintar" }
        };

        foreach (var m in map)
        {
            var zone = FindAny(m[0]);
            var padGo = FindAny(m[1]);
            if (zone == null) continue;
            var lights = new List<Light>();
            int i = 0;
            foreach (Transform house in zone.transform)
            {
                i++;
                StreetLampController lampCtrl = BuildStreetLampInstance(house, "StreetLamp_" + i, new Vector3(2.8f, 0f, -2.6f), 4.3f);
                if (lampCtrl != null && lampCtrl.pointLight != null)
                    lights.Add(lampCtrl.pointLight);
            }
            if (padGo != null)
            {
                var pad = padGo.GetComponent<TycoonBuyPad>();
                if (pad != null)
                {
                    pad.villageLightsToTurnOn = lights.ToArray();
                    EditorUtility.SetDirty(pad);
                }
            }
        }
    }

    public static void ApplyPlazaStreetLamps()
    {
        GameObject env = GameObject.Find("Environment_DesignSlot");
        if (env == null) return;

        Transform existing = env.transform.Find("Plaza_StreetLamps");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject group = new GameObject("Plaza_StreetLamps");
        group.transform.SetParent(env.transform, false);

        Vector3[] positions =
        {
            new Vector3(-5.2f, 0f, -4.8f),
            new Vector3(5.2f, 0f, -4.8f),
            new Vector3(-2.6f, 0f, 10.5f),
            new Vector3(2.6f, 0f, 10.5f),
            new Vector3(9.5f, 0f, 2.5f),
            new Vector3(-9.5f, 0f, 2.0f)
        };

        Terrain terrain = Object.FindObjectOfType<Terrain>();
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 p = positions[i];
            if (terrain != null)
                p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            BuildStreetLampInstance(group.transform, $"PlazaLamp_{i + 1}", p, 4.3f);
        }
    }

    // ===================== NEW ROUND FLAT BUTTON ASSET =====================

    static Material GetOrCreateRoundButtonMaterial(string suffix, string baseTexName, Color tint, bool enableEmission)
    {
        EnsureFolderPath(SysMatDir);
        string matPath = $"{SysMatDir}/Mat_RoundButton_{suffix}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, matPath);
        }

        Texture2D baseTex = LoadTexture(NewButtonTexDir + baseTexName);
        Texture2D metTex = LoadTexture(NewButtonTexDir + "Button_Cyrcle_1_Metallic.png");
        Texture2D normTex = LoadTexture(NewButtonTexDir + "Button_Cyrcle_1_Normal.png", true);
        Texture2D aoTex = LoadTexture(NewButtonTexDir + "Button_Cyrcle_1_Occlusion.png");

        mat.color = tint;
        if (baseTex != null) mat.SetTexture("_MainTex", baseTex);
        if (metTex != null)
        {
            mat.SetTexture("_MetallicGlossMap", metTex);
            mat.EnableKeyword("_METALLICGLOSSMAP");
        }
        mat.SetFloat("_Glossiness", 0.55f);
        if (normTex != null)
        {
            mat.SetTexture("_BumpMap", normTex);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (aoTex != null) mat.SetTexture("_OcclusionMap", aoTex);

        if (enableEmission)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static void ApplyRoundButtonsToAllPads()
    {
        GameObject btnPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NewButtonFbxPath);
        if (btnPrefab == null)
        {
            Debug.LogWarning("[Energi Bersih Quest] Buttons_Cyrcle_1.fbx tidak ditemukan di: " + NewButtonFbxPath);
            return;
        }

        Material matGreen = GetOrCreateRoundButtonMaterial("Green", "Button_Cyrcle_1_Base_Green.png", Color.white, true);
        Material matRed = GetOrCreateRoundButtonMaterial("Red", "Button_Cyrcle_1_Base_Red.png", Color.white, false);
        Material matYellow = GetOrCreateRoundButtonMaterial("Yellow", "Button_Cyrcle_1_Base_Yellow.png", Color.white, true);
        Material matBlue = GetOrCreateRoundButtonMaterial("Blue", "Button_Cyrcle_1_Base_Blue.png", Color.white, false);

        foreach (TycoonBuyPad pad in Object.FindObjectsOfType<TycoonBuyPad>(true))
        {
            if (!pad.gameObject.scene.IsValid()) continue;
            GameObject model = AttachCenteredRoundButton(pad.transform, btnPrefab, 3.1f);

            Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
            Renderer capRend = null;
            Transform capTrans = null;
            foreach (Renderer r in rends)
            {
                r.sharedMaterial = matGreen;
                if (r.name.Contains("_Button"))
                {
                    capRend = r;
                    capTrans = r.transform;
                }
            }

            pad.buttonRenderers = rends;
            pad.buttonCapRenderer = capRend != null ? capRend : (rends.Length > 0 ? rends[0] : null);
            pad.buttonCapTransform = capTrans;
            pad.affordableGreenMaterial = matGreen;
            pad.lockedRedMaterial = matRed;
            pad.padRenderer = pad.buttonCapRenderer;

            // Pastikan lampu cahaya hijau tombol tersedia
            Transform lightT = pad.transform.Find("PadGlowLight");
            if (lightT == null)
            {
                GameObject lgo = new GameObject("PadGlowLight");
                lgo.transform.SetParent(pad.transform, false);
                lgo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                Light l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.18f, 1f, 0.48f);
                l.range = 5.5f;
                l.intensity = 2.2f;
                pad.padGlowLight = l;
            }
            else
            {
                pad.padGlowLight = lightT.GetComponent<Light>();
            }

            EditorUtility.SetDirty(pad);
        }

        foreach (EnergyCollectorPad col in Object.FindObjectsOfType<EnergyCollectorPad>(true))
        {
            if (!col.gameObject.scene.IsValid()) continue;
            GameObject model = AttachCenteredRoundButton(col.transform, btnPrefab, 3.3f);
            Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in rends) r.sharedMaterial = matBlue;
            col.buttonRenderers = rends;
            col.readyYellowMaterial = matYellow;
            col.emptyBlueMaterial = matBlue;
            if (rends.Length > 0) col.padRenderer = rends[0];
            EditorUtility.SetDirty(col);
        }

        AssetDatabase.SaveAssets();
    }

    static GameObject AttachCenteredRoundButton(Transform padTransform, GameObject btnPrefab, float targetDiameter)
    {
        // Hapus kotak PadPlate lama & model sebelumnya
        Transform oldPlate = padTransform.Find("PadPlate");
        if (oldPlate != null) Object.DestroyImmediate(oldPlate.gameObject);
        Transform oldBtn = padTransform.Find("RoundButtonModel");
        if (oldBtn != null) Object.DestroyImmediate(oldBtn.gameObject);

        GameObject holder = new GameObject("RoundButtonModel");
        holder.transform.SetParent(padTransform, false);
        holder.transform.localPosition = Vector3.zero;
        holder.transform.localRotation = Quaternion.identity;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(btnPrefab, holder.transform);
        inst.name = "Buttons_Cyrcle_1";
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        // Di dalam FBX Buttons_Cyrcle_1, child mesh memiliki offset X = -100cm; nolkan X & Z lokal agar presisi di tengah!
        foreach (Transform child in inst.transform)
        {
            Vector3 lp = child.localPosition;
            child.localPosition = new Vector3(0f, lp.y, 0f);
        }

        // Ukur bounds dunia lalu skalakan diameter ke targetDiameter (mis. 3.1m) dan ratakan ke tanah pad
        bool wasActive = padTransform.gameObject.activeSelf;
        if (!wasActive) padTransform.gameObject.SetActive(true);

        Bounds b = ComputeHierarchyWorldBounds(inst);
        float maxXZ = Mathf.Max(b.size.x, b.size.z);
        if (maxXZ > 0.001f)
        {
            float scale = targetDiameter / maxXZ;
            inst.transform.localScale = new Vector3(scale, scale * 0.85f, scale);
            b = ComputeHierarchyWorldBounds(inst);
            Vector3 delta = padTransform.position - new Vector3(b.center.x, b.min.y, b.center.z);
            inst.transform.position += delta;
        }

        if (!wasActive) padTransform.gameObject.SetActive(false);
        return holder;
    }

    // ===================== NEW STYLIZED TREE ASSET =====================

    static void PrepareStylizedTreeMaterials(out Material leafMat, out Material trunkMat)
    {
        EnsureFolderPath(SysMatDir);
        string leafPath = SysMatDir + "/Mat_StylizedOak_Leaf.mat";
        string trunkPath = SysMatDir + "/Mat_StylizedOak_Trunk.mat";

        leafMat = AssetDatabase.LoadAssetAtPath<Material>(leafPath);
        if (leafMat == null)
        {
            leafMat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(leafMat, leafPath);
        }
        Texture2D leafTex = LoadTexture(NewTreeLeafTexPath);
        if (leafTex != null) leafMat.SetTexture("_MainTex", leafTex);
        // Warna hijau segar sesuai diffuse asli FBX oak 01 (0.68, 1.0, 0.56)
        leafMat.color = new Color(0.68f, 0.96f, 0.54f);
        leafMat.SetFloat("_Glossiness", 0.14f);
        leafMat.SetFloat("_Metallic", 0f);
        leafMat.enableInstancing = true;
        EditorUtility.SetDirty(leafMat);

        trunkMat = AssetDatabase.LoadAssetAtPath<Material>(trunkPath);
        if (trunkMat == null)
        {
            trunkMat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(trunkMat, trunkPath);
        }
        Texture2D aoTex = LoadTexture(NewTreeAoTexPath);
        if (aoTex != null) trunkMat.SetTexture("_OcclusionMap", aoTex);
        trunkMat.color = new Color(0.50f, 0.32f, 0.18f);
        trunkMat.SetFloat("_Glossiness", 0.10f);
        trunkMat.SetFloat("_Metallic", 0f);
        trunkMat.enableInstancing = true;
        EditorUtility.SetDirty(trunkMat);
    }

    // ===================== PLAYER THIRD-PERSON UPGRADE =====================

    public static void UpgradePlayerCharacterAndCamera()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return;
        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc == null) return;

        pc.EnsureCharacterVisualModel();

        // Posisikan kamera di belakang karakter juga di Edit Mode agar preview Scene/Game langsung dari belakang!
        if (pc.cameraTransform != null)
        {
            pc.cameraTransform.localPosition = new Vector3(0f, 2.35f, -4.1f);
            pc.cameraTransform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            EditorUtility.SetDirty(pc.cameraTransform);
        }
        EditorUtility.SetDirty(pc);
    }

    // ===================== HELPERS =====================

    static Bounds ComputeHierarchyWorldBounds(GameObject root)
    {
        Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return new Bounds(root.transform.position, Vector3.one);
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++)
            b.Encapsulate(rends[i].bounds);
        return b;
    }

    static Transform FindChildRecursive(Transform parent, string exactName)
    {
        if (parent.name == exactName) return parent;
        foreach (Transform c in parent)
        {
            Transform found = FindChildRecursive(c, exactName);
            if (found != null) return found;
        }
        return null;
    }

    static GameObject FindAny(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == name && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    static GameObject ReplaceChildren(Transform parent, string model)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var c = parent.GetChild(i);
            if (c.GetComponent<Rotate>() != null) continue;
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
            if (mf.gameObject.GetComponent<MeshCollider>() == null)
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        return go;
    }

    static void MoveRotate(Transform visuals, GameObject model, string target, string oldPivot)
    {
        var dst = model.transform.Find(target);
        var old = visuals.Find(oldPivot);
        if (dst == null) { if (old != null) Object.DestroyImmediate(old.gameObject); return; }
        var r = dst.gameObject.GetComponent<Rotate>();
        if (r == null) r = dst.gameObject.AddComponent<Rotate>();
        bool rotor = target == "Rotor";
        r.rotationAxis = rotor ? Vector3.forward : Vector3.right;
        r.rotationSpeed = rotor ? 120f : 100f;
        r.scaleWithWindSpeed = rotor;
        if (old != null) Object.DestroyImmediate(old.gameObject);
    }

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

    static void PolishEnvironment()
    {
        var ocean = GameObject.Find("Ocean_Water");
        if (ocean != null) ocean.transform.localScale = new Vector3(200f, 1f, 200f);
        var sky = RenderSettings.skybox;
        if (sky != null && sky.HasProperty("_GroundColor") && sky.name != "Sky_EnergiBersih")
        {
            var existingSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sky_EnergiBersih.mat");
            if (existingSky == null)
            {
                existingSky = new Material(sky) { name = "Sky_EnergiBersih" };
                existingSky.SetColor("_GroundColor", new Color(0.16f, 0.36f, 0.55f));
                AssetDatabase.CreateAsset(existingSky, "Assets/Art/Sky_EnergiBersih.mat");
            }
            RenderSettings.skybox = existingSky;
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

    // Scatter pohon baru Stylized Oak (oak 01.fbx) + batu alam di pulau
    public static void Decorate()
    {
        var old = GameObject.Find("Decor_Nature");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Decor_Nature").transform;
        var env = GameObject.Find("Environment_DesignSlot");
        if (env != null) root.SetParent(env.transform, false);

        var terrain = Object.FindObjectOfType<Terrain>();

        var blockers = new List<Vector4>();
        foreach (var p in Object.FindObjectsOfType<TycoonBuyPad>(true))
        {
            if (!p.gameObject.scene.IsValid()) continue;
            var q = p.transform.position;
            blockers.Add(new Vector4(q.x, q.y, q.z, 5.5f));
        }
        foreach (var s in new[] { "Tycoon_Structures", "Village_Zone1", "Village_Zone2", "Village_Zone3" })
        {
            var g = GameObject.Find(s);
            if (g == null) continue;
            foreach (Transform c in g.transform)
                blockers.Add(new Vector4(c.position.x, c.position.y, c.position.z, c.name.StartsWith("PLTU") ? 16f : 7.5f));
        }

        var rng = new System.Random(7);
        var newTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NewTreeFbxPath);
        if (newTreePrefab == null)
            newTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Tree_A.fbx");
        var rock = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Rock_A.fbx");

        PrepareStylizedTreeMaterials(out Material leafMat, out Material trunkMat);

        // Hitung tinggi bawaan prefab pohon sekali supaya semua pohon diskalakan proporsional (~5.0m - 6.8m)
        float rawTreeHeight = 0.564f;
        if (newTreePrefab != null)
        {
            GameObject probe = (GameObject)PrefabUtility.InstantiatePrefab(newTreePrefab);
            Bounds pb = ComputeHierarchyWorldBounds(probe);
            if (pb.size.y > 0.001f) rawTreeHeight = pb.size.y;
            Object.DestroyImmediate(probe);
        }

        int placed = 0, tries = 0;
        var used = new List<Vector3>();
        // 42 objek alam (pohon oak baru GPU-instanced + batu) agar rimbun sekaligus ringan
        while (placed < 42 && tries++ < 3000)
        {
            float x = (float)(rng.NextDouble() * 76 - 38), z = (float)(rng.NextDouble() * 76 - 38);
            var pos = new Vector3(x, 0, z);
            float y = terrain != null ? (terrain.SampleHeight(pos) + terrain.transform.position.y) : 0f;
            if (y < -0.3f) continue;
            if (Mathf.Abs(x + 16f) < 5.2f) continue;
            if (new Vector2(x, z).magnitude < 11.5f) continue;
            if (Mathf.Abs(x) < 3.8f && z > -2 && z < 16) continue;
            if (Mathf.Abs(z - 4.5f) < 3.2f && x > -17 && x < 18) continue;
            if (Mathf.Abs(x + 6f) < 3.2f && z < -1 && z > -16) continue;

            bool blocked = false;
            foreach (var b in blockers) if (new Vector2(b.x - x, b.z - z).magnitude < b.w) { blocked = true; break; }
            foreach (var u in used) if (new Vector2(u.x - x, u.z - z).magnitude < 5.0f) { blocked = true; break; }
            if (blocked) continue;

            bool isRock = placed % 5 == 4 && rock != null;
            var prefab = isRock ? rock : newTreePrefab;
            if (prefab == null) continue;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);

            if (isRock)
            {
                float s = 0.7f + (float)rng.NextDouble() * 0.8f;
                go.transform.localScale = Vector3.one * s;
                go.transform.position = new Vector3(x, y - 0.05f, z);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, 0.45f, 0);
                bc.size = new Vector3(1.5f, 0.9f, 1.2f);
            }
            else
            {
                go.name = $"StylizedOak_{placed + 1}";
                float desiredHeight = 4.8f + (float)rng.NextDouble() * 2.2f; // 4.8m - 7.0m
                float scaleFactor = desiredHeight / rawTreeHeight;
                go.transform.localScale = Vector3.one * scaleFactor;
                go.transform.position = new Vector3(x, y - 0.05f, z);

                // Terapkan material daun & batang pohon baru
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] current = r.sharedMaterials;
                    Material[] updated = new Material[current.Length];
                    for (int m = 0; m < current.Length; m++)
                    {
                        string matName = current[m] != null ? current[m].name.ToLowerInvariant() : r.name.ToLowerInvariant();
                        bool isLeaf = matName.Contains("leaf") || r.name == "oak 01";
                        updated[m] = isLeaf ? leafMat : trunkMat;
                    }
                    r.sharedMaterials = updated;
                }

                // Collider batang pohon dalam ruang lokal sesuai scaleFactor
                var cc = go.AddComponent<CapsuleCollider>();
                cc.radius = 0.42f / scaleFactor;
                cc.height = 3.6f / scaleFactor;
                cc.center = new Vector3(0f, 1.8f / scaleFactor, 0f);
            }

            go.isStatic = true;
            used.Add(go.transform.position);
            placed++;
        }

        // Gugusan batu di tepi sungai
        if (rock != null && terrain != null)
        {
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -26f + i * 9f + (float)rng.NextDouble() * 3f;
                if (z > 4f && z < 14f) continue;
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
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Energi Bersih Quest/Re-scatter Nature")]
    public static void ScatterOnly()
    {
        Decorate();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
}
