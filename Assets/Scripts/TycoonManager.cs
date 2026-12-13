using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnergyType
{
    General,
    Solar,
    Wind,
    Hydro,
    Geothermal,
    Wave,
    Ocean,
    Osmotic,
    Airborne,
    Future
}

public class TycoonManager : MonoBehaviour
{
    public static TycoonManager Instance { get; private set; }

    public event Action OnStateChanged;

    [Header("Ekonomi Tycoon")]
    public int ecoCoins = 100;             // Modal awal
    public int incomePerTick = 0;          // Total income efektif per tick (sudah kena multiplier cuaca & penalti rusak)

    [Header("Multiplier Cuaca Realtime (0.8 - 1.2)")]
    [Range(0.8f, 1.2f)] public float solarMultiplier = 1f;
    [Range(0.8f, 1.2f)] public float windMultiplier = 1f;
    [Range(0.8f, 1.2f)] public float rainMultiplier = 1f;

    [Header("Progres SDG 7 (Energi Bersih)")]
    [Range(0, 100)]
    public float cleanEnergyPercent = 0f;
    public int completedBuilds = 0;
    public int totalBuildsTarget = 5;      // Jumlah total TycoonBuyPad hingga tamat

    [Header("Transisi Atmosfer & Siklus Siang/Malam Live")]
    public Light sunLight;
    public Color pollutedLightColor = new Color(0.55f, 0.55f, 0.6f);
    public Color cleanLightColor = new Color(1f, 0.96f, 0.88f);
    public float pollutedLightIntensity = 0.55f;
    public float cleanLightIntensity = 1.25f;
    public Color pollutedFogColor = new Color(0.45f, 0.48f, 0.5f);
    public Color cleanFogColor = new Color(0.72f, 0.88f, 0.98f);
    public float pollutedFogDensity = 0.018f;
    public float cleanFogDensity = 0.003f;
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
    public AudioSource ambientSource;
    public AudioSource musicSource;
    public AudioClip victoryClip;

    public bool IsCompleted => isCompleted;
    public bool LoadedFromSave { get; private set; }
    public float ElapsedSeconds => elapsedSeconds;

    private int solarBaseIncome = 0;
    private int windBaseIncome = 0;
    private int hydroBaseIncome = 0;
    private int otherBaseIncome = 0;

    private int brokenSolarPenalty = 0;
    private int brokenWindPenalty = 0;
    private int brokenHydroPenalty = 0;
    private int brokenOtherPenalty = 0;

    private PlayerProgressionManager progression;
    private ConfettiCelebration confetti;

    private bool isCompleted = false;
    private float elapsedSeconds = 0f;
    private float atmosphereTimer = 0f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        progression = PlayerProgressionManager.Instance;
        if (progression == null) progression = gameObject.AddComponent<PlayerProgressionManager>();
        progression.OnLevelUp += CelebrateLevelUp;
        GameSettings.DemoModeChanged += RefreshIncome;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        if (progression != null) progression.OnLevelUp -= CelebrateLevelUp;
        GameSettings.DemoModeChanged -= RefreshIncome;
        Instance = null;
    }

    void Start()
    {
        EnsureRuntimeSystems();
        RenderSettings.fog = true;
        StageZoneSpawnController.EnsureSceneSetupNow();

        var pm = GameProgressManager.Instance;
        if (pm != null && pm.HasPendingLoad)
        {
            ApplySaveData(pm.ConsumePendingLoad());
        }
        else
        {
            UpdateAtmosphere();
            ApplyStartingBalance();
            if (hudManager != null && (pm == null || pm.ActiveStageIndex <= 0))
            {
                hudManager.SetObjectiveText("Langkah 1: Injak Tombol Bulat Hijau Bercahaya untuk membangun Panel Surya pertama!");
            }
        }
    }

    void ApplySaveData(GameProgressManager.SaveSlotData data)
    {
        if (data == null) return;
        LoadedFromSave = true;

        ecoCoins = data.ecoCoins;
        elapsedSeconds = data.playTimeSeconds;
        completedBuilds = data.completedBuilds;
        cleanEnergyPercent = Mathf.Clamp(data.cleanEnergyPercent, 0f, 100f);
        isCompleted = cleanEnergyPercent >= 100f || completedBuilds >= totalBuildsTarget;

        solarBaseIncome = 0;
        windBaseIncome = 0;
        hydroBaseIncome = 0;
        otherBaseIncome = 0;

        string lastNextObj = "Lanjutkan pembangunan pembangkit energi bersih!";
        var purchasedSet = new HashSet<string>(data.purchasedPadNames ?? new List<string>());
        var assemblyByPad = new Dictionary<string, GameProgressManager.AssemblyPadData>();
        if (data.assemblyPads != null)
            foreach (var assembly in data.assemblyPads)
                if (assembly != null && !string.IsNullOrEmpty(assembly.padName))
                    assemblyByPad[assembly.padName] = assembly;

        var pads = FindObjectsOfType<TycoonBuyPad>(true);
        foreach (var pad in pads)
        {
            if (purchasedSet.Contains(pad.gameObject.name))
            {
                assemblyByPad.TryGetValue(pad.gameObject.name, out var assembly);
                int output = assembly != null ? assembly.output : pad.incomeBonus;
                bool pending = assembly != null && assembly.pending;
                pad.RestorePurchasedSilently(pending, output);
                if (pending) continue;
                AddBaseIncome(pad.energyType, output);
                if (!string.IsNullOrEmpty(pad.nextObjectiveHint))
                    lastNextObj = pad.nextObjectiveHint;
            }
        }

        // A restored unlock may reveal another pad that the save has already purchased.
        foreach (var pad in pads)
            if (pad.IsPurchased)
                pad.gameObject.SetActive(false);

        if (data.collectedOrbNames != null && data.collectedOrbNames.Count > 0)
        {
            var collectedSet = new HashSet<string>(data.collectedOrbNames);
            foreach (var orb in FindObjectsOfType<EnergyOrbPickup>())
            {
                if (orb != null && collectedSet.Contains(orb.gameObject.name))
                    Destroy(orb.gameObject);
            }
        }

        var collector = FindObjectOfType<EnergyCollectorPad>();
        if (collector != null)
        {
            if (GameProgressManager.Instance != null)
                collector.ApplyCapacityBonus(GameProgressManager.Instance.GetCollectorBonusCapacity());
            collector.RestoreStoredCoins(data.collectorStoredCoins);
        }

        if (playerController != null)
            playerController.TeleportTo(data.playerPosition, data.playerYaw);

        if (data.playerLevel > 0)
        {
            progression.RestoreProgress(data.playerLevel, data.playerXP);
            if (ImpactAndAchievementsManager.Instance != null)
                ImpactAndAchievementsManager.Instance.CO2AvoidedKg = Mathf.Max(0f, data.co2AvoidedKg);
        }

        StageZoneSpawnController.ReapplyCompletedIslandsPassiveIncome();
        UpdateAtmosphere();
        RecalculateEffectiveIncome();
        NotifyStateChanged();

        if (hudManager != null)
        {
            hudManager.SetObjectiveText(isCompleted ? "Misi SDG 7 selesai! Desa 100% Energi Bersih." : lastNextObj);
        }
    }

    public void NotifyUpgradesChanged() => RefreshIncome();

    public void ApplyStartingBalance()
    {
        if (GameProgressManager.Instance != null)
            ecoCoins = GameProgressManager.Instance.GetInitialCoinsForRun();
        RefreshIncome();
    }

    void EnsureRuntimeSystems()
    {
        // Pastikan DisasterEventManager & ConfettiCelebration tersedia otomatis di scene
        if (GetComponent<DisasterEventManager>() == null && FindObjectOfType<DisasterEventManager>() == null)
        {
            gameObject.AddComponent<DisasterEventManager>();
        }
        confetti = GetComponent<ConfettiCelebration>();
        if (confetti == null) confetti = FindObjectOfType<ConfettiCelebration>();
        if (confetti == null) confetti = gameObject.AddComponent<ConfettiCelebration>();
        if (playerController == null) playerController = FindObjectOfType<PlayerController>();
        PowerPlantController.EnsureAllStructuresInitialized();
    }

    void Update()
    {
        if (!isCompleted && !HomeScreenManager.IsAtHome && !PauseMenu.IsPaused)
        {
            elapsedSeconds += Time.deltaTime;
        }

        atmosphereTimer += Time.unscaledDeltaTime;
        if (atmosphereTimer >= 1f)
        {
            atmosphereTimer = 0f;
            UpdateAtmosphere();
        }
    }

    public void ApplyWeatherMultipliers(
        float solarMult, float windMult,
        string location, float windMs, float radWm2, float cloudPercent, bool isOnline,
        float tempC = 28f, string conditionLabel = "Cerah Berawan", string timeLabel = "", bool isNight = false)
    {
        ApplyWeatherMultipliers(solarMult, windMult, 1f, location, windMs, radWm2, cloudPercent,
            isOnline, tempC, conditionLabel, timeLabel, isNight);
    }

    public void ApplyWeatherMultipliers(
        float solarMult, float windMult, float rainMult,
        string location, float windMs, float radWm2, float cloudPercent, bool isOnline,
        float tempC = 28f, string conditionLabel = "Cerah Berawan", string timeLabel = "", bool isNight = false)
    {
        solarMultiplier = Mathf.Clamp(solarMult, 0.8f, 1.2f);
        windMultiplier = Mathf.Clamp(windMult, 0.8f, 1.2f);
        rainMultiplier = WeatherService.ClampRainMultiplier(rainMult);
        UpdateAtmosphere();
        RefreshIncome();

        if (hudManager != null)
        {
            hudManager.UpdateWeatherDisplay(
                location, windMs, radWm2, cloudPercent,
                solarMultiplier, windMultiplier, rainMultiplier, isOnline,
                tempC, conditionLabel, timeLabel, isNight);
        }
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        ecoCoins += amount;
        if (GameProgressManager.Instance != null)
            GameProgressManager.Instance.RecordCoinsEarned(amount, ecoCoins);
        NotifyStateChanged();
    }

    public bool TrySpendCoins(int cost)
    {
        if (ecoCoins < cost) return false;
        ecoCoins -= cost;
        NotifyStateChanged();
        return true;
    }

    public void SetPlantBrokenPenalty(EnergyType type, int incomeAmount, bool broken)
    {
        int delta = broken ? incomeAmount : -incomeAmount;
        switch (type)
        {
            case EnergyType.Solar:
                brokenSolarPenalty = Mathf.Max(0, brokenSolarPenalty + delta);
                break;
            case EnergyType.Wind:
                brokenWindPenalty = Mathf.Max(0, brokenWindPenalty + delta);
                break;
            case EnergyType.Hydro:
                brokenHydroPenalty = Mathf.Max(0, brokenHydroPenalty + delta);
                break;
            default:
                brokenOtherPenalty = Mathf.Max(0, brokenOtherPenalty + delta);
                break;
        }
        RecalculateEffectiveIncome();
        NotifyStateChanged();

        // Jika seluruh 5 tahap sudah selesai dibangun dan pembangkit yang rusak baru saja selesai diperbaiki -> Victory!
        if (!broken && !isCompleted && (completedBuilds >= totalBuildsTarget || cleanEnergyPercent >= 100f))
        {
            if (!PowerPlantController.HasAnyBrokenPlant())
            {
                TriggerVictory();
            }
        }
    }

    public void RegisterBuildCompleted(
        EnergyType type, int addedIncome, float addedCleanPercent,
        string nextObjective, string eduMessage)
    {
        AddBaseIncome(type, addedIncome);
        RecalculateEffectiveIncome();
        completedBuilds++;
        cleanEnergyPercent = Mathf.Clamp(cleanEnergyPercent + addedCleanPercent, 0f, 100f);
        TechTreeManager.EnsureExists()?.AddResearchPoints(15);

        UpdateAtmosphere();
        NotifyStateChanged();

        if (hudManager != null)
        {
            if (GameSettings.SubtitlesEnabled && !string.IsNullOrEmpty(eduMessage))
                hudManager.ShowEducationToast(eduMessage);

            if (!string.IsNullOrEmpty(nextObjective))
                hudManager.SetObjectiveText(nextObjective);
        }

        if (!isCompleted && (completedBuilds >= totalBuildsTarget || cleanEnergyPercent >= 100f))
        {
            if (PowerPlantController.HasAnyBrokenPlant())
            {
                if (hudManager != null)
                    hudManager.SetObjectiveText($"Masih ada pembangkit rusak. Tahan {GamepadInput.KeyInteract} untuk perbaiki hingga 100%.");
            }
            else
            {
                TriggerVictory();
            }
        }

        int stageIdx = GameProgressManager.Instance != null ? GameProgressManager.Instance.ActiveStageIndex : 0;
        int buildXp = 100 + stageIdx * 75;
        progression.AddXP(buildXp, "Pembangunan");
        DisasterEventManager.GrantBreathingRoom(45f);
        GameProgressManager.Instance?.RecordBuildCompleted(type, completedBuilds);
    }

    public void AddCompletedIslandPassiveIncome(EnergyType type, int addedIncome)
    {
        if (addedIncome <= 0) return;
        AddBaseIncome(type, addedIncome);
        RecalculateEffectiveIncome();
        NotifyStateChanged();
    }

    void AddBaseIncome(EnergyType type, int addedIncome)
    {
        switch (type)
        {
            case EnergyType.Solar:
                solarBaseIncome += addedIncome;
                break;
            case EnergyType.Wind:
                windBaseIncome += addedIncome;
                break;
            case EnergyType.Hydro:
                hydroBaseIncome += addedIncome;
                break;
            default:
                otherBaseIncome += addedIncome;
                break;
        }
    }

    void RecalculateEffectiveIncome()
    {
        int activeSolar = Mathf.Max(0, solarBaseIncome - brokenSolarPenalty);
        int activeWind = Mathf.Max(0, windBaseIncome - brokenWindPenalty);
        int activeHydro = Mathf.Max(0, hydroBaseIncome - brokenHydroPenalty);
        int activeOther = Mathf.Max(0, otherBaseIncome - brokenOtherPenalty);

        float incomeHydro = activeHydro * (GameSettings.DemoMode ? 1f : WeatherService.ClampRainMultiplier(rainMultiplier));

        var pm = GameProgressManager.Instance;
        float solarUpg = pm != null ? pm.GetIncomeMultiplierForType(EnergyType.Solar) : 1f;
        float windUpg = pm != null ? pm.GetIncomeMultiplierForType(EnergyType.Wind) : 1f;
        float hydroUpg = pm != null ? pm.GetIncomeMultiplierForType(EnergyType.Hydro) : 1f;
        float otherUpg = pm != null ? pm.GetIncomeMultiplierForType(EnergyType.General) : 1f;

        float effective = (activeSolar * solarMultiplier * solarUpg)
                        + (activeWind * windMultiplier * windUpg)
                        + (incomeHydro * hydroUpg)
                        + (activeOther * otherUpg);
        incomePerTick = Mathf.RoundToInt(effective);
    }

    void RefreshIncome()
    {
        RecalculateEffectiveIncome();
        NotifyStateChanged();
    }

    void CelebrateLevelUp(int level)
    {
        if (isCompleted) return;
        PlaySfx(victoryClip);
        if (confetti != null && playerController != null)
            confetti.PlayLevelUpBurst(playerController.transform);
    }

    public void UpdateAtmosphere()
    {
        float cleanT = Mathf.Clamp01(cleanEnergyPercent / 100f);

        // Ambil jam lokal live (0..24)
        float hour = WeatherService.Instance != null
            ? WeatherService.Instance.CurrentHourFloat
            : (DateTime.Now.Hour + DateTime.Now.Minute / 60f + DateTime.Now.Second / 3600f);

        float cloudFactor = WeatherService.Instance != null
            ? Mathf.Clamp01(WeatherService.Instance.currentCloudCover / 100f)
            : 0.3f;

        // dayFactor: 0 = malam penuh, 1 = siang penuh, transisi halus saat subuh (05:15-06:45) & senja (17:00-18:30)
        float dawnBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5.25f, 6.75f, hour));
        float duskBlend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(17.0f, 18.5f, hour));
        float dayFactor = Mathf.Clamp01(dawnBlend * duskBlend);

        // sunsetFactor: puncak warna keemasan/jingga saat pagi terbit & sore terbenam
        float sunriseGlow = 1f - Mathf.Abs(hour - 6.0f) / 1.1f;
        float sunsetGlow = 1f - Mathf.Abs(hour - 17.65f) / 1.1f;
        float goldenFactor = Mathf.Clamp01(Mathf.Max(sunriseGlow, sunsetGlow));

        bool isNight = hour >= 17.5f || hour < 5.75f;
        StreetLampController.RefreshAllLamps(isNight);

        // Warna siang (polusi -> bersih)
        Color daySunColor = Color.Lerp(pollutedLightColor, cleanLightColor, cleanT);
        Color goldenSunColor = new Color(1.0f, 0.68f, 0.42f);
        daySunColor = Color.Lerp(daySunColor, goldenSunColor, goldenFactor * 0.65f);

        // Warna cahaya bulan malam hari (tetap cukup terang kebiruan agar karakter, pohon & bangunan terlihat jelas)
        Color nightMoonColor = Color.Lerp(new Color(0.36f, 0.42f, 0.54f), new Color(0.48f, 0.62f, 0.85f), cleanT);

        float dayIntensity = Mathf.Lerp(pollutedLightIntensity, cleanLightIntensity, cleanT) * Mathf.Lerp(1f, 0.82f, cloudFactor);
        float nightIntensity = Mathf.Lerp(0.34f, 0.50f, cleanT);

        if (sunLight != null)
        {
            sunLight.color = Color.Lerp(nightMoonColor, daySunColor, dayFactor);
            sunLight.intensity = Mathf.Lerp(nightIntensity, dayIntensity, dayFactor);

            if (dayFactor > 0.05f)
            {
                // Rotasi matahari mengikuti jam 06:00 (timur, 8 deg) -> 12:00 (atas, 82 deg) -> 18:00 (barat, 8 deg)
                float dayProgress = Mathf.Clamp01((hour - 5.5f) / 13f);
                float sunPitch = Mathf.Sin(dayProgress * Mathf.PI) * 76f + 8f;
                float sunYaw = Mathf.Lerp(-85f, 95f, dayProgress);
                sunLight.transform.rotation = Quaternion.Euler(sunPitch, sunYaw, 0f);
            }
            else
            {
                // Posisi cahaya bulan malam
                sunLight.transform.rotation = Quaternion.Euler(40f, -135f, 0f);
            }
        }

        Color dayFog = Color.Lerp(pollutedFogColor, cleanFogColor, cleanT);
        dayFog = Color.Lerp(dayFog, new Color(0.85f, 0.58f, 0.45f), goldenFactor * 0.45f);
        Color nightFog = Color.Lerp(new Color(0.08f, 0.10f, 0.14f), new Color(0.09f, 0.15f, 0.24f), cleanT);
        RenderSettings.fogColor = Color.Lerp(nightFog, dayFog, dayFactor);
        RenderSettings.fogDensity = Mathf.Lerp(pollutedFogDensity, cleanFogDensity, cleanT) * Mathf.Lerp(0.85f, 1.0f, dayFactor);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        Color daySkyAmb = Color.Lerp(pollutedSkyAmbient, cleanSkyAmbient, cleanT);
        Color nightSkyAmb = Color.Lerp(new Color(0.18f, 0.22f, 0.30f), new Color(0.22f, 0.30f, 0.45f), cleanT);
        RenderSettings.ambientSkyColor = Color.Lerp(nightSkyAmb, daySkyAmb, dayFactor);

        Color dayEqAmb = Color.Lerp(pollutedEquator, cleanEquator, cleanT);
        Color nightEqAmb = Color.Lerp(new Color(0.14f, 0.17f, 0.22f), new Color(0.18f, 0.24f, 0.34f), cleanT);
        RenderSettings.ambientEquatorColor = Color.Lerp(nightEqAmb, dayEqAmb, dayFactor);

        Color dayGrdAmb = Color.Lerp(pollutedGround, cleanGround, cleanT);
        Color nightGrdAmb = new Color(0.10f, 0.13f, 0.15f);
        RenderSettings.ambientGroundColor = Color.Lerp(nightGrdAmb, dayGrdAmb, dayFactor);

        if (skyInstance == null && RenderSettings.skybox != null)
            RenderSettings.skybox = skyInstance = new Material(RenderSettings.skybox);

        if (skyInstance != null)
        {
            Color dayTint = Color.Lerp(pollutedSkyTint, cleanSkyTint, cleanT);
            dayTint = Color.Lerp(dayTint, new Color(0.92f, 0.55f, 0.36f), goldenFactor * 0.5f);
            Color nightTint = Color.Lerp(new Color(0.07f, 0.09f, 0.14f), new Color(0.08f, 0.14f, 0.26f), cleanT);

            if (skyInstance.HasProperty("_SkyTint"))
                skyInstance.SetColor("_SkyTint", Color.Lerp(nightTint, dayTint, dayFactor));
            if (skyInstance.HasProperty("_Exposure"))
            {
                float dayExp = Mathf.Lerp(pollutedSkyExposure, cleanSkyExposure, cleanT);
                float nightExp = Mathf.Lerp(0.24f, 0.38f, cleanT);
                skyInstance.SetFloat("_Exposure", Mathf.Lerp(nightExp, dayExp, dayFactor));
            }
            if (skyInstance.HasProperty("_AtmosphereThickness"))
            {
                float thick = Mathf.Lerp(1.6f, 0.85f, cleanT) + goldenFactor * 0.45f;
                skyInstance.SetFloat("_AtmosphereThickness", Mathf.Lerp(0.55f, thick, dayFactor));
            }
        }
    }

    void TriggerVictory()
    {
        if (isCompleted) return;
        isCompleted = true;
        cleanEnergyPercent = 100f;
        UpdateAtmosphere();
        NotifyStateChanged();

        int stars = 3;
        if (GameProgressManager.Instance != null)
            stars = GameProgressManager.Instance.RecordVictory(elapsedSeconds);

        if (sfxSource != null && victoryClip != null)
            sfxSource.PlayOneShot(victoryClip);

        if (confetti != null)
            confetti.PlayCelebration();

        if (hudManager != null)
            hudManager.ShowVictoryPanel(ecoCoins, incomePerTick, elapsedSeconds, stars);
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
