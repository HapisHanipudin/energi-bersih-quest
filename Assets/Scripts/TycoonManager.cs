using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnergyType
{
    General,
    Solar,
    Wind,
    Hydro
}

public class TycoonManager : MonoBehaviour
{
    public static TycoonManager Instance { get; private set; }

    public event Action OnStateChanged;

    [Header("Ekonomi Tycoon")]
    public int ecoCoins = 100;             // Modal awal
    public int incomePerTick = 0;          // Total income efektif per tick (sudah kena multiplier cuaca)

    [Header("Multiplier Cuaca Realtime (0.8 - 1.2)")]
    [Range(0.8f, 1.2f)] public float solarMultiplier = 1f;
    [Range(0.8f, 1.2f)] public float windMultiplier = 1f;

    [Header("Progres SDG 7 (Energi Bersih)")]
    [Range(0, 100)]
    public float cleanEnergyPercent = 0f;
    public int completedBuilds = 0;
    public int totalBuildsTarget = 5;      // Jumlah total TycoonBuyPad hingga tamat

    [Header("Transisi Atmosfer (Gelap/Polusi -> Cerah)")]
    public Light sunLight;
    public Color pollutedLightColor = new Color(0.55f, 0.55f, 0.6f);
    public Color cleanLightColor = new Color(1f, 0.96f, 0.88f);
    public float pollutedLightIntensity = 0.55f;
    public float cleanLightIntensity = 1.25f;
    public Color pollutedFogColor = new Color(0.45f, 0.48f, 0.5f);
    public Color cleanFogColor = new Color(0.72f, 0.88f, 0.98f);
    public float pollutedFogDensity = 0.018f;
    public float cleanFogDensity = 0.003f;
    // Trilight ambient + procedural sky, also blended polluted -> clean.
    public Color pollutedSkyAmbient = new Color32(0x60, 0x68, 0x73, 255);
    public Color cleanSkyAmbient = new Color32(0x7E, 0xC8, 0xF2, 255);
    public Color pollutedEquator = new Color32(0x55, 0x59, 0x5E, 255);
    public Color cleanEquator = new Color32(0xB8, 0xE2, 0xDC, 255);
    public Color pollutedGround = new Color32(0x2E, 0x32, 0x30, 255);
    public Color cleanGround = new Color32(0x48, 0x63, 0x3C, 255);
    public Color pollutedSkyTint = new Color32(0x6E, 0x6A, 0x63, 255);
    public Color cleanSkyTint = new Color32(0x4A, 0xA8, 0xE8, 255);
    public float pollutedSkyExposure = 0.85f;
    public float cleanSkyExposure = 1.35f;
    Material skyInstance;

    [Header("Referensi")]
    public HUDManager hudManager;
    public PlayerController playerController;
    public AudioSource sfxSource;
    public AudioSource ambientSource;     // Loop suasana pulau (ombak, angin, burung)
    public AudioSource musicSource;       // Musik latar
    public AudioClip victoryClip;

    public bool IsCompleted => isCompleted;
    public float ElapsedSeconds => elapsedSeconds;

    private int solarBaseIncome = 0;
    private int windBaseIncome = 0;
    private int otherBaseIncome = 0;
    private bool isCompleted = false;
    private float elapsedSeconds = 0f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        RenderSettings.fog = true;
        UpdateAtmosphere();
        RecalculateEffectiveIncome();
        NotifyStateChanged();
        if (hudManager != null)
        {
            hudManager.SetObjectiveText("Langkah 1: Injak Pad Hijau untuk membangun Panel Surya pertama atau ambil Energy Orb!");
        }
    }

    void Update()
    {
        if (!isCompleted && !HomeScreenManager.IsAtHome)
        {
            elapsedSeconds += Time.deltaTime;
        }
    }

    public void ApplyWeatherMultipliers(
        float solarMult, float windMult,
        string location, float windMs, float radWm2, float cloudPercent, bool isOnline)
    {
        solarMultiplier = Mathf.Clamp(solarMult, 0.8f, 1.2f);
        windMultiplier = Mathf.Clamp(windMult, 0.8f, 1.2f);
        RecalculateEffectiveIncome();
        NotifyStateChanged();

        if (hudManager != null)
        {
            hudManager.UpdateWeatherDisplay(location, windMs, radWm2, cloudPercent, solarMultiplier, windMultiplier, isOnline);
        }
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        ecoCoins += amount;
        NotifyStateChanged();
    }

    public bool TrySpendCoins(int cost)
    {
        if (ecoCoins < cost) return false;
        ecoCoins -= cost;
        NotifyStateChanged();
        return true;
    }

    public void RegisterBuildCompleted(
        EnergyType type, int addedIncome, float addedCleanPercent,
        string nextObjective, string eduMessage)
    {
        switch (type)
        {
            case EnergyType.Solar:
                solarBaseIncome += addedIncome;
                break;
            case EnergyType.Wind:
                windBaseIncome += addedIncome;
                break;
            default:
                otherBaseIncome += addedIncome;
                break;
        }

        RecalculateEffectiveIncome();
        completedBuilds++;
        cleanEnergyPercent = Mathf.Clamp(cleanEnergyPercent + addedCleanPercent, 0f, 100f);

        UpdateAtmosphere();
        NotifyStateChanged();

        if (hudManager != null)
        {
            if (!string.IsNullOrEmpty(eduMessage))
                hudManager.ShowEducationToast(eduMessage);

            if (!string.IsNullOrEmpty(nextObjective))
                hudManager.SetObjectiveText(nextObjective);
        }

        if (!isCompleted && (completedBuilds >= totalBuildsTarget || cleanEnergyPercent >= 100f))
        {
            TriggerVictory();
        }
    }

    void RecalculateEffectiveIncome()
    {
        float effective = (solarBaseIncome * solarMultiplier)
                        + (windBaseIncome * windMultiplier)
                        + otherBaseIncome;
        incomePerTick = Mathf.RoundToInt(effective);
    }

    void UpdateAtmosphere()
    {
        float t = Mathf.Clamp01(cleanEnergyPercent / 100f);

        if (sunLight != null)
        {
            sunLight.color = Color.Lerp(pollutedLightColor, cleanLightColor, t);
            sunLight.intensity = Mathf.Lerp(pollutedLightIntensity, cleanLightIntensity, t);
        }

        RenderSettings.fogColor = Color.Lerp(pollutedFogColor, cleanFogColor, t);
        RenderSettings.fogDensity = Mathf.Lerp(pollutedFogDensity, cleanFogDensity, t);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(pollutedSkyAmbient, cleanSkyAmbient, t);
        RenderSettings.ambientEquatorColor = Color.Lerp(pollutedEquator, cleanEquator, t);
        RenderSettings.ambientGroundColor = Color.Lerp(pollutedGround, cleanGround, t);

        // Work on a copy so play mode never writes into the skybox asset.
        if (skyInstance == null && RenderSettings.skybox != null)
            RenderSettings.skybox = skyInstance = new Material(RenderSettings.skybox);
        if (skyInstance != null)
        {
            if (skyInstance.HasProperty("_SkyTint")) skyInstance.SetColor("_SkyTint", Color.Lerp(pollutedSkyTint, cleanSkyTint, t));
            if (skyInstance.HasProperty("_Exposure")) skyInstance.SetFloat("_Exposure", Mathf.Lerp(pollutedSkyExposure, cleanSkyExposure, t));
            if (skyInstance.HasProperty("_AtmosphereThickness")) skyInstance.SetFloat("_AtmosphereThickness", Mathf.Lerp(1.6f, 0.8f, t));
        }
    }

    void TriggerVictory()
    {
        isCompleted = true;
        cleanEnergyPercent = 100f;
        UpdateAtmosphere();
        NotifyStateChanged();

        if (sfxSource != null && victoryClip != null)
            sfxSource.PlayOneShot(victoryClip);

        // Player keeps control; the HUD shows the summary after a short beat
        // so the coal plant shutting down is seen first.
        if (hudManager != null)
            hudManager.ShowVictoryPanel(ecoCoins, incomePerTick, elapsedSeconds);
    }

    public void PlaySfx(AudioClip clip, float volumeScale = 1f)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip, volumeScale);
    }

    void NotifyStateChanged()
    {
        if (hudManager != null)
            hudManager.RefreshAll(ecoCoins, incomePerTick, cleanEnergyPercent, completedBuilds, totalBuildsTarget);

        OnStateChanged?.Invoke();
    }
}
