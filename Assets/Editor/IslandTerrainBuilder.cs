using System.IO;
using UnityEditor;
using UnityEngine;

// Builds the island as a Unity Terrain: flat village core at y=0, wind hill plateau,
// carved river channel, sandy beach sloping into the sea, and two background hills.
// Gameplay pads stay on flat ground (height 0); the validator checks that.
public static class IslandTerrainBuilder
{
    const string ArtFolder = "Assets/Art/Terrain";
    const float Size = 120f;        // terrain width/length (m)
    const float MaxHeight = 20f;    // terrain height range (m)
    const float BaseY = -6f;        // world Y of height 0 (sea floor)
    const int Res = 257;

    // Feature layout (world XZ), matched to the gameplay layout.
    static readonly Rect HillTop = new Rect(18f, 12f, 10f, 10f); // x 18..28, z 12..22
    const float HillHeight = 2.5f, HillFalloff = 4f;
    const float RiverX = -16f, RiverHalfWidth = 2.75f, RiverBank = 1.0f, RiverDepth = 0.6f;
    const float LandRadius = 38f, BeachWidth = 8f;
    // Coal plant slab footprint (x, z) with the plant centred on it.
    static readonly Rect PltuPad = Rect.MinMaxRect(-41.5f, -29.5f, -19.75f, -12.5f);

    [MenuItem("Tools/Energi Bersih Quest/Build Island Terrain")]
    public static void Build()
    {
        EnsureFolder(ArtFolder);

        // Update the existing asset in place so its GUID (referenced by the saved scene) survives rebuilds.
        string dataPath = ArtFolder + "/IslandTerrain.asset";
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
        bool isNew = data == null;
        if (isNew) data = new TerrainData();
        data.heightmapResolution = Res;
        data.size = new Vector3(Size, MaxHeight, Size);
        data.SetHeights(0, 0, ComputeHeights());
        data.terrainLayers = new[]
        {
            Layer("Grass", new Color(0.47f, 0.74f, 0.33f), new Color(0.38f, 0.64f, 0.27f), 12f),
            Layer("Sand", new Color(0.89f, 0.80f, 0.58f), new Color(0.82f, 0.72f, 0.50f), 10f),
            Layer("Rock", new Color(0.50f, 0.47f, 0.42f), new Color(0.40f, 0.38f, 0.35f), 8f),
            Layer("RiverBed", new Color(0.42f, 0.36f, 0.26f), new Color(0.34f, 0.29f, 0.21f), 3f),
        };
        data.alphamapResolution = 256;
        data.SetAlphamaps(0, 0, ComputeSplat(data));

        if (isNew) AssetDatabase.CreateAsset(data, dataPath);
        else EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        var go = GameObject.Find("Island_Terrain");
        if (go == null) { go = Terrain.CreateTerrainGameObject(data); go.name = "Island_Terrain"; }
        go.GetComponent<Terrain>().terrainData = data;
        go.GetComponent<TerrainCollider>().terrainData = data;
        go.transform.position = new Vector3(-Size / 2f, BaseY, -Size / 2f);
        var env = GameObject.Find("Environment_DesignSlot");
        if (env != null) go.transform.SetParent(env.transform, true);
        var terrain = go.GetComponent<Terrain>();
        terrain.heightmapPixelError = 2f;
        terrain.basemapDistance = 200f;
        terrain.drawInstanced = true;

        // Blockouts replaced by the terrain.
        foreach (var n in new[] { "Island_Base", "WindHill_Blockout" })
        {
            var g = GameObject.Find(n);
            if (g != null) g.SetActive(false);
        }
        // Coal plant sat on top of the river channel; move it onto the west bank.
        var pltu = GameObject.Find("PLTU_Fosil_Custom");
        if (pltu != null) pltu.transform.position = new Vector3(PltuPad.center.x, pltu.transform.position.y, PltuPad.center.y);
        // River surface spans exactly the carved channel and sits just above the sea, so the mouths blend.
        var river = GameObject.Find("River_Water");
        if (river != null) { river.transform.position = new Vector3(RiverX, -0.45f, -0.75f); river.transform.localScale = new Vector3(RiverHalfWidth * 2f, 0.1f, 80.5f); }
        var ocean = GameObject.Find("Ocean_Water");
        if (ocean != null) ocean.transform.position = new Vector3(0f, -0.85f, 0f);

        SnapToGround(terrain);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("[Energi Bersih Quest] Island terrain built: " + dataPath);
    }

    static float[,] ComputeHeights()
    {
        var h = new float[Res, Res];
        for (int iz = 0; iz < Res; iz++)
        for (int ix = 0; ix < Res; ix++)
        {
            float x = ix / (float)(Res - 1) * Size - Size / 2f;
            float z = iz / (float)(Res - 1) * Size - Size / 2f;
            h[iz, ix] = (WorldHeight(x, z) - BaseY) / MaxHeight;
        }
        return h;
    }

    public static float WorldHeight(float x, float z)
    {
        // Rounded-square island: superellipse distance (p=4).
        float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4f) + Mathf.Pow(Mathf.Abs(z), 4f), 0.25f);
        // Low-frequency wobble so the coast reads as natural, not a rounded square (+-3.5 m keeps all gameplay on land).
        float land = LandEdge(x, z);
        float shore = Mathf.InverseLerp(land, land + BeachWidth, r);
        float y = Mathf.Lerp(0f, -4.5f, Smooth(shore));
        if (r > land + BeachWidth) y = Mathf.Lerp(-4.5f, BaseY + 0.5f, Mathf.Clamp01((r - land - BeachWidth) / 8f));

        // Wind hill plateau.
        float dx = Mathf.Max(HillTop.xMin - x, 0f, x - HillTop.xMax);
        float dz = Mathf.Max(HillTop.yMin - z, 0f, z - HillTop.yMax);
        float hill = HillHeight * (1f - Smooth(Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / HillFalloff)));

        // Flat land under the coal plant's wide slab (it overhangs the coast otherwise).
        float pdx = Mathf.Max(PltuPad.xMin - x, 0f, x - PltuPad.xMax);
        float pdz = Mathf.Max(PltuPad.yMin - z, 0f, z - PltuPad.yMax);
        float padK = 1f - Smooth(Mathf.Clamp01(Mathf.Sqrt(pdx * pdx + pdz * pdz) / 4f));
        y = Mathf.Lerp(y, 0f, padK);
        shore *= 1f - padK;

        // Background hills where no gameplay happens.
        hill = Mathf.Max(hill, Bump(x, z, -30f, 30f, 9f, 4.5f));
        hill = Mathf.Max(hill, Bump(x, z, 32f, -30f, 7f, 3f));
        y += hill * (1f - shore);

        // River channel.
        float rd = Mathf.Abs(x - RiverX);
        if (rd < RiverHalfWidth + RiverBank)
        {
            float t = 1f - Smooth(Mathf.Clamp01((rd - RiverHalfWidth) / RiverBank));
            y = Mathf.Min(y, Mathf.Lerp(y, -RiverDepth, t));
        }
        return y;
    }

    static float LandEdge(float x, float z)
    {
        float ang = Mathf.Atan2(z, x);
        return LandRadius + Mathf.Sin(ang * 5f + 0.6f) * 2f + Mathf.Cos(ang * 3f) * 1.5f;
    }

    static float Bump(float x, float z, float cx, float cz, float radius, float height)
    {
        float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) / radius;
        return d >= 1f ? 0f : height * (1f - Smooth(d));
    }

    static float Smooth(float t) => t * t * (3f - 2f * t);

    static float[,,] ComputeSplat(TerrainData data)
    {
        int n = data.alphamapResolution;
        var a = new float[n, n, 4];
        for (int iz = 0; iz < n; iz++)
        for (int ix = 0; ix < n; ix++)
        {
            float u = ix / (float)(n - 1), v = iz / (float)(n - 1);
            float x = u * Size - Size / 2f, z = v * Size - Size / 2f;
            float y = WorldHeight(x, z);
            float steep = data.GetSteepness(u, v);
            float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4f) + Mathf.Pow(Mathf.Abs(z), 4f), 0.25f);
            float sand = Mathf.Clamp01((r - (LandEdge(x, z) - 3f)) / 1.5f);
            float bed = Mathf.Abs(x - RiverX) < RiverHalfWidth + 0.6f ? 1f : 0f;
            float rock = Mathf.Clamp01((steep - 40f) / 10f);
            float grass = Mathf.Clamp01(1f - sand - rock - bed);
            float sum = grass + sand + rock + bed + 1e-5f;
            a[iz, ix, 0] = grass / sum; a[iz, ix, 1] = sand / sum; a[iz, ix, 2] = rock / sum; a[iz, ix, 3] = bed / sum;
        }
        return a;
    }

    static TerrainLayer Layer(string name, Color a, Color b, float tile)
    {
        string texPath = $"{ArtFolder}/T_{name}.png";
        var tex = new Texture2D(64, 64, TextureFormat.RGB24, false);
        var rng = new System.Random(name.GetHashCode());
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
        {
            float n = Mathf.PerlinNoise(x * 0.15f, y * 0.15f) * 0.7f + (float)rng.NextDouble() * 0.3f;
            tex.SetPixel(x, y, Color.Lerp(a, b, n));
        }
        File.WriteAllBytes(texPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texPath);

        string layerPath = $"{ArtFolder}/TL_{name}.terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, layerPath);
        }
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        layer.tileSize = new Vector2(tile, tile);
        EditorUtility.SetDirty(layer);
        return layer;
    }

    // Structures, houses and orbs follow the ground; pads must already sit at 0.
    static void SnapToGround(Terrain terrain)
    {
        foreach (var root in new[] { "Tycoon_Structures", "Village_Zone1", "Village_Zone2", "Village_Zone3" })
        {
            var g = GameObject.Find(root);
            if (g == null) continue;
            foreach (Transform c in g.transform)
            {
                if (c.name.StartsWith("Mikrohidro")) continue; // sits in the river on purpose
                var p = c.position;
                c.position = new Vector3(p.x, terrain.SampleHeight(p) + terrain.transform.position.y, p.z);
            }
        }
        foreach (var orb in Object.FindObjectsOfType<EnergyOrbPickup>(true))
        {
            var p = orb.transform.position;
            orb.transform.position = new Vector3(p.x, terrain.SampleHeight(p) + terrain.transform.position.y + 1.2f, p.z);
        }
        foreach (var pad in Object.FindObjectsOfType<TycoonBuyPad>(true))
        {
            float y = terrain.SampleHeight(pad.transform.position) + terrain.transform.position.y;
            if (Mathf.Abs(y - pad.transform.position.y) > 0.05f)
                Debug.LogWarning($"[Energi Bersih Quest] {pad.name} is not on flat ground (terrain y={y:0.00}).");
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
