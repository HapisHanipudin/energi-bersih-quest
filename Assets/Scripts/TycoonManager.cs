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

    [Header("Referensi")]
    public HUDManager hudManager;
    public PlayerController playerController;
    public AudioSource sfxSource;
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
        if (!isCompleted)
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
    }

    void TriggerVictory()
    {
        isCompleted = true;
        cleanEnergyPercent = 100f;
        UpdateAtmosphere();
        NotifyStateChanged();

        if (sfxSource != null && victoryClip != null)
            sfxSource.PlayOneShot(victoryClip);

        if (playerController != null)
            playerController.SetInputEnabled(false);

        if (hudManager != null)
            hudManager.ShowVictoryPanel(ecoCoins, incomePerTick, elapsedSeconds);
    }

    public void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }

    void NotifyStateChanged()
    {
        if (hudManager != null)
            hudManager.RefreshAll(ecoCoins, incomePerTick, cleanEnergyPercent, completedBuilds, totalBuildsTarget);

        OnStateChanged?.Invoke();
    }
}
