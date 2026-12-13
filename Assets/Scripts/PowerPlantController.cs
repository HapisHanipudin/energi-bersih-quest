using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PowerPlantController : MonoBehaviour
{
    public static readonly List<PowerPlantController> AllPlants = new List<PowerPlantController>();

    [Header("Identitas Pembangkit")]
    public string plantDisplayName = "Pembangkit Energi Bersih";
    public EnergyType energyType = EnergyType.General;
    public int incomeContribution = 20;
    public bool canBeDamaged = true;
    public bool isCoalPlant = false;
    public int islandStageIndex = 0;
    public bool isCompletedPreviousIslandPlant = false;

    public const int RepairRewardCoins = 250;

    [Header("Label Nama 3D")]
    public TMP_Text nameLabel;
    public float labelExtraHeight = 1.6f;

    [Header("Status Kerusakan")]
    public bool isBroken = false;
    public string lastDisasterCause = "";

    private GameObject damageVisualRoot;
    private Light damageRedLight;
    private Renderer auraRingRenderer;
    private readonly List<Renderer> outlineRenderers = new List<Renderer>();
    private readonly List<Renderer> modelRenderers = new List<Renderer>();
    private ParticleSystem damageSmokePs;
    private ParticleSystem repairSparksPs;
    private MaterialPropertyBlock redPulseBlock;
    private MaterialPropertyBlock clearBlock;
    private bool coalDecommissioned = false;

    void Awake()
    {
        redPulseBlock = new MaterialPropertyBlock();
        clearBlock = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        if (!AllPlants.Contains(this))
            AllPlants.Add(this);
        SetupVisualReferences();
        RefreshNameLabel();
    }

    void Start()
    {
        SetupVisualReferences();
        RefreshNameLabel();
    }

    void OnDisable()
    {
        AllPlants.Remove(this);
    }

    void Update()
    {
        if (isCoalPlant)
        {
            bool finished = TycoonManager.Instance != null && TycoonManager.Instance.IsCompleted;
            if (finished != coalDecommissioned)
            {
                coalDecommissioned = finished;
                RefreshNameLabel();
            }
        }

        if (!isBroken) return;

        // Efek bersinar merah berdenyut pada model, outline merah, cincin tanah & lampu peringatan merah
        float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 6.5f);
        Color redGlow = new Color(1f, 0.14f, 0.12f) * Mathf.Lerp(0.9f, 2.4f, pulse);

        for (int i = 0; i < modelRenderers.Count; i++)
        {
            Renderer r = modelRenderers[i];
            if (r == null) continue;
            r.GetPropertyBlock(redPulseBlock);
            redPulseBlock.SetColor("_EmissionColor", redGlow * 0.65f);
            redPulseBlock.SetColor("_Color", Color.Lerp(Color.white, new Color(1f, 0.42f, 0.42f), 0.45f + 0.35f * pulse));
            r.SetPropertyBlock(redPulseBlock);
        }

        for (int i = 0; i < outlineRenderers.Count; i++)
        {
            Renderer or = outlineRenderers[i];
            if (or == null) continue;
            or.GetPropertyBlock(redPulseBlock);
            redPulseBlock.SetColor("_Color", new Color(1f, 0.12f, 0.10f, Mathf.Lerp(0.45f, 0.88f, pulse)));
            redPulseBlock.SetColor("_EmissionColor", redGlow * 1.4f);
            or.SetPropertyBlock(redPulseBlock);
        }

        if (auraRingRenderer != null)
        {
            auraRingRenderer.GetPropertyBlock(redPulseBlock);
            redPulseBlock.SetColor("_Color", new Color(1f, 0.15f, 0.12f, Mathf.Lerp(0.32f, 0.72f, pulse)));
            redPulseBlock.SetColor("_EmissionColor", redGlow * 1.6f);
            auraRingRenderer.SetPropertyBlock(redPulseBlock);
        }

        if (damageRedLight != null)
        {
            damageRedLight.intensity = Mathf.Lerp(1.8f, 4.5f, pulse);
        }
    }

    public void SetupVisualReferences()
    {
        // Hapus papan StatusSign lama bawaan primitif jika ada supaya tidak tumpang tindih dengan Nameplate baru
        Transform visuals = transform.Find("Visuals");
        if (visuals != null)
        {
            Transform oldStatus = visuals.Find("StatusSign");
            if (oldStatus != null) oldStatus.gameObject.SetActive(false);
            Transform oldSign = visuals.Find("Sign");
            if (oldSign != null) oldSign.gameObject.SetActive(false);
        }

        CacheModelRenderers();
        EnsureFloatingNameLabel();
    }

    void CacheModelRenderers()
    {
        modelRenderers.Clear();
        Transform visuals = transform.Find("Visuals");
        Transform searchRoot = visuals != null ? visuals : transform;
        foreach (Renderer r in searchRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            if (r.GetComponent<TMP_Text>() != null) continue;
            if (r.gameObject.name.StartsWith("DamageOutline_")) continue;
            if (r.gameObject.name.StartsWith("DamageAura")) continue;
            modelRenderers.Add(r);
        }
    }

    void EnsureFloatingNameLabel()
    {
        if (nameLabel == null)
        {
            Transform existing = transform.Find("PlantNameLabel");
            if (existing != null) nameLabel = existing.GetComponent<TMP_Text>();
        }

        Bounds b = CalculateStructureBounds();
        float topLocalY = Mathf.Max(3.6f, (b.max.y - transform.position.y) + labelExtraHeight);
        // Turbin angin sangat tinggi (~15m), taruh label di ketinggian nyaman dibaca (~6.2m)
        if (topLocalY > 8.5f) topLocalY = 6.5f;

        if (nameLabel == null)
        {
            // Create at scene root (active) so TMP Awake runs and its renderer exists before the font is set;
            // structures are often still inactive (unbuilt), where setting font on a fresh TMP throws an NRE.
            GameObject labelObj = new GameObject("PlantNameLabel");

            TextMeshPro tmp = labelObj.AddComponent<TextMeshPro>();
            tmp.fontSize = 3.8f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.richText = true;
            if (TMP_Settings.defaultFontAsset != null)
                tmp.font = TMP_Settings.defaultFontAsset;

            // Pakai font tebal project jika sudah ada di TMP lainnya
            TMP_Text anyPadLabel = FindObjectOfType<TMP_Text>(true);
            if (anyPadLabel != null && anyPadLabel.font != null)
            {
                tmp.font = anyPadLabel.font;
            }

            labelObj.transform.SetParent(transform, false);
            labelObj.transform.localPosition = new Vector3(0f, topLocalY, 0f);

            RectTransform rt = labelObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(12f, 3.5f);

            labelObj.AddComponent<BillboardText>();
            nameLabel = tmp;
        }
        else
        {
            nameLabel.transform.localPosition = new Vector3(0f, topLocalY, 0f);
        }
    }

    Bounds CalculateStructureBounds()
    {
        Bounds bounds = new Bounds(transform.position + Vector3.up * 1.5f, new Vector3(3f, 3f, 3f));
        bool hasAny = false;
        for (int i = 0; i < modelRenderers.Count; i++)
        {
            Renderer r = modelRenderers[i];
            if (r == null) continue;
            if (!hasAny) { bounds = r.bounds; hasAny = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return bounds;
    }

    public void RefreshNameLabel()
    {
        EnsureFloatingNameLabel();
        if (nameLabel == null) return;

        if (isCoalPlant)
        {
            bool shutDown = TycoonManager.Instance != null && TycoonManager.Instance.IsCompleted;
            string coalStatus = shutDown
                ? "<color=#80FFAA>● DINONAKTIFKAN (0% EMISI)</color>"
                : "<color=#FFB366>● AKTIF (SUMBER POLUSI FOSIL)</color>";
            nameLabel.text = $"<b>{plantDisplayName}</b>\n<size=68%>{coalStatus}</size>";
            return;
        }

        if (isBroken)
        {
            string cause = string.IsNullOrEmpty(lastDisasterCause) ? "BENCANA" : lastDisasterCause.ToUpperInvariant();
            nameLabel.text =
                $"<b><color=#FF6B6B>{plantDisplayName}</color></b>\n" +
                $"<size=72%><color=#FF3B3B>[!] RUSAK AKIBAT {cause}!</color>\n" +
                $"<color=#FFE066>Dekati & Tahan [E] untuk Perbaiki</color></size>";
        }
        else
        {
            string sub = incomeContribution > 0
                ? $"<color=#80FFAA>● AKTIF</color>  <color=#D8F3E5>+{incomeContribution} EcoCoin/2dtk</color>"
                : "<color=#80FFAA>● AKTIF — 100% ENERGI BERSIH</color>";
            nameLabel.text = $"<b>{plantDisplayName}</b>\n<size=68%>{sub}</size>";
        }
    }

    public void BreakPlant(string disasterCause)
    {
        if (isBroken || !canBeDamaged || !gameObject.activeInHierarchy) return;

        isBroken = true;
        lastDisasterCause = disasterCause;

        foreach (Rotate rot in GetComponentsInChildren<Rotate>(true))
        {
            rot.isPaused = true;
        }

        EnsureDamageVisualsBuilt();
        if (damageVisualRoot != null) damageVisualRoot.SetActive(true);
        if (damageSmokePs != null) damageSmokePs.Play();

        for (int i = 0; i < modelRenderers.Count; i++)
        {
            Renderer r = modelRenderers[i];
            if (r == null || r.sharedMaterials == null) continue;
            foreach (Material m in r.sharedMaterials)
            {
                if (m != null) m.EnableKeyword("_EMISSION");
            }
        }

        RefreshNameLabel();

        if (TycoonManager.Instance != null)
        {
            TycoonManager.Instance.SetPlantBrokenPenalty(energyType, incomeContribution, true);
        }
    }

    public void CompleteRepair()
    {
        if (!isBroken) return;

        isBroken = false;
        lastDisasterCause = "";

        foreach (Rotate rot in GetComponentsInChildren<Rotate>(true))
        {
            rot.isPaused = false;
        }

        for (int i = 0; i < modelRenderers.Count; i++)
        {
            if (modelRenderers[i] != null)
                modelRenderers[i].SetPropertyBlock(clearBlock);
        }

        if (damageSmokePs != null) damageSmokePs.Stop();
        if (damageVisualRoot != null) damageVisualRoot.SetActive(false);

        EmitRepairSparks(28);
        RefreshNameLabel();

        if (TycoonManager.Instance != null)
        {
            AudioClip repairSfx = null;
            TycoonBuyPad anyPad = FindObjectOfType<TycoonBuyPad>(true);
            if (anyPad != null) repairSfx = anyPad.purchaseClip;
            TycoonManager.Instance.PlaySfx(repairSfx, 1f);

            TycoonManager.Instance.SetPlantBrokenPenalty(energyType, incomeContribution, false);
            TycoonManager.Instance.AddCoins(RepairRewardCoins);
            TechTreeManager.Instance?.AddResearchPoints(5);
            DisasterEventManager.GrantBreathingRoom(45f);
            if (TycoonManager.Instance.hudManager != null)
            {
                TycoonManager.Instance.hudManager.ShowEducationToast(
                    $"<b>{plantDisplayName}</b> pulih · +{RepairRewardCoins} EcoCoin & +5 RP.");
                if (!TycoonManager.Instance.IsCompleted)
                {
                    TycoonManager.Instance.hudManager.SetObjectiveText(
                        $"{plantDisplayName} kembali aktif. Lanjutkan pembangunan.");
                }
            }
        }
        PlayerProgressionManager.Instance?.AddXP(60, "Perbaikan pembangkit");
    }

    public void EmitRepairSparks(int count = 3)
    {
        if (repairSparksPs == null)
        {
            GameObject spObj = new GameObject("RepairSparks_VFX");
            spObj.transform.SetParent(transform, false);
            spObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            repairSparksPs = spObj.AddComponent<ParticleSystem>();
            var main = repairSparksPs.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.45f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new Color(1f, 0.88f, 0.3f, 1f);
            main.gravityModifier = 0.8f;
            var em = repairSparksPs.emission;
            em.enabled = false;
            var sh = repairSparksPs.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.6f;

            ParticleSystemRenderer psr = spObj.GetComponent<ParticleSystemRenderer>();
            Shader pShader = Shader.Find("Sprites/Default");
            if (pShader == null) pShader = Shader.Find("Standard");
            if (pShader != null)
            {
                Material m = new Material(pShader);
                m.color = new Color(1f, 0.9f, 0.35f);
                psr.sharedMaterial = m;
            }
        }
        repairSparksPs.Emit(count);
    }

    void EnsureDamageVisualsBuilt()
    {
        if (damageVisualRoot != null) return;

        CacheModelRenderers();
        Bounds b = CalculateStructureBounds();
        float radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 1.25f, 2.4f, 6.0f);

        damageVisualRoot = new GameObject("DamageRedGlow_Visuals");
        damageVisualRoot.transform.SetParent(transform, false);
        damageVisualRoot.transform.localPosition = Vector3.zero;

        // Material merah menyala transparan untuk Outline Mesh & Cincin Peringatan di sekitar pembangkit
        Material redOutlineMat = CreateRedGlowMaterial();

        // 1. Outline 3D mengelilingi setiap MeshFilter pembangkit (sedikit diperbesar 1.055x agar bersinar merah di tepi/outline)
        outlineRenderers.Clear();
        for (int i = 0; i < modelRenderers.Count; i++)
        {
            Renderer srcR = modelRenderers[i];
            if (srcR == null) continue;
            MeshFilter mf = srcR.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            GameObject shell = new GameObject("DamageOutline_" + i);
            shell.transform.SetParent(srcR.transform, false);
            shell.transform.localPosition = Vector3.zero;
            shell.transform.localRotation = Quaternion.identity;
            shell.transform.localScale = Vector3.one * 1.06f;

            // Simpan referensi untuk diaktifkan/nonaktifkan bersama damageVisualRoot
            MeshFilter smf = shell.AddComponent<MeshFilter>();
            smf.sharedMesh = mf.sharedMesh;
            MeshRenderer smr = shell.AddComponent<MeshRenderer>();
            int subCount = Mathf.Max(1, mf.sharedMesh.subMeshCount);
            Material[] mats = new Material[subCount];
            for (int k = 0; k < subCount; k++) mats[k] = redOutlineMat;
            smr.sharedMaterials = mats;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;
            outlineRenderers.Add(smr);
        }

        // 2. Cincin/Aura Merah Bercahaya di sekitar dasar pembangkit
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "DamageAuraRing";
        ring.transform.SetParent(damageVisualRoot.transform, false);
        ring.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        ring.transform.localScale = new Vector3(radius * 2f, 0.06f, radius * 2f);
        Collider rc = ring.GetComponent<Collider>();
        if (rc != null) Destroy(rc);
        auraRingRenderer = ring.GetComponent<Renderer>();
        auraRingRenderer.sharedMaterial = redOutlineMat;
        auraRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // 3. Point Light Merah Berdenyut di sekitar pembangkit
        GameObject lightGo = new GameObject("DamageRedBeaconLight");
        lightGo.transform.SetParent(damageVisualRoot.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        damageRedLight = lightGo.AddComponent<Light>();
        damageRedLight.type = LightType.Point;
        damageRedLight.color = new Color(1f, 0.14f, 0.10f);
        damageRedLight.range = 14f;
        damageRedLight.intensity = 3.5f;

        // 4. Asap Kerusakan Merah-Gelap
        GameObject smokeGo = new GameObject("DamageSmoke");
        smokeGo.transform.SetParent(damageVisualRoot.transform, false);
        smokeGo.transform.localPosition = new Vector3(0f, 2.0f, 0f);
        smokeGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        damageSmokePs = smokeGo.AddComponent<ParticleSystem>();
        var main = damageSmokePs.main;
        main.startLifetime = 2.4f;
        main.startSpeed = 1.6f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
        main.startColor = new Color(0.85f, 0.18f, 0.15f, 0.55f);
        main.maxParticles = 60;
        var em = damageSmokePs.emission;
        em.rateOverTime = 12f;
        var sh = damageSmokePs.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 22f;
        sh.radius = 0.6f;

        ParticleSystemRenderer psr = smokeGo.GetComponent<ParticleSystemRenderer>();
        Shader pShader = Shader.Find("Sprites/Default");
        if (pShader != null)
        {
            Material pm = new Material(pShader);
            pm.color = new Color(0.9f, 0.2f, 0.15f, 0.5f);
            psr.sharedMaterial = pm;
        }
    }

    void LateUpdate()
    {
        // Sinkronkan visibilitas shell outline dengan status isBroken
        for (int i = 0; i < outlineRenderers.Count; i++)
        {
            if (outlineRenderers[i] != null && outlineRenderers[i].enabled != isBroken)
                outlineRenderers[i].enabled = isBroken;
        }
    }

    static Material CreateRedGlowMaterial()
    {
        Shader sh = Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        if (sh == null) return null;
        Material m = new Material(sh);
        // Setup Standard Fade/Transparent mode
        if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 3f);
        if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHABLEND_ON");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
        m.color = new Color(1f, 0.14f, 0.10f, 0.52f);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(1f, 0.12f, 0.08f) * 2.0f);
        return m;
    }

    public static bool HasAnyBrokenPlant()
    {
        for (int i = 0; i < AllPlants.Count; i++)
        {
            PowerPlantController p = AllPlants[i];
            if (p != null && p.gameObject.activeInHierarchy && p.isBroken)
                return true;
        }
        return false;
    }

    public static PowerPlantController FindNearestBroken(Vector3 worldPos, float maxDistance)
    {
        PowerPlantController best = null;
        float bestDist = maxDistance;
        for (int i = 0; i < AllPlants.Count; i++)
        {
            PowerPlantController p = AllPlants[i];
            if (p == null || !p.gameObject.activeInHierarchy || !p.isBroken) continue;
            Vector3 flatA = new Vector3(worldPos.x, 0f, worldPos.z);
            Vector3 flatB = new Vector3(p.transform.position.x, 0f, p.transform.position.z);
            float d = Vector3.Distance(flatA, flatB);
            if (d <= bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }

    public static void EnsureAllStructuresInitialized()
    {
        GameObject structuresRoot = GameObject.Find("Tycoon_Structures");
        if (structuresRoot == null) return;

        foreach (Transform child in structuresRoot.transform)
        {
            ConfigureStructure(child.gameObject);
        }
    }

    public static PowerPlantController ConfigureStructure(GameObject structureObj)
    {
        if (structureObj == null) return null;
        PowerPlantController ctrl = structureObj.GetComponent<PowerPlantController>();
        if (ctrl == null) ctrl = structureObj.AddComponent<PowerPlantController>();

        string n = structureObj.name;
        if (n.Contains("PanelSurya"))
        {
            ctrl.plantDisplayName = "PLTS Panel Surya";
            ctrl.energyType = EnergyType.Solar;
            ctrl.incomeContribution = 20;
            ctrl.canBeDamaged = true;
            ctrl.isCoalPlant = false;
        }
        else if (n.Contains("TurbinAngin"))
        {
            ctrl.plantDisplayName = "PLTB Turbin Angin";
            ctrl.energyType = EnergyType.Wind;
            ctrl.incomeContribution = 30;
            ctrl.canBeDamaged = true;
            ctrl.isCoalPlant = false;
        }
        else if (n.Contains("Mikrohidro"))
        {
            ctrl.plantDisplayName = "PLTMH Kincir Mikrohidro";
            ctrl.energyType = EnergyType.Hydro;
            ctrl.incomeContribution = 40;
            ctrl.canBeDamaged = true;
            ctrl.isCoalPlant = false;
        }
        else if (n.Contains("GarduPintar"))
        {
            ctrl.plantDisplayName = "Gardu Pintar & Baterai";
            ctrl.energyType = EnergyType.General;
            ctrl.incomeContribution = 50;
            ctrl.canBeDamaged = true;
            ctrl.isCoalPlant = false;
        }
        else if (n.Contains("PLTU"))
        {
            ctrl.plantDisplayName = "PLTU Batu Bara (Fosil)";
            ctrl.energyType = EnergyType.General;
            ctrl.incomeContribution = 0;
            ctrl.canBeDamaged = false;
            ctrl.isCoalPlant = true;
        }
        else if (n.Contains("Monumen"))
        {
            ctrl.plantDisplayName = "Monumen Energi Bersih SDG 7";
            ctrl.energyType = EnergyType.General;
            ctrl.incomeContribution = 60;
            ctrl.canBeDamaged = false;
            ctrl.isCoalPlant = false;
        }

        ctrl.SetupVisualReferences();
        ctrl.RefreshNameLabel();
        return ctrl;
    }
}
