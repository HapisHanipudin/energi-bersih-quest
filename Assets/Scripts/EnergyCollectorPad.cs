using UnityEngine;
using TMPro;

public class EnergyCollectorPad : MonoBehaviour
{
    [Header("Pengaturan Collector (Gaya Roblox Tycoon)")]
    public float tickInterval = 2f;
    public int maxStorage = 1000;
    public TMP_Text collectorLabel;
    public Renderer padRenderer;
    public Renderer[] buttonRenderers;
    public Material readyYellowMaterial;
    public Material emptyBlueMaterial;
    public Light collectorGlowLight;
    public Color readyColor = new Color(1f, 0.82f, 0.2f);
    public Color emptyColor = new Color(0.35f, 0.55f, 0.75f);
    public AudioClip collectClip;
    [Tooltip("Jika diisi, tombol biru ini menyinkronkan saldo dengan Collector utama di Desa Pusat.")]
    public EnergyCollectorPad syncSource;

    public int StoredCoins => syncSource != null ? syncSource.StoredCoins : storedCoins;

    private int baseMaxStorage = 1000;
    private int storedCoins = 0;
    private float timer = 0f;
    private bool playerInside = false;
    private bool gameCompleted;
    private MaterialPropertyBlock propBlock;

    void Awake()
    {
        baseMaxStorage = maxStorage;
        propBlock = new MaterialPropertyBlock();
        AutoBindParts();
    }

    void AutoBindParts()
    {
        if (buttonRenderers == null || buttonRenderers.Length == 0)
        {
            Transform modelRoot = transform.Find("RoundButtonModel");
            if (modelRoot != null)
                buttonRenderers = modelRoot.GetComponentsInChildren<Renderer>(true);
        }

        if (collectorGlowLight == null)
        {
            Transform lt = transform.Find("CollectorGlowLight");
            if (lt != null)
            {
                collectorGlowLight = lt.GetComponent<Light>();
            }
            else
            {
                GameObject lgo = new GameObject("CollectorGlowLight");
                lgo.transform.SetParent(transform, false);
                lgo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                collectorGlowLight = lgo.AddComponent<Light>();
                collectorGlowLight.type = LightType.Point;
                collectorGlowLight.color = new Color(1f, 0.85f, 0.25f);
                collectorGlowLight.range = 5f;
                collectorGlowLight.intensity = 2.0f;
                collectorGlowLight.enabled = false;
            }
        }
    }

    void Start()
    {
        AutoBindParts();
        if (GameProgressManager.Instance != null)
            ApplyCapacityBonus(GameProgressManager.Instance.GetCollectorBonusCapacity());
        UpdateVisuals();
    }

    public void ApplyCapacityBonus(int bonus)
    {
        int stageIdx = GameProgressManager.Instance != null ? GameProgressManager.Instance.ActiveStageIndex : 0;
        int stageBase = baseMaxStorage;
        if (stageIdx == 1) stageBase = 25000;
        else if (stageIdx == 2) stageBase = 350000;
        else if (stageIdx == 3) stageBase = 3000000;
        else if (stageIdx >= 4) stageBase = 15000000;

        maxStorage = stageBase + Mathf.Max(0, bonus);
        storedCoins = Mathf.Min(storedCoins, maxStorage);
        UpdateVisuals();
    }

    void OnDisable()
    {
        playerInside = false;
    }

    bool IsPlayerActuallyStandingOnPad()
    {
        Transform p = TycoonManager.Instance != null && TycoonManager.Instance.playerController != null
            ? TycoonManager.Instance.playerController.transform
            : null;
        if (p == null) return false;
        Vector3 d = p.position - transform.position;
        float horizSqr = d.x * d.x + d.z * d.z;
        return horizSqr <= 2.3f * 2.3f && Mathf.Abs(d.y) <= 2.4f;
    }

    public void RestoreStoredCoins(int amount)
    {
        storedCoins = Mathf.Clamp(amount, 0, maxStorage);
        UpdateVisuals();
    }

    void Update()
    {
        if (HomeScreenManager.IsAtHome) return;

        bool completed = TycoonManager.Instance != null && TycoonManager.Instance.IsCompleted;
        if (completed != gameCompleted)
            UpdateVisuals();

        if (storedCoins > 0)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            Color goldGlow = new Color(1f, 0.82f, 0.18f) * Mathf.Lerp(0.9f, 1.9f, pulse);

            if (buttonRenderers != null && buttonRenderers.Length > 0)
            {
                for (int i = 0; i < buttonRenderers.Length; i++)
                {
                    if (buttonRenderers[i] == null) continue;
                    buttonRenderers[i].GetPropertyBlock(propBlock);
                    propBlock.SetColor("_Color", Color.white);
                    propBlock.SetColor("_EmissionColor", goldGlow);
                    buttonRenderers[i].SetPropertyBlock(propBlock);
                }
            }
            if (collectorGlowLight != null)
            {
                collectorGlowLight.enabled = true;
                collectorGlowLight.intensity = Mathf.Lerp(1.3f, 2.4f, pulse);
            }
        }

        // Validasi jarak fisik setiap frame agar playerInside tidak pernah nyangkut true setelah teleport/respawn!
        if (playerInside && !IsPlayerActuallyStandingOnPad())
            playerInside = false;

        if (syncSource != null)
        {
            if (storedCoins != syncSource.StoredCoins)
            {
                storedCoins = syncSource.StoredCoins;
                UpdateVisuals();
            }
            if (playerInside && storedCoins > 0)
            {
                syncSource.ClaimStoredCoins();
                storedCoins = syncSource.StoredCoins;
                UpdateVisuals();
            }
            return;
        }

        if (TycoonManager.Instance == null || HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return;
        int rate = TycoonManager.Instance.incomePerTick;
        if (rate <= 0) return;

        timer += Time.deltaTime;
        if (timer >= tickInterval)
        {
            timer -= tickInterval;
            storedCoins = Mathf.Min(storedCoins + rate, maxStorage);

            if (playerInside)
            {
                ClaimStoredCoins();
            }
            else
            {
                UpdateVisuals();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return;
        if (!IsPlayerActuallyStandingOnPad()) return;
        playerInside = true;
        ClaimStoredCoins();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
    }

    public void ClaimStoredCoins()
    {
        // Validasi jarak fisik setiap frame agar playerInside tidak pernah nyangkut true setelah teleport/respawn!
        if (playerInside && !IsPlayerActuallyStandingOnPad())
            playerInside = false;

        if (syncSource != null)
        {
            syncSource.ClaimStoredCoins();
            storedCoins = syncSource.StoredCoins;
            UpdateVisuals();
            return;
        }
        if (storedCoins <= 0 || TycoonManager.Instance == null) return;

        int claimed = storedCoins;
        storedCoins = 0;
        TycoonManager.Instance.AddCoins(claimed);
        TycoonManager.Instance.PlaySfx(collectClip);
        UpdateVisuals();
    }

    public void UpdateVisuals()
    {
        gameCompleted = TycoonManager.Instance != null && TycoonManager.Instance.IsCompleted;
        bool hasCoins = storedCoins > 0;

        if (buttonRenderers != null && buttonRenderers.Length > 0)
        {
            Material mat = hasCoins ? readyYellowMaterial : emptyBlueMaterial;
            for (int i = 0; i < buttonRenderers.Length; i++)
            {
                Renderer r = buttonRenderers[i];
                if (r == null) continue;
                if (mat != null)
                {
                    mat.EnableKeyword("_EMISSION");
                    r.sharedMaterial = mat;
                }
                r.GetPropertyBlock(propBlock);
                propBlock.SetColor("_Color", mat != null ? Color.white : (hasCoins ? readyColor : emptyColor));
                propBlock.SetColor("_EmissionColor", hasCoins ? readyColor * 1.4f : Color.black);
                r.SetPropertyBlock(propBlock);
            }
        }
        else if (padRenderer != null)
        {
            padRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", hasCoins ? readyColor : emptyColor);
            padRenderer.SetPropertyBlock(propBlock);
        }

        if (collectorGlowLight != null)
            collectorGlowLight.enabled = hasCoins;

        if (collectorLabel == null) return;
        string hint = hasCoins
            ? "<color=#FFE066>Injak tombol untuk klaim</color>"
            : (gameCompleted ? "<color=#80FFAA>100% Bersih · Dana Upgrade & Riset</color>" : "Bangun pembangkit untuk mulai menghasilkan");
        string header = gameCompleted ? "<b>COLLECTOR ENERGI · 100%</b>" : "<b>COLLECTOR ENERGI</b>";
        string coinsFmt = storedCoins.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));
        collectorLabel.text = $"{header}\n<color=#FFE066>{coinsFmt} EcoCoin</color>\n<size=65%>{hint}</size>";
    }
}
