using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum DisasterType
{
    Tornado,
    GempaBumi
}

public class DisasterEventManager : MonoBehaviour
{
    public static DisasterEventManager Instance { get; private set; }
    public bool IsDisasterInProgress => eventInProgress;

    [Header("Pengaturan Event Bencana (Random Multi-Pulau)")]
    [Range(0f, 100f)]
    public float startAtCleanPercent = 20f;
    public float firstEventDelaySeconds = 55f;
    public float minIntervalSeconds = 75f;
    public float maxIntervalSeconds = 120f;

    private bool thresholdReached = false;
    private float nextEventTimer = 60f;
    private int activeRoutineCount = 0;
    private bool eventInProgress => activeRoutineCount > 0;
    private int eventCounter = 0;
    private BuildSiteController pausedSite;

    /// <summary>Memberi jeda napas minimal setelah perbaikan atau selesai rakit agar bencana tidak datang terus-menerus.</summary>
    public static void GrantBreathingRoom(float minSeconds = 45f)
    {
        if (Instance == null) return;
        if (Instance.nextEventTimer < minSeconds)
            Instance.nextEventTimer = Random.Range(minSeconds, minSeconds + 25f);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        if (pausedSite != null) pausedSite.ResumeFromDisaster();
    }

    void Update()
    {
        if (pausedSite != null && !eventInProgress && !PowerPlantController.HasAnyBrokenPlant())
        {
            pausedSite.ResumeFromDisaster();
            pausedSite = null;
        }

        if (HomeScreenManager.IsAtHome) return;
        if (TycoonManager.Instance == null || TycoonManager.Instance.IsCompleted) return;
        if (PauseMenu.IsPaused) return;

        int activeStage = GameProgressManager.Instance != null ? GameProgressManager.Instance.ActiveStageIndex : 0;
        List<PowerPlantController> candidates = GetDamageableActivePlants();

        // Mulai acak segera setelah ada minimal 1 pembangkit aktif (atau >= 20% di Pulau 1)
        if (!thresholdReached)
        {
            bool ready = candidates.Count > 0 && (activeStage > 0 || TycoonManager.Instance.cleanEnergyPercent >= startAtCleanPercent);
            if (ready)
            {
                thresholdReached = true;
                nextEventTimer = Random.Range(firstEventDelaySeconds, firstEventDelaySeconds + 30f);
            }
            return;
        }

        int difficulty = GameSettings.Difficulty; // 0 = Santai, 1 = Normal, 2 = Tantangan (Tinggi)
        int maxConcurrentIslands = (difficulty >= 2) ? 2 : 1;
        HashSet<int> brokenIslands = GetCurrentlyBrokenIslands();

        // Normal & Santai: maksimal 1 bencana aktif dalam satu waktu; tunggu perbaikan dulu baru hitung ulang timer acak
        if (eventInProgress || brokenIslands.Count >= maxConcurrentIslands)
            return;

        nextEventTimer -= Time.deltaTime;
        if (nextEventTimer <= 0f)
        {
            if (candidates.Count > 0)
            {
                // Filter kandidat di pulau yang belum sedang rusak agar tidak menumpuk di satu pulau saja saat dual-island
                List<PowerPlantController> freshIslandCandidates = new List<PowerPlantController>();
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (!brokenIslands.Contains(candidates[i].islandStageIndex))
                        freshIslandCandidates.Add(candidates[i]);
                }
                List<PowerPlantController> pool = freshIslandCandidates.Count > 0 ? freshIslandCandidates : candidates;

                PowerPlantController firstTarget = pool[Random.Range(0, pool.Count)];
                DisasterType firstType = (Random.value < 0.5f) ? DisasterType.Tornado : DisasterType.GempaBumi;
                eventCounter++;
                StartCoroutine(RunDisasterRoutine(firstType, firstTarget));

                // Kesulitan Tinggi (Tantangan): dapat memicu bencana di 2 pulau berbeda secara bersamaan!
                if (difficulty >= 2 && brokenIslands.Count == 0 && Random.value < 0.55f)
                {
                    List<PowerPlantController> otherIslandPool = new List<PowerPlantController>();
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        if (candidates[i] != firstTarget && candidates[i].islandStageIndex != firstTarget.islandStageIndex)
                            otherIslandPool.Add(candidates[i]);
                    }
                    if (otherIslandPool.Count > 0)
                    {
                        PowerPlantController secondTarget = otherIslandPool[Random.Range(0, otherIslandPool.Count)];
                        DisasterType secondType = (firstType == DisasterType.Tornado) ? DisasterType.GempaBumi : DisasterType.Tornado;
                        eventCounter++;
                        StartCoroutine(RunDisasterRoutine(secondType, secondTarget));
                    }
                }
            }

            float minT = difficulty == 0 ? 110f : (difficulty >= 2 ? 55f : minIntervalSeconds);
            float maxT = difficulty == 0 ? 160f : (difficulty >= 2 ? 95f : maxIntervalSeconds);
            nextEventTimer = Random.Range(minT, maxT);
        }
    }

    HashSet<int> GetCurrentlyBrokenIslands()
    {
        HashSet<int> set = new HashSet<int>();
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController p = PowerPlantController.AllPlants[i];
            if (p != null && p.gameObject.activeInHierarchy && p.isBroken)
                set.Add(p.islandStageIndex);
        }
        return set;
    }

    static string GetIslandLabel(int stageIndex)
    {
        if (stageIndex >= 0 && stageIndex < GameProgressManager.Stages.Length)
            return GameProgressManager.Stages[stageIndex].Title;
        return $"Pulau {stageIndex + 1}";
    }

    List<PowerPlantController> GetDamageableActivePlants()
    {
        List<PowerPlantController> list = new List<PowerPlantController>();
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController p = PowerPlantController.AllPlants[i];
            if (p != null && p.gameObject.activeInHierarchy && p.canBeDamaged && !p.isBroken)
            {
                list.Add(p);
            }
        }
        return list;
    }

    IEnumerator RunDisasterRoutine(DisasterType type, PowerPlantController targetPlant)
    {
        if (targetPlant == null) yield break;
        activeRoutineCount++;
        GamepadInput.TriggerRumble(type == DisasterType.GempaBumi ? 0.95f : 0.70f, 0.65f, 3.2f);
        int activeStage = GameProgressManager.Instance != null ? GameProgressManager.Instance.ActiveStageIndex : 0;
        if (targetPlant.islandStageIndex == activeStage && BuildSiteController.ActiveSite != null)
        {
            pausedSite = BuildSiteController.ActiveSite;
            pausedSite.PauseForDisaster();
        }

        PlayerController player = TycoonManager.Instance != null ? TycoonManager.Instance.playerController : FindObjectOfType<PlayerController>();
        HUDManager hud = TycoonManager.Instance != null ? TycoonManager.Instance.hudManager : null;
        string islandName = GetIslandLabel(targetPlant.islandStageIndex);

        if (type == DisasterType.Tornado)
        {
            if (hud != null)
            {
                hud.ShowDisasterAlert($"Tornado menerjang {islandName} · {targetPlant.plantDisplayName} terancam.");
            }

            GameObject tornado = BuildTornadoVortex();
            Vector3 targetPos = targetPlant.transform.position;
            Vector3 startPos = targetPos + new Vector3(-14f, 0f, -10f);
            Vector3 endPos = targetPos + new Vector3(10f, 0f, 8f);
            tornado.transform.position = startPos;

            float dur = 3.4f;
            bool damaged = false;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = t / dur;
                Vector3 swirl = new Vector3(Mathf.Sin(t * 7f) * 1.4f, 0f, Mathf.Cos(t * 7f) * 1.4f);
                tornado.transform.position = Vector3.Lerp(startPos, endPos, k) + swirl;
                tornado.transform.Rotate(Vector3.up, 540f * Time.deltaTime, Space.World);

                if (player != null)
                    player.AddCameraShake(0.15f, 0.07f);

                if (!damaged && k >= 0.52f)
                {
                    damaged = true;
                    ApplyDamageToPlant(targetPlant, "Tornado", hud);
                }
                yield return null;
            }

            if (!damaged) ApplyDamageToPlant(targetPlant, "Tornado", hud);
            Destroy(tornado);
        }
        else // Gempa Bumi
        {
            if (hud != null)
            {
                hud.ShowDisasterAlert($"Gempa bumi mengguncang {islandName} · {targetPlant.plantDisplayName} terdampak.");
            }

            if (player != null)
            {
                player.AddCameraShake(2.8f, 0.18f);
                SpawnEarthquakeDust(player.transform.position);
            }
            SpawnEarthquakeDust(targetPlant.transform.position);

            yield return new WaitForSeconds(1.2f);
            ApplyDamageToPlant(targetPlant, "Gempa Bumi", hud);
            yield return new WaitForSeconds(1.6f);
        }

        activeRoutineCount = Mathf.Max(0, activeRoutineCount - 1);
    }

    void ApplyDamageToPlant(PowerPlantController targetPlant, string causeName, HUDManager hud)
    {
        if (targetPlant == null) return;
        targetPlant.BreakPlant(causeName);

        if (TycoonManager.Instance != null)
        {
            TycoonBuyPad anyPad = FindObjectOfType<TycoonBuyPad>(true);
            if (anyPad != null && anyPad.denyClip != null)
                TycoonManager.Instance.PlaySfx(anyPad.denyClip, 1f);
        }

        if (hud != null)
        {
            string islandName = GetIslandLabel(targetPlant.islandStageIndex);
            string actKey = GamepadInput.KeyInteract;
            hud.SetObjectiveText($"{islandName}: {targetPlant.plantDisplayName} rusak karena {causeName}. Tahan {actKey} untuk perbaiki, bonus +{PowerPlantController.RepairRewardCoins} EcoCoin.");
            hud.ShowDisasterAlert($"{islandName}: {targetPlant.plantDisplayName} rusak. Tahan {actKey} untuk perbaiki.");
        }
    }

    GameObject BuildTornadoVortex()
    {
        GameObject root = new GameObject("Tornado_EventVFX");
        Shader sh = Shader.Find("Standard");
        Material funnelMat = new Material(sh);
        funnelMat.SetFloat("_Mode", 3f);
        funnelMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        funnelMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        funnelMat.SetInt("_ZWrite", 0);
        funnelMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        funnelMat.renderQueue = 3000;
        funnelMat.color = new Color(0.55f, 0.60f, 0.65f, 0.42f);

        // Susun 7 cincin kerucut tornado dari bawah (kecil) ke atas (lebar)
        for (int i = 0; i < 7; i++)
        {
            float t = i / 6f;
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "FunnelRing_" + i;
            ring.transform.SetParent(root.transform, false);
            float radius = Mathf.Lerp(1.1f, 4.8f, t);
            ring.transform.localPosition = new Vector3(Mathf.Sin(i * 1.1f) * 0.4f, 0.9f + i * 1.65f, Mathf.Cos(i * 1.1f) * 0.4f);
            ring.transform.localScale = new Vector3(radius, 0.85f, radius);
            Collider c = ring.GetComponent<Collider>();
            if (c != null) Destroy(c);
            ring.GetComponent<Renderer>().sharedMaterial = funnelMat;
        }

        // Partikel pusaran debu angin
        GameObject dust = new GameObject("TornadoDebris");
        dust.transform.SetParent(root.transform, false);
        dust.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = dust.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 1.6f;
        main.startSpeed = 6.5f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.startColor = new Color(0.62f, 0.58f, 0.52f, 0.65f);
        var em = ps.emission;
        em.rateOverTime = 55f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 26f;
        shape.radius = 1.2f;

        ParticleSystemRenderer debrisPsr = dust.GetComponent<ParticleSystemRenderer>();
        Shader debrisSh = Shader.Find("Sprites/Default");
        if (debrisSh != null)
        {
            Material dm = new Material(debrisSh) { color = Color.white };
            debrisPsr.sharedMaterial = dm;
        }

        return root;
    }

    void SpawnEarthquakeDust(Vector3 pos)
    {
        GameObject go = new GameObject("EarthquakeDust_VFX");
        go.transform.position = pos + Vector3.up * 0.2f;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.startLifetime = 2.0f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 2.2f);
        main.startColor = new Color(0.58f, 0.50f, 0.40f, 0.55f);
        var em = ps.emission;
        em.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 4.5f;

        ParticleSystemRenderer eqPsr = go.GetComponent<ParticleSystemRenderer>();
        Shader eqSh = Shader.Find("Sprites/Default");
        if (eqSh != null)
        {
            Material emat = new Material(eqSh) { color = Color.white };
            eqPsr.sharedMaterial = emat;
        }

        ps.Emit(40);
        Destroy(go, 3f);
    }
}
