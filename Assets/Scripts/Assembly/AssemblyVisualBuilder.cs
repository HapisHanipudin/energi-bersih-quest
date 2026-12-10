using TMPro;
using UnityEngine;

/// <summary>
/// Pembangun visual primitif 3D, material highlight, dan label billboard
/// agar komponen, hologram socket, dan hasil rakitan berbagi satu sumber kode.
/// </summary>
public static class AssemblyVisualBuilder
{
    public static Material CreateLitMaterial(Color albedo, float metallic, float smoothness, Color emission = default)
    {
        Shader sh = Shader.Find("Standard");
        Material m = new Material(sh != null ? sh : Shader.Find("Diffuse"));
        m.color = albedo;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (emission.maxColorComponent > 0.01f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
        }
        return m;
    }

    public static Material CreateHologramMaterial(Color tint)
    {
        Shader sh = Shader.Find("Standard");
        Material m = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        if (m.HasProperty("_Mode"))
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
        }
        m.color = tint;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(tint.r, tint.g, tint.b, 1f) * 0.9f);
        return m;
    }

    public static TMP_Text CreateFloatingLabel(Transform parent, string name, Vector3 localPos, float fontSize = 3.2f)
    {
        GameObject labelObj = new GameObject(name);
        labelObj.transform.SetParent(parent, false);
        labelObj.transform.localPosition = localPos;

        TextMeshPro tmp = labelObj.AddComponent<TextMeshPro>();
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.richText = true;
        TMP_FontAsset boldFont = Application.isPlaying ? ThemeUI.FontBold : ResolveProjectFont();
        tmp.font = boldFont != null ? boldFont : ResolveProjectFont();

        if (Application.isPlaying && tmp.font != null)
        {
            // Beri outline gelap tipis agar teks 3D selalu tajam terhadap langit dan pepohonan
            tmp.outlineWidth = 0.20f;
            tmp.outlineColor = new Color32(28, 20, 10, 235);
        }

        RectTransform rt = labelObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(10f, 3f);

        labelObj.AddComponent<BillboardText>();
        return tmp;
    }

    public static TMP_FontAsset ResolveProjectFont()
    {
        TMP_Text existing = Object.FindObjectOfType<TMP_Text>(true);
        if (existing != null && existing.font != null)
            return existing.font;
        return TMP_Settings.defaultFontAsset;
    }

    /// <summary>
    /// Membentuk child "Visuals" dari prefab atau primitif sesuai componentId.
    /// </summary>
    public static Transform BuildComponentVisuals(
        Transform parent, string componentId, bool hologramMode, Material hologramMat = null, GameObject prefabOverride = null)
    {
        Transform existing = parent.Find("Visuals");
        if (existing != null)
        {
            if (Application.isPlaying)
            {
                existing.gameObject.SetActive(false);
                existing.name = "Visuals_Old";
                Object.Destroy(existing.gameObject);
            }
            else Object.DestroyImmediate(existing.gameObject);
        }

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(parent, false);

        if (prefabOverride != null)
        {
            GameObject model = Object.Instantiate(prefabOverride, visuals.transform, false);
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            if (hologramMode)
            {
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        materials[i] = hologramMat;
                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }
            return visuals.transform;
        }

        string id = (componentId ?? "").ToLowerInvariant();
        if (id.Contains("pondasi"))
        {
            Material concrete = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.56f, 0.58f, 0.60f), 0.05f, 0.15f);
            Material bolts = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.78f, 0.80f, 0.84f), 0.7f, 0.6f);
            AddPart(PrimitiveType.Cube, "Slab", visuals.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.5f, 0.24f, 1.3f), Vector3.zero, concrete, hologramMode);
            AddPart(PrimitiveType.Cylinder, "AnchorFL", visuals.transform, new Vector3(-0.52f, 0.28f, 0.42f), new Vector3(0.12f, 0.08f, 0.12f), Vector3.zero, bolts, hologramMode);
            AddPart(PrimitiveType.Cylinder, "AnchorFR", visuals.transform, new Vector3(0.52f, 0.28f, 0.42f), new Vector3(0.12f, 0.08f, 0.12f), Vector3.zero, bolts, hologramMode);
            AddPart(PrimitiveType.Cylinder, "AnchorBL", visuals.transform, new Vector3(-0.52f, 0.28f, -0.42f), new Vector3(0.12f, 0.08f, 0.12f), Vector3.zero, bolts, hologramMode);
            AddPart(PrimitiveType.Cylinder, "AnchorBR", visuals.transform, new Vector3(0.52f, 0.28f, -0.42f), new Vector3(0.12f, 0.08f, 0.12f), Vector3.zero, bolts, hologramMode);
        }
        else if (id.Contains("rangka"))
        {
            Material steel = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.72f, 0.76f, 0.82f), 0.75f, 0.65f);
            AddPart(PrimitiveType.Cylinder, "PostLeft", visuals.transform, new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.11f, 0.5f, 0.11f), Vector3.zero, steel, hologramMode);
            AddPart(PrimitiveType.Cylinder, "PostRight", visuals.transform, new Vector3(0.5f, 0.5f, 0f), new Vector3(0.11f, 0.5f, 0.11f), Vector3.zero, steel, hologramMode);
            AddPart(PrimitiveType.Cube, "CrossBar", visuals.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1.35f, 0.09f, 0.14f), new Vector3(24f, 0f, 0f), steel, hologramMode);
            AddPart(PrimitiveType.Cube, "RailTop", visuals.transform, new Vector3(0f, 1.06f, -0.25f), new Vector3(1.35f, 0.07f, 0.08f), new Vector3(24f, 0f, 0f), steel, hologramMode);
            AddPart(PrimitiveType.Cube, "RailBot", visuals.transform, new Vector3(0f, 0.78f, 0.25f), new Vector3(1.35f, 0.07f, 0.08f), new Vector3(24f, 0f, 0f), steel, hologramMode);
        }
        else if (id.Contains("panel") || id.Contains("perovskite"))
        {
            Material frame = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.82f, 0.85f, 0.88f), 0.7f, 0.65f);
            Color cellColor = id.Contains("perovskite") ? new Color(0.14f, 0.12f, 0.36f) : new Color(0.06f, 0.20f, 0.54f);
            Material cell = hologramMode ? hologramMat : CreateLitMaterial(cellColor, 0.82f, 0.9f, cellColor * 0.35f);
            AddPart(PrimitiveType.Cube, "PanelFrame", visuals.transform, new Vector3(0f, 0.26f, 0f), new Vector3(1.6f, 0.08f, 1.05f), new Vector3(26f, 0f, 0f), frame, hologramMode);
            AddPart(PrimitiveType.Cube, "SolarCells", visuals.transform, new Vector3(0f, 0.29f, 0f), new Vector3(1.48f, 0.04f, 0.94f), new Vector3(26f, 0f, 0f), cell, hologramMode);
        }
        else if (id.Contains("inverter"))
        {
            Material box = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.95f, 0.68f, 0.14f), 0.35f, 0.45f);
            Material screen = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.10f, 0.25f, 0.22f), 0.1f, 0.8f, new Color(0.16f, 0.92f, 0.55f) * 0.9f);
            AddPart(PrimitiveType.Cube, "InverterBody", visuals.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.74f, 0.40f), Vector3.zero, box, hologramMode);
            AddPart(PrimitiveType.Cube, "Display", visuals.transform, new Vector3(0f, 0.52f, 0.21f), new Vector3(0.36f, 0.22f, 0.03f), Vector3.zero, screen, hologramMode);
        }
        else if (id.Contains("kabel") || id.Contains("pipa"))
        {
            Material conduit = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.18f, 0.62f, 0.88f), 0.3f, 0.5f, new Color(0.08f, 0.35f, 0.55f) * 0.5f);
            Material cap = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.92f, 0.52f, 0.18f), 0.6f, 0.6f);
            AddPart(PrimitiveType.Cylinder, "ConduitMain", visuals.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.16f, 0.65f, 0.16f), new Vector3(0f, 0f, 90f), conduit, hologramMode);
            AddPart(PrimitiveType.Cylinder, "PlugLeft", visuals.transform, new Vector3(-0.62f, 0.18f, 0f), new Vector3(0.22f, 0.12f, 0.22f), new Vector3(0f, 0f, 90f), cap, hologramMode);
            AddPart(PrimitiveType.Cylinder, "PlugRight", visuals.transform, new Vector3(0.62f, 0.18f, 0f), new Vector3(0.22f, 0.12f, 0.22f), new Vector3(0f, 0f, 90f), cap, hologramMode);
        }
        else if (id.Contains("baterai"))
        {
            Material rack = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.18f, 0.22f, 0.26f), 0.45f, 0.45f);
            Material cell = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.18f, 0.88f, 0.46f), 0.2f, 0.7f, new Color(0.14f, 0.75f, 0.35f) * 0.8f);
            AddPart(PrimitiveType.Cube, "BatteryRack", visuals.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.86f, 0.82f, 0.52f), Vector3.zero, rack, hologramMode);
            AddPart(PrimitiveType.Cylinder, "Cell1", visuals.transform, new Vector3(-0.24f, 0.50f, 0.14f), new Vector3(0.18f, 0.32f, 0.18f), Vector3.zero, cell, hologramMode);
            AddPart(PrimitiveType.Cylinder, "Cell2", visuals.transform, new Vector3(0f, 0.50f, 0.14f), new Vector3(0.18f, 0.32f, 0.18f), Vector3.zero, cell, hologramMode);
            AddPart(PrimitiveType.Cylinder, "Cell3", visuals.transform, new Vector3(0.24f, 0.50f, 0.14f), new Vector3(0.18f, 0.32f, 0.18f), Vector3.zero, cell, hologramMode);
        }
        else if (id.Contains("saklar"))
        {
            Material ped = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.22f, 0.26f, 0.32f), 0.5f, 0.4f);
            Material btn = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.20f, 0.95f, 0.48f), 0.2f, 0.8f, new Color(0.15f, 0.90f, 0.40f) * 1.1f);
            AddPart(PrimitiveType.Cube, "Pedestal", visuals.transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.42f, 0.96f, 0.42f), Vector3.zero, ped, hologramMode);
            AddPart(PrimitiveType.Sphere, "SwitchCap", visuals.transform, new Vector3(0f, 1.02f, 0f), new Vector3(0.26f, 0.18f, 0.26f), Vector3.zero, btn, hologramMode);
        }
        else
        {
            Material defMat = hologramMode ? hologramMat : CreateLitMaterial(new Color(0.32f, 0.74f, 0.88f), 0.35f, 0.55f);
            AddPart(PrimitiveType.Cube, "ModuleBody", visuals.transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.85f, 0.7f, 0.85f), Vector3.zero, defMat, hologramMode);
        }

        return visuals.transform;
    }

    private static void AddPart(
        PrimitiveType type,
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 localScale,
        Vector3 localEuler,
        Material mat,
        bool removeCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;

        if (removeCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c);
            }
        }
        else
        {
            // Hanya root item yang pegang collider agar karakter tidak tersangkut sub-mesh kecil
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c);
            }
        }

        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = removeCollider
                ? UnityEngine.Rendering.ShadowCastingMode.Off
                : UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = !removeCollider;
        }
    }
}
