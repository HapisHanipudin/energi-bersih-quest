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

    [Header("Pengaturan Event Bencana (Aktif Mulai Progres >= 50%)")]
    [Range(0f, 100f)]
    public float startAtCleanPercent = 50f;
    public float firstEventDelaySeconds = 8f;
    public float minIntervalSeconds = 36f;
    public float maxIntervalSeconds = 48f;

    private bool thresholdReached = false;
    private float nextEventTimer = 10f;
    private bool eventInProgress = false;
    private int eventCounter = 0;
    private BuildSiteController pausedSite;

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

        if (GameSettings.DemoMode)
        {
            if (pausedSite != null)
            {
                pausedSite.ResumeFromDisaster();
                pausedSite = null;
            }
            if (eventInProgress)
            {
                StopAllCoroutines();
                eventInProgress = false;
                if (TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null && TycoonManager.Instance.hudManager.disasterAlertPanel != null)
                    TycoonManager.Instance.hudManager.disasterAlertPanel.SetActive(false);
            }
            return;
        }

        if (HomeScreenManager.IsAtHome) return;
        if (TycoonManager.Instance == null || TycoonManager.Instance.IsCompleted) return;
        if (PauseMenu.IsPaused) return;

        // Event baru dimulai ketika progres energi bersih mencapai >= 50%
        if (!thresholdReached)
        {
            if (TycoonManager.Instance.cleanEnergyPercent >= startAtCleanPercent)
            {
                thresholdReached = true;
                nextEventTimer = firstEventDelaySeconds;
            }
            return;
        }

        if (eventInProgress || PowerPlantController.HasAnyBrokenPlant()) return;

        nextEventTimer -= Time.deltaTime;
        if (nextEventTimer <= 0f)
        {
            List<PowerPlantController> candidates = GetDamageableActivePlants();
            if (candidates.Count > 0)
            {
                PowerPlantController target = candidates[Random.Range(0, candidates.Count)];
                DisasterType type = (eventCounter % 2 == 0) ? DisasterType.Tornado : DisasterType.GempaBumi;
                eventCounter++;
                StartCoroutine(RunDisasterRoutine(type, target));
            }
            nextEventTimer = Random.Range(minIntervalSeconds, maxIntervalSeconds);
        }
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
        eventInProgress = true;
        GamepadInput.TriggerRumble(type == DisasterType.GempaBumi ? 0.95f : 0.70f, 0.65f, 3.2f);
        pausedSite = BuildSiteController.ActiveSite;
        if (pausedSite != null) pausedSite.PauseForDisaster();

        PlayerController player = TycoonManager.Instance != null ? TycoonManager.Instance.playerController : FindObjectOfType<PlayerController>();
        HUDManager hud = TycoonManager.Instance != null ? TycoonManager.Instance.hudManager : null;

        if (type == DisasterType.Tornado)
        {
            if (hud != null)
            {
                hud.ShowDisasterAlert($"PERINGATAN TORNADO! Puting beliung menerjang area {targetPlant.plantDisplayName}!");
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
                hud.ShowDisasterAlert($"PERINGATAN GEMPA BUMI! Guncangan kuat menggoyang desa dan merusak {targetPlant.plantDisplayName}!");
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

        eventInProgress = false;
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
            hud.SetObjectiveText($"[DARURAT] {targetPlant.plantDisplayName} rusak akibat {causeName} (bersinar merah)! Dekati & tahan [E] untuk memperbaiki!");
            hud.ShowDisasterAlert($"[DARURAT] {targetPlant.plantDisplayName} RUSAK akibat {causeName}! Ikuti sinar/outline MERAH & tekan [E] untuk memperbaiki!");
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
