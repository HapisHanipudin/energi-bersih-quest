using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Perk permanen Kredit Karbon. Level tiap perk 0..3, biaya 25 * (level + 1).
/// </summary>
public enum PrestigePerk
{
    IncomeBoost = 0,
    BuildDiscount = 1,
    CarryCapacity = 2,
    FasterRepair = 3,
    StarterBonus = 4,
    XPBoost = 5
}

/// <summary>
/// Rebirth / Prestige: Kredit Karbon, Poin Riset, perk permanen, dan skala pulau baru.
/// State disimpan di PlayerPrefs supaya Level, Codex, perk, kredit, dan poin riset
/// tetap ada saat scene dimuat ulang ke pulau berikutnya.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(80)]
public class PrestigeManager : MonoBehaviour
{
    public const int MaxPerkLevel = 3;
    public const int PerkCount = 6;
    public const float Co2KgPerEcoCoin = 0.35f;

    const string KeyRebirth = "ebq_rebirth_count";
    const string KeyCredits = "ebq_carbon_credits";
    const string KeyResearch = "ebq_research_points";
    const string KeyCo2 = "ebq_co2_kg";
    const string KeyPerk = "ebq_perk_";
    const string KeyLevel = "ebq_level";
    const string KeyXp = "ebq_xp";
    const string KeyCodex = "ebq_codex_retained";
    const string KeyBrokenLast = "ebq_broken_plant_count";
    const string KeyBrokenLog = "ebq_broken_plant_log";
    const string KeyStarterPending = "ebq_starter_pending";

    public static PrestigeManager Instance { get; private set; }

    /// <summary>Delta Poin Riset yang baru didapat. Koordinator menjembatani ini ke TechTreeManager.</summary>
    public event Action<int> OnResearchPointsEarned;
    public event Action OnPrestigeChanged;

    public int RebirthCount { get; private set; }
    public int CarbonCredits { get; private set; }
    int fallbackResearchPoints;
    public int PrestigeResearchPoints
    {
        get => TechTreeManager.Instance != null ? TechTreeManager.Instance.ResearchPoints : fallbackResearchPoints;
        private set => fallbackResearchPoints = Mathf.Max(0, value);
    }
    public float TotalCO2AvoidedKg { get; private set; }
    public int IslandNumber => RebirthCount + 1;
    public int LastBrokenPlantCount { get; private set; }

    public float PriceScale => Mathf.Min(3.0f, 1f + 0.35f * RebirthCount);
    public float DisasterFrequencyScale => Mathf.Min(2.2f, 1f + 0.20f * RebirthCount);
    public float PowerDemandScale => 1f + 0.30f * RebirthCount;

    public float IncomeMultiplier => 1f + 0.12f * GetPerkLevel(PrestigePerk.IncomeBoost);
    public float BuildCostMultiplier => Mathf.Max(0.52f, 1f - 0.08f * GetPerkLevel(PrestigePerk.BuildDiscount));
    public float RepairSpeedMultiplier => 1f + 0.20f * GetPerkLevel(PrestigePerk.FasterRepair);
    public float XpMultiplier => 1f + 0.15f * GetPerkLevel(PrestigePerk.XPBoost);
    public int CarrySlotCount => 1 + GetPerkLevel(PrestigePerk.CarryCapacity);
    public int StarterEcoCoins => 100 * GetPerkLevel(PrestigePerk.StarterBonus);
    public float AverageStars => starSamples > 0 ? (float)starSum / starSamples : 2f;

    static readonly string[] PerkTitles =
    {
        "Dorongan Pendapatan",
        "Diskon Bangun",
        "Kapasitas Bawa",
        "Perbaikan Cepat",
        "Modal Pulau Baru",
        "Dorongan XP"
    };

    static readonly string[] PerkEffects =
    {
        "+12% pendapatan EcoCoin per level",
        "-8% biaya bangun per level",
        "+1 slot bawa komponen per level",
        "+20% kecepatan perbaikan per level",
        "+100 EcoCoin awal per level di pulau baru",
        "+15% perolehan XP per level"
    };

    readonly int[] perkLevels = new int[PerkCount];
    readonly List<BuildSiteController> hookedSites = new List<BuildSiteController>();
    readonly Dictionary<int, int> padBaseCosts = new Dictionary<int, int>();

    int starSum;
    int starSamples;
    int trackedXp;
    int ignoreStarterOnThisInstance;
    float tickTimer;
    float saveTimer;
    float repairBase = -1f;
    float disasterMinBase = -1f;
    float disasterMaxBase = -1f;
    float disasterFirstBase = -1f;
    bool xpBound;
    bool eligibilityHinted;
    bool rebirthing;

    GameObject badgeRoot;
    TMP_Text badgeLabel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterBootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindObjectOfType<PrestigeManager>() != null) return;
        GameObject host = GameObject.Find("GameManager");
        if (host == null)
        {
            TycoonManager tycoon = FindObjectOfType<TycoonManager>();
            if (tycoon != null) host = tycoon.gameObject;
        }
        if (host == null) return;
        host.AddComponent<PrestigeManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        Load();
        if (PlayerProgressionManager.Instance != null)
            RestoreProgression(PlayerProgressionManager.Instance);
        if (GetComponent<PrestigeUI>() == null)
            gameObject.AddComponent<PrestigeUI>();
    }

    void Start()
    {
        BindProgression();
        ApplyRepairSpeed();
        ApplyBuildPrices();
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        UnbindProgression();
        UnhookSites();
        if (Application.isPlaying)
            Save();
        Instance = null;
    }

    void Update()
    {
        BindProgression();
        ApplyStarterBonus();
        ApplyDisasterScale();
        ApplyRepairSpeed();
        TrackSites();
        RefreshBadge();
        MaybeHintRebirth();
        AccumulateTick();
    }

    public static string PerkTitle(PrestigePerk perk) => PerkTitles[(int)perk];
    public static string PerkEffect(PrestigePerk perk) => PerkEffects[(int)perk];

    public int GetPerkLevel(PrestigePerk perk)
    {
        int index = (int)perk;
        if (index < 0 || index >= perkLevels.Length) return 0;
        return perkLevels[index];
    }

    public int NextPerkCost(PrestigePerk perk)
    {
        int level = GetPerkLevel(perk);
        if (level >= MaxPerkLevel) return 0;
        return 25 * (level + 1);
    }

    public bool TryBuyPerk(PrestigePerk perk)
    {
        int cost = NextPerkCost(perk);
        if (cost <= 0 || CarbonCredits < cost) return false;
        CarbonCredits -= cost;
        perkLevels[(int)perk] = GetPerkLevel(perk) + 1;
        Save();
        ApplyRepairSpeed();
        ApplyBuildPrices();
        OnPrestigeChanged?.Invoke();
        return true;
    }

    public int ScaleCoinCost(int baseCost)
    {
        if (baseCost <= 0) return 0;
        if (GameSettings.DemoMode) return baseCost;
        float scaled = baseCost * PriceScale * BuildCostMultiplier;
        return Mathf.Max(1, Mathf.RoundToInt(scaled));
    }

    public bool TrySpendResearchPoints(int cost)
    {
        if (cost < 0) return false;
        if (cost == 0) return true;
        if (TechTreeManager.Instance != null)
        {
            if (!TechTreeManager.Instance.TrySpendResearchPoints(cost)) return false;
            fallbackResearchPoints = TechTreeManager.Instance.ResearchPoints;
            Save();
            OnPrestigeChanged?.Invoke();
            return true;
        }
        if (fallbackResearchPoints < cost) return false;
        fallbackResearchPoints -= cost;
        Save();
        OnPrestigeChanged?.Invoke();
        return true;
    }

    public void RefundResearchPoints(int amount)
    {
        if (amount <= 0) return;
        if (TechTreeManager.Instance != null)
        {
            TechTreeManager.Instance.AddResearchPoints(amount);
            fallbackResearchPoints = TechTreeManager.Instance.ResearchPoints;
        }
        else
        {
            fallbackResearchPoints += amount;
        }
        Save();
        OnPrestigeChanged?.Invoke();
    }

    public int EstimateCarbonCredits(float elapsedSec, float avgStars, float co2Kg)
    {
        float minutes = Mathf.Clamp(elapsedSec / 60f, 0.5f, 40f);
        float pace = Mathf.Lerp(1.15f, 0.75f, Mathf.InverseLerp(4f, 25f, minutes));
        float stars = Mathf.Clamp(avgStars <= 0.01f ? 2f : avgStars, 1f, 3f);
        float co2Term = Mathf.Clamp(Mathf.Max(0f, co2Kg) / 800f, 0f, 4f);
        float island = 1f + 0.08f * Mathf.Min(RebirthCount, 8);
        float raw = (16f + co2Term * 6f) * pace * (stars / 2f) * island;
        return Mathf.Clamp(Mathf.RoundToInt(raw), 12, 96);
    }

    public int EstimateResearchPoints()
    {
        int level = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        float clean = TycoonManager.Instance != null ? TycoonManager.Instance.cleanEnergyPercent : 0f;
        int raw = 6 + Mathf.Min(RebirthCount, 8) * 3 + Mathf.RoundToInt(clean / 20f) + Mathf.Min(level, 12);
        return Mathf.Clamp(raw, 8, 48);
    }

    public bool CanRebirth(out string reason)
    {
        if (rebirthing)
        {
            reason = "Rebirth sedang diproses.";
            return false;
        }

        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null)
        {
            reason = "Sistem pulau belum siap.";
            return false;
        }

        if (!(tycoon.IsCompleted || tycoon.cleanEnergyPercent >= 100f))
        {
            reason = $"Energi bersih {tycoon.cleanEnergyPercent:0}%. Capai 100% untuk Rebirth.";
            return false;
        }

        reason = "Pulau ini siap dilahirkan kembali.";
        return true;
    }

    public bool ExecuteRebirth()
    {
        if (!CanRebirth(out _)) return false;
        rebirthing = true;

        TycoonManager tycoon = TycoonManager.Instance;
        int credits = EstimateCarbonCredits(tycoon.ElapsedSeconds, AverageStars, TotalCO2AvoidedKg);
        int points = EstimateResearchPoints();
        int broken = CountBrokenPlants();

        CarbonCredits += credits;
        if (TechTreeManager.Instance == null)
            fallbackResearchPoints += points;
        LastBrokenPlantCount = broken;
        RebirthCount++;
        ignoreStarterOnThisInstance = 1;
        PlayerPrefs.SetInt(KeyStarterPending, 1);
        OnResearchPointsEarned?.Invoke(points);
        if (TechTreeManager.Instance != null)
            fallbackResearchPoints = TechTreeManager.Instance.ResearchPoints;
        SaveSnapshot(broken);
        OnPrestigeChanged?.Invoke();

        ConfettiCelebration confetti = FindObjectOfType<ConfettiCelebration>();
        if (confetti == null)
            confetti = tycoon.gameObject.AddComponent<ConfettiCelebration>();
        confetti.PlayCelebration();
        tycoon.PlaySfx(tycoon.victoryClip);
        if (tycoon.hudManager != null)
        {
            tycoon.hudManager.ShowEducationToast(
                $"[REBIRTH] +{credits} Kredit Karbon, +{points} Poin Riset. Menuju Pulau #{IslandNumber}.");
        }

        PrestigeUI ui = GetComponent<PrestigeUI>();
        if (ui != null && PrestigeUI.IsOpen)
            ui.SetOpen(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;
        StartCoroutine(ReloadNextIsland());
        return true;
    }

    IEnumerator ReloadNextIsland()
    {
        yield return new WaitForSecondsRealtime(1.15f);
        HomeScreenManager.SkipHomeOnNextLoad();
        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex >= 0)
            SceneManager.LoadScene(active.buildIndex);
        else
            SceneManager.LoadScene(active.name);
    }

    void AccumulateTick()
    {
        if (HomeScreenManager.IsAtHome || rebirthing) return;
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null || tycoon.IsCompleted) return;
        int income = tycoon.incomePerTick;
        if (income <= 0) return;

        tickTimer += Time.deltaTime;
        if (tickTimer < 2f) return;
        tickTimer -= 2f;

        TotalCO2AvoidedKg += income * Co2KgPerEcoCoin;
        int bonus = Mathf.RoundToInt(income * (IncomeMultiplier - 1f));
        if (bonus > 0)
            tycoon.AddCoins(bonus);

        saveTimer += 2f;
        if (saveTimer < 16f) return;
        saveTimer = 0f;
        Save();
    }

    void MaybeHintRebirth()
    {
        if (eligibilityHinted || rebirthing || HomeScreenManager.IsAtHome) return;
        if (!CanRebirth(out _)) return;
        eligibilityHinted = true;
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon != null && tycoon.hudManager != null)
            tycoon.hudManager.ShowEducationToast("Pulau siap. Tekan [P] untuk membuka panel Rebirth.");
    }

    void ApplyStarterBonus()
    {
        if (ignoreStarterOnThisInstance == 1) return;
        if (PlayerPrefs.GetInt(KeyStarterPending, 0) != 1) return;
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon == null) return;

        PlayerPrefs.SetInt(KeyStarterPending, 0);
        PlayerPrefs.Save();
        int bonus = StarterEcoCoins;
        if (bonus > 0)
            tycoon.AddCoins(bonus);
        if (tycoon.hudManager != null)
        {
            string modal = bonus > 0 ? $" Modal awal +{bonus} EcoCoin." : "";
            tycoon.hudManager.ShowEducationToast($"[REBIRTH] Selamat datang di Pulau #{IslandNumber}.{modal} Tekan [P] untuk Prestige.");
        }
    }

    void ApplyDisasterScale()
    {
        DisasterEventManager disaster = DisasterEventManager.Instance;
        if (disaster == null) return;
        if (disasterMinBase < 0f)
        {
            disasterMinBase = disaster.minIntervalSeconds;
            disasterMaxBase = disaster.maxIntervalSeconds;
            disasterFirstBase = disaster.firstEventDelaySeconds;
        }

        float scale = GameSettings.DemoMode ? 1f : Mathf.Max(1f, DisasterFrequencyScale);
        disaster.minIntervalSeconds = Mathf.Max(12f, disasterMinBase / scale);
        disaster.maxIntervalSeconds = Mathf.Max(disaster.minIntervalSeconds + 6f, disasterMaxBase / scale);
        disaster.firstEventDelaySeconds = Mathf.Max(4f, disasterFirstBase / scale);
    }

    public void ApplyBuildPrices()
    {
        TycoonBuyPad[] pads = FindObjectsOfType<TycoonBuyPad>(true);
        for (int i = 0; i < pads.Length; i++)
        {
            TycoonBuyPad pad = pads[i];
            if (pad == null) continue;
            int id = pad.GetInstanceID();
            if (!padBaseCosts.ContainsKey(id))
                padBaseCosts[id] = pad.cost;
            int scaled = ScaleCoinCost(padBaseCosts[id]);
            if (pad.cost == scaled) continue;
            pad.cost = scaled;
            if (pad.isActiveAndEnabled)
                pad.UpdatePadVisual();
        }
    }

    public void ApplyRepairSpeed()
    {
        PlayerController player = null;
        if (TycoonManager.Instance != null)
            player = TycoonManager.Instance.playerController;
        if (player == null)
            player = FindObjectOfType<PlayerController>();
        if (player == null) return;
        if (repairBase < 0f)
            repairBase = Mathf.Max(0.4f, player.repairDuration);
        player.repairDuration = Mathf.Max(0.4f, repairBase / RepairSpeedMultiplier);
    }

    void BindProgression()
    {
        if (xpBound) return;
        PlayerProgressionManager progression = PlayerProgressionManager.Instance;
        if (progression == null) return;
        RestoreProgression(progression);
        trackedXp = TotalXp(progression);
        progression.OnProgressionChanged += HandleProgressionChanged;
        xpBound = true;
    }

    void UnbindProgression()
    {
        if (!xpBound || PlayerProgressionManager.Instance == null) return;
        PlayerProgressionManager.Instance.OnProgressionChanged -= HandleProgressionChanged;
        xpBound = false;
    }

    void HandleProgressionChanged()
    {
        PlayerProgressionManager progression = PlayerProgressionManager.Instance;
        if (progression == null) return;
        int total = TotalXp(progression);
        int delta = total - trackedXp;
        trackedXp = total;
        if (delta <= 0) return;
        int bonus = Mathf.RoundToInt(delta * (XpMultiplier - 1f));
        if (bonus <= 0) return;
        progression.OnProgressionChanged -= HandleProgressionChanged;
        progression.AddXP(bonus, "Perk Dorongan XP");
        trackedXp = TotalXp(progression);
        progression.OnProgressionChanged += HandleProgressionChanged;
    }

    void TrackSites()
    {
        List<BuildSiteController> sites = BuildSiteController.AllSites;
        for (int i = 0; i < sites.Count; i++)
        {
            BuildSiteController site = sites[i];
            if (site == null || hookedSites.Contains(site)) continue;
            hookedSites.Add(site);
            site.OnAssemblyCompleted += HandleAssemblyCompleted;
        }
    }

    void UnhookSites()
    {
        for (int i = 0; i < hookedSites.Count; i++)
        {
            if (hookedSites[i] != null)
                hookedSites[i].OnAssemblyCompleted -= HandleAssemblyCompleted;
        }
        hookedSites.Clear();
    }

    void HandleAssemblyCompleted(BuildSiteController site, int stars, int output)
    {
        if (stars <= 0) return;
        starSum += Mathf.Clamp(stars, 1, 3);
        starSamples++;
    }

    void RefreshBadge()
    {
        bool show = RebirthCount > 0 && !HomeScreenManager.IsAtHome;
        if (show && badgeRoot == null)
            CreateBadge();
        if (badgeRoot == null) return;
        if (badgeLabel != null)
            badgeLabel.text = $"Pulau #{IslandNumber}  •  Rebirth: {RebirthCount}";
        if (badgeRoot.activeSelf != show)
            badgeRoot.SetActive(show);
    }

    void CreateBadge()
    {
        HUDManager hud = FindObjectOfType<HUDManager>();
        Canvas canvas = hud != null ? hud.GetComponent<Canvas>() : null;
        if (canvas == null)
            canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        badgeRoot = new GameObject("PrestigeIslandBadge", typeof(RectTransform), typeof(Image));
        RectTransform rect = badgeRoot.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -14f);
        rect.sizeDelta = new Vector2(280f, 34f);
        Image image = badgeRoot.GetComponent<Image>();
        image.color = new Color(0.05f, 0.16f, 0.18f, 0.9f);
        image.raycastTarget = false;

        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform labelRect = labelGo.GetComponent<RectTransform>();
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 2f);
        labelRect.offsetMax = new Vector2(-12f, -2f);
        badgeLabel = labelGo.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = AssemblyVisualBuilder.ResolveProjectFont();
        if (font != null) badgeLabel.font = font;
        badgeLabel.fontSize = 16f;
        badgeLabel.fontStyle = FontStyles.Bold;
        badgeLabel.alignment = TextAlignmentOptions.Center;
        badgeLabel.color = new Color(0.78f, 0.96f, 0.88f, 1f);
        badgeLabel.raycastTarget = false;
        badgeLabel.text = $"Pulau #{IslandNumber}  •  Rebirth: {RebirthCount}";
        rect.SetAsLastSibling();
    }

    void Load()
    {
        RebirthCount = Mathf.Max(0, PlayerPrefs.GetInt(KeyRebirth, 0));
        CarbonCredits = Mathf.Max(0, PlayerPrefs.GetInt(KeyCredits, 0));
        PrestigeResearchPoints = Mathf.Max(0, PlayerPrefs.GetInt(KeyResearch, 0));
        TotalCO2AvoidedKg = Mathf.Max(0f, PlayerPrefs.GetFloat(KeyCo2, 0f));
        LastBrokenPlantCount = Mathf.Max(0, PlayerPrefs.GetInt(KeyBrokenLast, 0));
        for (int i = 0; i < perkLevels.Length; i++)
            perkLevels[i] = Mathf.Clamp(PlayerPrefs.GetInt(KeyPerk + i, 0), 0, MaxPerkLevel);
    }

    public static void ResetAllPrefs()
    {
        PlayerPrefs.DeleteKey(KeyRebirth);
        PlayerPrefs.DeleteKey(KeyCredits);
        PlayerPrefs.DeleteKey(KeyResearch);
        PlayerPrefs.DeleteKey(KeyCo2);
        PlayerPrefs.DeleteKey(KeyLevel);
        PlayerPrefs.DeleteKey(KeyXp);
        PlayerPrefs.DeleteKey(KeyCodex);
        PlayerPrefs.DeleteKey(KeyBrokenLast);
        PlayerPrefs.DeleteKey(KeyBrokenLog);
        PlayerPrefs.DeleteKey(KeyStarterPending);
        for (int i = 0; i < 16; i++)
            PlayerPrefs.DeleteKey(KeyPerk + i);
        PlayerPrefs.Save();

        if (Instance != null)
        {
            Instance.Load();
            Instance.OnPrestigeChanged?.Invoke();
        }
    }

    void Save()
    {
        PlayerPrefs.SetInt(KeyRebirth, RebirthCount);
        PlayerPrefs.SetInt(KeyCredits, CarbonCredits);
        PlayerPrefs.SetInt(KeyResearch, PrestigeResearchPoints);
        PlayerPrefs.SetFloat(KeyCo2, TotalCO2AvoidedKg);
        PlayerPrefs.SetInt(KeyBrokenLast, LastBrokenPlantCount);
        for (int i = 0; i < perkLevels.Length; i++)
            PlayerPrefs.SetInt(KeyPerk + i, perkLevels[i]);
        PlayerPrefs.Save();
    }

    void SaveSnapshot(int brokenCount)
    {
        PlayerProgressionManager progression = PlayerProgressionManager.Instance;
        if (progression != null)
        {
            PlayerPrefs.SetInt(KeyLevel, progression.Level);
            PlayerPrefs.SetInt(KeyXp, progression.CurrentXP);
        }

        PlayerPrefs.SetString(KeyCodex, BuildCodexSnapshot());
        PlayerPrefs.SetInt(KeyBrokenLast, brokenCount);
        string line = $"pulau={IslandNumber - 1};rusak={brokenCount}";
        string previous = PlayerPrefs.GetString(KeyBrokenLog, "");
        PlayerPrefs.SetString(KeyBrokenLog, string.IsNullOrEmpty(previous) ? line : previous + "|" + line);
        LastBrokenPlantCount = brokenCount;
        Save();
    }

    static string BuildCodexSnapshot()
    {
        IReadOnlyList<EnergyCodexEntry> entries = EnergyCodexData.GetAllEntries();
        var builder = new StringBuilder();
        for (int i = 0; i < entries.Count; i++)
        {
            if (i > 0) builder.Append(',');
            builder.Append(entries[i].id);
        }
        return builder.ToString();
    }

    static void RestoreProgression(PlayerProgressionManager progression)
    {
        if (!PlayerPrefs.HasKey(KeyLevel)) return;
        int level = Mathf.Max(1, PlayerPrefs.GetInt(KeyLevel, 1));
        int xp = Mathf.Max(0, PlayerPrefs.GetInt(KeyXp, 0));
        SetIntProperty(progression, "Level", level);
        SetIntProperty(progression, "CurrentXP", xp);
    }

    static void SetIntProperty(object target, string propertyName, int value)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        MethodInfo setter = property != null ? property.GetSetMethod(true) : null;
        if (setter != null)
            setter.Invoke(target, new object[] { value });
    }

    static int TotalXp(PlayerProgressionManager progression)
    {
        int total = progression.CurrentXP;
        for (int level = 1; level < progression.Level; level++)
            total += PlayerProgressionManager.XPToNextLevel(level);
        return total;
    }

    static int CountBrokenPlants()
    {
        int count = 0;
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController plant = PowerPlantController.AllPlants[i];
            if (plant != null && plant.isBroken)
                count++;
        }
        return count;
    }
}
