using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Empat bencana iklim tambahan (Banjir, Kekeringan, Petir, Badai Angin) plus toko mitigasi [M].
/// Bencana hanya berjalan di Mode Penuh agar Mode Demo tetap terukur.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(190)]
public class ExtendedDisasterManager : MonoBehaviour
{
    public const int CostPenangkalPetir = 120;
    public const int CostTanggulBanjir = 150;
    public const int CostTangkiAir = 130;
    public const float CleanThreshold = 40f;

    const string KeyPetir = "ebq_mit_penangkal";
    const string KeyTanggul = "ebq_mit_tanggul";
    const string KeyTangki = "ebq_mit_tangki";
    const float MinInterval = 58f;
    const float MaxInterval = 92f;
    const float FirstDelay = 18f;

    enum HazardKind
    {
        Banjir,
        Kekeringan,
        Petir,
        BadaiAngin
    }

    struct ActiveDebuff
    {
        public EnergyType type;
        public int amount;
        public float remaining;
    }

    sealed class ShopRow
    {
        public string itemName;
        public string detail;
        public int cost;
        public TMP_Text status;
        public Button buy;
        public Image buyImage;
        public TMP_Text buyLabel;
        public System.Func<bool> owned;
        public System.Action purchase;
    }

    public static ExtendedDisasterManager Instance { get; private set; }
    public static bool IsMitigationOpen { get; private set; }

    public bool HasPenangkalPetir { get; private set; }
    public bool HasTanggulBanjir { get; private set; }
    public bool HasTangkiAir { get; private set; }

    readonly List<ActiveDebuff> debuffs = new List<ActiveDebuff>();
    readonly List<Rotate> stormPaused = new List<Rotate>();
    readonly List<Material> transientMaterials = new List<Material>();
    readonly ShopRow[] shopRows = new ShopRow[3];

    GameObject panelRoot;
    GameObject activeVfx;
    TMP_Text walletText;
    TMP_Text shopFeedback;
    TMP_FontAsset uiFont;
    PlayerController cachedPlayer;
    Coroutine activeRoutine;
    bool wasCursorLocked;
    bool armed;
    bool eventInProgress;
    float nextTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterBootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureExists();
    }

    public static ExtendedDisasterManager EnsureExists()
    {
        if (Instance != null) return Instance;

        ExtendedDisasterManager existing = FindObjectOfType<ExtendedDisasterManager>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        if (!Application.isPlaying) return null;

        GameObject host = GameObject.Find("GameManager");
        if (host == null && TycoonManager.Instance != null)
            host = TycoonManager.Instance.gameObject;
        if (host == null)
        {
            TycoonManager tycoon = FindObjectOfType<TycoonManager>(true);
            if (tycoon != null) host = tycoon.gameObject;
        }
        if (host == null)
            host = new GameObject("ExtendedDisasterManager");

        return host.AddComponent<ExtendedDisasterManager>();
    }

    /// <summary>QA helper. Tidak menjalankan apa pun selama Mode Demo.</summary>
    public static void TriggerExtendedDisaster(string kind)
    {
        ExtendedDisasterManager mgr = EnsureExists();
        if (mgr == null)
        {
            Debug.LogWarning("[ExtendedDisaster] Manajer bencana belum tersedia.");
            return;
        }
        mgr.StartHazardByName(kind);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        IsMitigationOpen = false;
        LoadMitigation();
        BuildShopUi();
        if (panelRoot != null) panelRoot.SetActive(false);
        GameSettings.DemoModeChanged += HandleDemoModeChanged;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        GameSettings.DemoModeChanged -= HandleDemoModeChanged;
        AbortHazardEffects();
        IsMitigationOpen = false;
        Instance = null;
    }

    void Update()
    {
        if (GameSettings.DemoMode || HomeScreenManager.IsAtHome)
        {
            if (Busy()) AbortHazardEffects();
            HandleShopInput();
            return;
        }

        TickDebuffs();
        HandleShopInput();
        TickScheduler();
    }

    void HandleDemoModeChanged()
    {
        if (GameSettings.DemoMode) AbortHazardEffects();
    }

    bool Busy()
    {
        return eventInProgress || activeRoutine != null || debuffs.Count > 0 || stormPaused.Count > 0 || activeVfx != null;
    }

    void TickScheduler()
    {
        if (PauseMenu.IsPaused || IsMitigationOpen || PakKadesNPC.IsOpen) return;
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null || tycoon.IsCompleted) return;
        if (tycoon.cleanEnergyPercent < CleanThreshold) return;

        if (!armed)
        {
            armed = true;
            nextTimer = ScaledDelay(FirstDelay);
            return;
        }

        if (eventInProgress || debuffs.Count > 0 || PowerPlantController.HasAnyBrokenPlant()) return;
        if (DisasterEventManager.Instance != null && DisasterEventManager.Instance.IsDisasterInProgress) return;

        nextTimer -= Time.deltaTime;
        if (nextTimer > 0f) return;
        nextTimer = ScaledDelay(Random.Range(MinInterval, MaxInterval));
        StartHazard(RandomKind());
    }

    static HazardKind RandomKind()
    {
        int roll = Random.Range(0, 4);
        if (roll == 0) return HazardKind.Banjir;
        if (roll == 1) return HazardKind.Kekeringan;
        if (roll == 2) return HazardKind.Petir;
        return HazardKind.BadaiAngin;
    }

    float ScaledDelay(float seconds)
    {
        float scale = 1f;
        if (PrestigeManager.Instance != null)
            scale = Mathf.Max(1f, PrestigeManager.Instance.DisasterFrequencyScale);
        float risk = AverageCommercialRisk();
        float stretch = 1f / Mathf.Clamp(risk, 0.7f, 1f);
        return Mathf.Max(8f, seconds / scale * stretch);
    }

    static float AverageCommercialRisk()
    {
        TechTreeManager tech = TechTreeManager.Instance;
        if (tech == null) return 1f;
        float sum = tech.GetBreakdownRiskMultiplier("plts_silikon");
        sum += tech.GetBreakdownRiskMultiplier("pltb_angin");
        sum += tech.GetBreakdownRiskMultiplier("pltmh_mikrohidro");
        sum += tech.GetBreakdownRiskMultiplier("pltp_konvensional");
        return sum / 4f;
    }

    static float RiskFor(EnergyType type)
    {
        TechTreeManager tech = TechTreeManager.Instance;
        if (tech == null) return 1f;
        string nodeId = "plts_silikon";
        switch (type)
        {
            case EnergyType.Wind:
            case EnergyType.Airborne:
                nodeId = "pltb_angin";
                break;
            case EnergyType.Hydro:
                nodeId = "pltmh_mikrohidro";
                break;
            case EnergyType.Geothermal:
                nodeId = "pltp_konvensional";
                break;
        }
        return tech.GetBreakdownRiskMultiplier(nodeId);
    }

    void StartHazardByName(string kind)
    {
        if (GameSettings.DemoMode)
        {
            Debug.Log("[ExtendedDisaster] Mode Demo aktif. Bencana lanjutan tidak dijalankan.");
            return;
        }

        HazardKind parsed;
        if (!TryParseKind(kind, out parsed))
        {
            Debug.LogWarning("[ExtendedDisaster] Jenis tidak dikenal: " + kind);
            return;
        }
        StartHazard(parsed);
    }

    static bool TryParseKind(string kind, out HazardKind parsed)
    {
        string key = string.IsNullOrEmpty(kind) ? "" : kind.Trim().ToLowerInvariant();
        if (key.Contains("banjir")) { parsed = HazardKind.Banjir; return true; }
        if (key.Contains("kering")) { parsed = HazardKind.Kekeringan; return true; }
        if (key.Contains("petir")) { parsed = HazardKind.Petir; return true; }
        if (key.Contains("badai")) { parsed = HazardKind.BadaiAngin; return true; }
        parsed = HazardKind.Banjir;
        return false;
    }

    void StartHazard(HazardKind kind)
    {
        if (GameSettings.DemoMode || eventInProgress) return;
        GamepadInput.TriggerRumble(0.80f, 0.55f, 2.5f);
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        activeRoutine = StartCoroutine(RunHazard(kind));
        if (!eventInProgress) activeRoutine = null;
    }

    IEnumerator RunHazard(HazardKind kind)
    {
        eventInProgress = true;
        bool blocked = false;
        string item = "";
        string hazardName = HazardLabel(kind);
        if (kind == HazardKind.Banjir && HasTanggulBanjir) { blocked = true; item = "Tanggul Banjir"; }
        else if (kind == HazardKind.Kekeringan && HasTangkiAir) { blocked = true; item = "Tangki Cadangan Air"; }
        else if (kind == HazardKind.Petir && HasPenangkalPetir) { blocked = true; item = "Penangkal Petir"; }
        else if (kind == HazardKind.BadaiAngin && (HasPenangkalPetir || HasTanggulBanjir))
        {
            blocked = true;
            item = HasPenangkalPetir ? "Penangkal Petir" : "Tanggul Banjir";
        }

        if (blocked)
        {
            RewardMitigation(item, hazardName);
            eventInProgress = false;
            yield break;
        }

        bool severe = Random.value <= RiskFor(RiskType(kind));
        ClearVfx();
        IEnumerator nested;
        if (kind == HazardKind.Banjir) nested = RunFlood(severe);
        else if (kind == HazardKind.Kekeringan) nested = RunDrought(severe);
        else if (kind == HazardKind.Petir) nested = RunLightning(severe);
        else nested = RunStorm(severe);
        while (nested.MoveNext())
            yield return nested.Current;

        eventInProgress = false;
        activeRoutine = null;
    }

    static EnergyType RiskType(HazardKind kind)
    {
        if (kind == HazardKind.BadaiAngin) return EnergyType.Wind;
        if (kind == HazardKind.Petir) return EnergyType.Solar;
        return EnergyType.Hydro;
    }

    static string HazardLabel(HazardKind kind)
    {
        if (kind == HazardKind.Banjir) return "Banjir";
        if (kind == HazardKind.Kekeringan) return "Kekeringan";
        if (kind == HazardKind.Petir) return "Petir";
        return "Badai Angin";
    }

    void RewardMitigation(string item, string hazardName)
    {
        PlayerProgressionManager.Instance?.AddXP(25, "Mitigasi bencana");
        PlayClip(true);
        Toast("[MITIGASI] " + item + " melindungi desa dari " + hazardName + "! +25 XP");
    }

    IEnumerator RunFlood(bool severe)
    {
        PowerPlantController hydro = FindPlant(EnergyType.Hydro, true);
        Vector3 point = HazardPoint(hydro);
        activeVfx = BuildFlood(point);
        PlayerController player = ResolvePlayer();
        if (player != null) player.AddCameraShake(0.8f, severe ? 0.07f : 0.04f);
        Alert("PERINGATAN BANJIR! Air sungai meluap di sekitar desa.");

        if (!severe)
        {
            Toast("[RISET] Pendanaan teknologi meredam dampak Banjir.");
            ApplyDebuff(EnergyType.Hydro, Portion(EnergyType.Hydro, 0.25f), 8f);
        }
        else if (hydro != null)
        {
            BreakPlant(hydro, "Banjir");
            Toast("[BANJIR] Limpasan sungai merusak PLTMH. Tanggul Banjir dapat menahannya.");
        }
        else
        {
            ApplyDebuff(EnergyType.Hydro, Portion(EnergyType.Hydro, 0.5f), 12f);
            Toast("[BANJIR] Efisiensi PLTMH turun sementara. Tanggul Banjir menjaga debit tetap aman.");
        }

        yield return new WaitForSeconds(severe ? 4.5f : 2.8f);
        ClearVfx();
    }

    IEnumerator RunDrought(bool severe)
    {
        PowerPlantController hydro = FindPlant(EnergyType.Hydro, true);
        activeVfx = BuildDust(HazardPoint(hydro), new Color(0.72f, 0.58f, 0.36f, 0.7f));
        Alert("PERINGATAN KEKERINGAN! Debit air sungai menurun.");
        float portion = severe ? 0.55f : 0.25f;
        float duration = severe ? 16f : 8f;
        ApplyDebuff(EnergyType.Hydro, Portion(EnergyType.Hydro, portion), duration);
        if (severe)
            Toast("[KEKERINGAN] PLTMH kehilangan efisiensi. Tangki Cadangan Air menjaga operasi saat debit surut.");
        else
            Toast("[RISET] Pendanaan teknologi meredam dampak Kekeringan.");
        PlayerController player = ResolvePlayer();
        if (player != null) player.AddCameraShake(0.4f, 0.03f);
        yield return new WaitForSeconds(3.2f);
        ClearVfx();
    }

    IEnumerator RunLightning(bool severe)
    {
        PowerPlantController target = RandomIntactPlant();
        Vector3 point = HazardPoint(target);
        activeVfx = BuildLightning(point);
        PlayerController player = ResolvePlayer();
        if (player != null) player.AddCameraShake(0.45f, severe ? 0.12f : 0.05f);
        Alert("PERINGATAN PETIR! Sambaran mengancam pembangkit desa.");
        yield return new WaitForSeconds(0.35f);

        if (!severe)
            Toast("[RISET] Pendanaan teknologi meredam dampak Petir.");
        else if (target != null)
        {
            BreakPlant(target, "Petir");
            Toast("[PETIR] Sambaran merusak pembangkit. Penangkal Petir mengalirkan arus ke tanah.");
        }
        else
            Toast("[PETIR] Sambaran jatuh di tanah kosong. Tidak ada pembangkit aktif yang rusak.");

        yield return new WaitForSeconds(0.7f);
        ClearVfx();
    }

    IEnumerator RunStorm(bool severe)
    {
        PowerPlantController wind = FindPlant(EnergyType.Wind, true);
        activeVfx = BuildDust(HazardPoint(wind), new Color(0.75f, 0.82f, 0.86f, 0.65f));
        Alert("PERINGATAN BADAI ANGIN! Turbin desa berhenti sejenak.");
        PauseWindRotors();
        float duration = severe ? 8f : 4f;
        ApplyDebuff(EnergyType.Wind, Portion(EnergyType.Wind, severe ? 0.65f : 0.3f), duration);
        if (severe)
            Toast("[BADAI] Angin kencang menahan turbin. Penangkal Petir atau Tanggul Banjir mengurangi dampaknya.");
        else
            Toast("[RISET] Pendanaan teknologi meredam dampak Badai Angin.");

        PlayerController player = ResolvePlayer();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (player != null) player.AddCameraShake(0.18f, severe ? 0.07f : 0.035f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        ReleaseStormRotors();
        ClearVfx();
    }

    void BreakPlant(PowerPlantController plant, string cause)
    {
        if (plant == null) return;
        plant.BreakPlant(cause);
        PlayClip(false);
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null || tycoon.hudManager == null) return;
        tycoon.hudManager.ShowDisasterAlert("[DARURAT] " + plant.plantDisplayName + " RUSAK akibat " + cause + "! Ikuti sinar merah dan tahan [E] untuk memperbaiki!");
        tycoon.hudManager.SetObjectiveText("[DARURAT] " + plant.plantDisplayName + " rusak akibat " + cause + "! Dekati dan tahan [E] untuk memperbaiki.");
    }

    void AbortHazardEffects()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        eventInProgress = false;
        RestoreAllDebuffs();
        ReleaseStormRotors();
        ClearVfx();
    }

    void ApplyDebuff(EnergyType type, int amount, float seconds)
    {
        if (amount <= 0 || seconds <= 0f || TycoonManager.Instance == null) return;
        TycoonManager.Instance.SetPlantBrokenPenalty(type, amount, true);
        ActiveDebuff debuff = new ActiveDebuff();
        debuff.type = type;
        debuff.amount = amount;
        debuff.remaining = seconds;
        debuffs.Add(debuff);
    }

    void TickDebuffs()
    {
        for (int i = debuffs.Count - 1; i >= 0; i--)
        {
            ActiveDebuff debuff = debuffs[i];
            debuff.remaining -= Time.deltaTime;
            if (debuff.remaining > 0f)
            {
                debuffs[i] = debuff;
                continue;
            }
            RestoreDebuff(debuff);
            debuffs.RemoveAt(i);
        }
    }

    void RestoreAllDebuffs()
    {
        for (int i = 0; i < debuffs.Count; i++)
            RestoreDebuff(debuffs[i]);
        debuffs.Clear();
    }

    static void RestoreDebuff(ActiveDebuff debuff)
    {
        if (debuff.amount <= 0 || TycoonManager.Instance == null) return;
        TycoonManager.Instance.SetPlantBrokenPenalty(debuff.type, debuff.amount, false);
    }

    static int Portion(EnergyType type, float fraction)
    {
        int sum = 0;
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController plant = PowerPlantController.AllPlants[i];
            if (!IsIntact(plant) || plant.energyType != type) continue;
            sum += Mathf.Max(0, plant.incomeContribution);
        }
        if (sum <= 0) return 0;
        return Mathf.Max(1, Mathf.CeilToInt(sum * Mathf.Clamp01(fraction)));
    }

    void PauseWindRotors()
    {
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController plant = PowerPlantController.AllPlants[i];
            if (plant == null || plant.energyType != EnergyType.Wind || plant.isBroken) continue;
            Rotate[] rotors = plant.GetComponentsInChildren<Rotate>(true);
            for (int r = 0; r < rotors.Length; r++)
            {
                if (rotors[r] == null || rotors[r].isPaused) continue;
                rotors[r].isPaused = true;
                stormPaused.Add(rotors[r]);
            }
        }
    }

    void ReleaseStormRotors()
    {
        for (int i = 0; i < stormPaused.Count; i++)
        {
            Rotate rotor = stormPaused[i];
            if (rotor == null) continue;
            PowerPlantController plant = rotor.GetComponentInParent<PowerPlantController>();
            if (plant != null && plant.isBroken) continue;
            rotor.isPaused = false;
        }
        stormPaused.Clear();
    }

    static PowerPlantController FindPlant(EnergyType type, bool intact)
    {
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController plant = PowerPlantController.AllPlants[i];
            if (plant == null || plant.energyType != type) continue;
            if (intact && !IsIntact(plant)) continue;
            if (!intact && (plant.isCoalPlant || !plant.gameObject.activeInHierarchy)) continue;
            return plant;
        }
        return null;
    }

    static PowerPlantController RandomIntactPlant()
    {
        int count = 0;
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            if (IsIntact(PowerPlantController.AllPlants[i])) count++;
        }
        if (count == 0) return null;
        int pick = Random.Range(0, count);
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController plant = PowerPlantController.AllPlants[i];
            if (!IsIntact(plant)) continue;
            if (pick == 0) return plant;
            pick--;
        }
        return null;
    }

    static bool IsIntact(PowerPlantController plant)
    {
        return plant != null
            && plant.gameObject.activeInHierarchy
            && plant.canBeDamaged
            && !plant.isCoalPlant
            && !plant.isBroken;
    }

    static Vector3 HazardPoint(PowerPlantController plant)
    {
        if (plant != null) return plant.transform.position;
        if (PakKadesNPC.Instance != null) return PakKadesNPC.Instance.transform.position;
        return PakKadesNPC.PlazaWorldPosition();
    }

    GameObject BuildFlood(Vector3 pos)
    {
        GameObject root = new GameObject("Banjir_VFX");
        root.transform.position = pos;
        Material water = TransparentMat(new Color(0.20f, 0.48f, 0.72f, 0.42f));
        for (int i = 0; i < 3; i++)
        {
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "FloodDisc_" + i;
            disc.transform.SetParent(root.transform, false);
            float radius = 2.8f + i * 1.5f;
            disc.transform.localPosition = new Vector3(0f, 0.12f + i * 0.16f, 0f);
            disc.transform.localScale = new Vector3(radius, 0.05f, radius);
            Collider col = disc.GetComponent<Collider>();
            if (col != null) Destroy(col);
            disc.GetComponent<Renderer>().sharedMaterial = water;
        }
        AttachDust(root.transform, new Color(0.62f, 0.78f, 0.90f, 0.55f), 40);
        return root;
    }

    GameObject BuildDust(Vector3 pos, Color color)
    {
        GameObject root = new GameObject("Cuaca_VFX");
        root.transform.position = pos + Vector3.up * 0.4f;
        AttachDust(root.transform, color, 36);
        return root;
    }

    GameObject BuildLightning(Vector3 ground)
    {
        GameObject root = new GameObject("Petir_VFX");
        LineRenderer line = root.AddComponent<LineRenderer>();
        line.positionCount = 6;
        line.widthMultiplier = 0.16f;
        line.numCapVertices = 2;
        Material bolt = LitMat(new Color(0.82f, 0.92f, 1f), 0.1f, 0.7f, new Color(0.65f, 0.85f, 1f) * 1.4f);
        line.sharedMaterial = bolt;
        line.startColor = new Color(0.9f, 0.96f, 1f, 1f);
        line.endColor = new Color(0.45f, 0.7f, 1f, 0.2f);
        Vector3 top = ground + new Vector3(0.8f, 16f, -0.4f);
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            Vector3 p = Vector3.Lerp(top, ground + Vector3.up * 0.4f, t);
            if (i > 0 && i < 5)
            {
                p.x += Mathf.Sin(i * 2.4f) * 0.85f;
                p.z += Mathf.Cos(i * 1.8f) * 0.65f;
            }
            line.SetPosition(i, p);
        }

        Light flash = root.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(0.75f, 0.88f, 1f);
        flash.intensity = 7f;
        flash.range = 18f;
        flash.shadows = LightShadows.None;
        return root;
    }

    static void AttachDust(Transform parent, Color color, int burst)
    {
        GameObject dust = new GameObject("Dust");
        dust.transform.SetParent(parent, false);
        ParticleSystem ps = dust.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.startLifetime = 1.4f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
        main.startColor = color;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = burst;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 2.4f;
    }

    Material TransparentMat(Color color)
    {
        Material mat = LitMat(color, 0.05f, 0.35f);
        if (mat.HasProperty("_Mode"))
        {
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
        }
        return mat;
    }

    Material LitMat(Color albedo, float metallic, float smoothness, Color emission = default)
    {
        Material mat = AssemblyVisualBuilder.CreateLitMaterial(albedo, metallic, smoothness, emission);
        transientMaterials.Add(mat);
        return mat;
    }

    void ClearVfx()
    {
        if (activeVfx != null)
        {
            Destroy(activeVfx);
            activeVfx = null;
        }
        for (int i = 0; i < transientMaterials.Count; i++)
        {
            if (transientMaterials[i] != null) Destroy(transientMaterials[i]);
        }
        transientMaterials.Clear();
    }

    static void Alert(string message)
    {
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon != null && tycoon.hudManager != null)
            tycoon.hudManager.ShowDisasterAlert(message);
    }

    static void Toast(string message)
    {
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon != null && tycoon.hudManager != null)
            tycoon.hudManager.ShowEducationToast(message);
    }

    static void PlayClip(bool positive)
    {
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null) return;
        TycoonBuyPad pad = FindObjectOfType<TycoonBuyPad>();
        AudioClip clip = null;
        if (pad != null) clip = positive ? pad.purchaseClip : pad.denyClip;
        if (clip == null && positive) clip = tycoon.victoryClip;
        tycoon.PlaySfx(clip, positive ? 0.85f : 1f);
    }

    static PlayerController ResolvePlayer()
    {
        if (TycoonManager.Instance != null && TycoonManager.Instance.playerController != null)
            return TycoonManager.Instance.playerController;
        return FindObjectOfType<PlayerController>();
    }

    void LoadMitigation()
    {
        HasPenangkalPetir = PlayerPrefs.GetInt(KeyPetir, 0) == 1;
        HasTanggulBanjir = PlayerPrefs.GetInt(KeyTanggul, 0) == 1;
        HasTangkiAir = PlayerPrefs.GetInt(KeyTangki, 0) == 1;
    }

    public static void ResetAllPrefs()
    {
        PlayerPrefs.DeleteKey(KeyPetir);
        PlayerPrefs.DeleteKey(KeyTanggul);
        PlayerPrefs.DeleteKey(KeyTangki);
        PlayerPrefs.Save();

        if (Instance != null)
        {
            Instance.LoadMitigation();
        }
    }

    void Buy(string key, int cost, string itemName)
    {
        if (PlayerPrefs.GetInt(key, 0) == 1)
        {
            SetShopFeedback(itemName + " sudah dimiliki.");
            return;
        }

        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null)
        {
            SetShopFeedback("Toko belum siap.");
            return;
        }

        if (!tycoon.TrySpendCoins(cost))
        {
            PlayClip(false);
            SetShopFeedback("EcoCoin tidak cukup untuk " + itemName + ".");
            return;
        }

        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
        LoadMitigation();
        PlayClip(true);
        SetShopFeedback(itemName + " terpasang permanen di pulau ini.");
        if (tycoon.hudManager != null)
            tycoon.hudManager.ShowEducationToast("[MITIGASI] " + itemName + " aktif.");
        RefreshShop();
    }

    void SetShopFeedback(string message)
    {
        if (shopFeedback != null) shopFeedback.text = message;
    }

    void HandleShopInput()
    {
        if (IsMitigationOpen)
        {
            if (HomeScreenManager.IsAtHome || OverlayBlocksShop())
            {
                SetShopOpen(false, false);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetShopOpen(false, true);
                if (PauseMenu.IsPaused)
                {
                    PauseMenu menu = FindObjectOfType<PauseMenu>();
                    if (menu != null) menu.Resume();
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                SetShopOpen(false, !PauseMenu.IsPaused);
                return;
            }

            if (PauseMenu.IsPaused)
                SetShopOpen(false, false);
            else
                RefreshShop();
            return;
        }

        if (!Input.GetKeyDown(KeyCode.M)) return;
        if (!CanOpenShop()) return;
        SetShopOpen(true, true);
    }

    static bool OverlayBlocksShop()
    {
        return FeatureUIManager.IsBlockingGameplay
            || EnergyCodexUI.IsOpen
            || TechTreeUI.IsOpen
            || PrestigeUI.IsOpen
            || EnergyQuizUI.IsOpen
            || AssemblyMiniPuzzleUI.IsOpen
            || PakKadesNPC.IsOpen;
    }

    static bool CanOpenShop()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return false;
        return !OverlayBlocksShop();
    }

    void SetShopOpen(bool open, bool restoreControl)
    {
        if (IsMitigationOpen == open) return;
        if (panelRoot == null) BuildShopUi();
        if (panelRoot == null) return;

        if (open)
        {
            cachedPlayer = ResolvePlayer();
            wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            if (cachedPlayer != null) cachedPlayer.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsMitigationOpen = true;
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
            SetShopFeedback("Perlindungan ini permanen dan tetap bisa dicek di Mode Demo.");
            RefreshShop();
            return;
        }

        IsMitigationOpen = false;
        panelRoot.SetActive(false);
        if (!restoreControl || HomeScreenManager.IsAtHome || OverlayBlocksShop()) return;
        if (cachedPlayer != null)
        {
            cachedPlayer.SetInputEnabled(true);
            cachedPlayer.SetCursorLocked(wasCursorLocked);
        }
        else
        {
            Cursor.lockState = wasCursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !wasCursorLocked;
        }
    }

    void RefreshShop()
    {
        LoadMitigation();
        if (walletText != null)
        {
            int coins = TycoonManager.Instance != null ? TycoonManager.Instance.ecoCoins : 0;
            string mode = GameSettings.DemoMode ? "Mode Demo (bencana lanjutan nonaktif)" : "Mode Penuh";
            walletText.text = "EcoCoin " + coins + " | " + mode;
        }

        for (int i = 0; i < shopRows.Length; i++)
        {
            ShopRow row = shopRows[i];
            if (row == null || row.status == null || row.buy == null) continue;
            bool owned = row.owned != null && row.owned();
            row.status.text = owned ? "Status: dimiliki, melindungi desa secara permanen." : "Status: belum dibeli.";
            row.buy.interactable = !owned;
            if (row.buyLabel != null)
                row.buyLabel.text = owned ? "Dimiliki" : "Beli " + row.cost;
            if (row.buyImage != null)
            {
                row.buyImage.color = owned
                    ? new Color(0.12f, 0.32f, 0.24f, 0.9f)
                    : new Color(0.24f, 0.86f, 0.52f, 0.95f);
            }
            if (row.buyLabel != null)
                row.buyLabel.color = owned ? new Color(0.82f, 0.90f, 0.88f) : new Color(0.04f, 0.16f, 0.10f);
        }
    }

    void BuildShopUi()
    {
        if (panelRoot != null) return;
        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        uiFont = AssemblyVisualBuilder.ResolveProjectFont();
        shopRows[0] = MakeShopSpec("Penangkal Petir", "Menangkal serangan Petir dan mengurangi dampak Badai Angin.", CostPenangkalPetir, KeyPetir, () => HasPenangkalPetir);
        shopRows[1] = MakeShopSpec("Tanggul Banjir", "Melindungi desa dan pembangkit dari Banjir. Juga meredam Badai Angin.", CostTanggulBanjir, KeyTanggul, () => HasTanggulBanjir);
        shopRows[2] = MakeShopSpec("Tangki Cadangan Air", "Menjaga operasi PLTMH saat Kekeringan.", CostTangkiAir, KeyTangki, () => HasTangkiAir);

        GameObject canvasGo = new GameObject("MitigationCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 63;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        panelRoot = new GameObject("MitigationOverlay", typeof(RectTransform), typeof(Image));
        RectTransform overlay = panelRoot.GetComponent<RectTransform>();
        overlay.SetParent(canvasGo.transform, false);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = Vector2.zero;
        overlay.offsetMax = Vector2.zero;
        panelRoot.GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.07f, 0.78f);

        GameObject window = new GameObject("MitigationWindow", typeof(RectTransform), typeof(Image));
        RectTransform windowRt = window.GetComponent<RectTransform>();
        windowRt.SetParent(overlay, false);
        windowRt.anchorMin = windowRt.anchorMax = windowRt.pivot = new Vector2(0.5f, 0.5f);
        windowRt.sizeDelta = new Vector2(860f, 640f);
        window.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.14f, 0.97f);

        CreateText(windowRt, "Title", "MITIGASI BENCANA", 28f, FontStyles.Bold, Color.white,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(32f, -24f), new Vector2(560f, 40f));
        CreateText(windowRt, "Subtitle", "Beli sekali. Berlaku permanen untuk pulau ini. [M] atau Esc menutup.", 16f, FontStyles.Normal,
            new Color(0.74f, 0.86f, 0.88f), TextAlignmentOptions.TopLeft, new Vector2(0f, 1f),
            new Vector2(32f, -64f), new Vector2(620f, 28f));
        walletText = CreateText(windowRt, "Wallet", "", 16f, FontStyles.Normal, new Color(0.84f, 0.93f, 0.90f),
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(32f, -96f), new Vector2(620f, 28f));

        Button closeBtn = CreateButton(windowRt, "CloseBtn", "Tutup [M]",
            new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(160f, 44f),
            new Color(1f, 1f, 1f, 0.14f), Color.white);
        closeBtn.onClick.AddListener(() => SetShopOpen(false, true));

        for (int i = 0; i < shopRows.Length; i++)
            BuildShopRow(windowRt, shopRows[i], -150f - i * 120f);

        shopFeedback = CreateText(windowRt, "Feedback", "", 15f, FontStyles.Italic, new Color(0.70f, 0.86f, 0.78f),
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(32f, 18f), new Vector2(790f, 32f));
    }

    ShopRow MakeShopSpec(string itemName, string detail, int cost, string key, System.Func<bool> owned)
    {
        ShopRow row = new ShopRow();
        row.itemName = itemName;
        row.detail = detail;
        row.cost = cost;
        row.owned = owned;
        string capturedKey = key;
        string capturedName = itemName;
        int capturedCost = cost;
        row.purchase = () => Buy(capturedKey, capturedCost, capturedName);
        return row;
    }

    void BuildShopRow(RectTransform parent, ShopRow row, float y)
    {
        GameObject card = new GameObject(row.itemName, typeof(RectTransform), typeof(Image));
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(796f, 108f);
        card.GetComponent<Image>().color = new Color(0.04f, 0.09f, 0.11f, 0.94f);

        CreateText(rt, "Name", row.itemName + "  -  " + row.cost + " EcoCoin", 20f, FontStyles.Bold, Color.white,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(520f, 30f));
        CreateText(rt, "Detail", row.detail, 15f, FontStyles.Normal, new Color(0.78f, 0.88f, 0.86f),
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(18f, -44f), new Vector2(520f, 28f));
        row.status = CreateText(rt, "Status", "", 14f, FontStyles.Normal, new Color(0.55f, 0.86f, 0.74f),
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(18f, -72f), new Vector2(520f, 24f));

        GameObject buttonGo = new GameObject("Buy", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform buttonRt = buttonGo.GetComponent<RectTransform>();
        buttonRt.SetParent(rt, false);
        buttonRt.anchorMin = buttonRt.anchorMax = new Vector2(1f, 0.5f);
        buttonRt.pivot = new Vector2(1f, 0.5f);
        buttonRt.anchoredPosition = new Vector2(-16f, 0f);
        buttonRt.sizeDelta = new Vector2(168f, 46f);
        row.buyImage = buttonGo.GetComponent<Image>();
        row.buy = buttonGo.GetComponent<Button>();
        row.buy.targetGraphic = row.buyImage;
        Navigation nav = row.buy.navigation;
        nav.mode = Navigation.Mode.None;
        row.buy.navigation = nav;
        System.Action purchase = row.purchase;
        row.buy.onClick.AddListener(() =>
        {
            if (purchase != null) purchase();
        });
        row.buyLabel = CreateText(buttonRt, "Label", "Beli", 16f, FontStyles.Bold, new Color(0.04f, 0.16f, 0.10f),
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(156f, 40f));
    }

    TMP_Text CreateText(
        RectTransform parent, string name, string text, float size, FontStyles style, Color color,
        TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = true;
        tmp.raycastTarget = false;
        return tmp;
    }

    Button CreateButton(
        RectTransform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color textColor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = bg;
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
        CreateText(rt, "Label", label, 16f, FontStyles.Bold, textColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return button;
    }
}
