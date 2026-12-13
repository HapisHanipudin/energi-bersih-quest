using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Persistent central manager for Stages, Save/Load slots, Profile & Stats,
// Achievements, and Technology Upgrades.
public class GameProgressManager : MonoBehaviour
{
    public static GameProgressManager Instance { get; private set; }

    public const int TotalSlots = 4; // 0 = Auto-Save, 1..3 = Manual Slots
    public const int StageCount = 5;
    public const int UpgradeCount = 4;

    public event Action OnProgressUpdated;
    public event Action<AchievementDef> OnAchievementUnlocked;
    public event Action<string> OnQuickToast;

    [Serializable]
    public class StageDef
    {
        public int index;
        public string titleId;
        public string titleEn;
        public string subtitleId;
        public string subtitleEn;
        public int baseStartCoins;
        public float costMultiplier;
        public float incomeMultiplier;
        public float threeStarSeconds;
        public float twoStarSeconds;

        public string Title => GameSettings.Language == 1 ? titleEn : titleId;
        public string Subtitle => GameSettings.Language == 1 ? subtitleEn : subtitleId;
    }

    [Serializable]
    public class StageProgress
    {
        public bool unlocked;
        public bool completed;
        public int bestStars;
        public float bestTimeSeconds;
    }

    [Serializable]
    public class AchievementDef
    {
        public string id;
        public string titleId;
        public string titleEn;
        public string descId;
        public string descEn;
        public int target;
        public bool isSecret;
        public ThemeIcons.IconKind icon;

        public string Title => GameSettings.Language == 1 ? titleEn : titleId;
        public string Desc => GameSettings.Language == 1 ? descEn : descId;
    }

    [Serializable]
    public class AchievementState
    {
        public string id;
        public int progress;
        public bool unlocked;
        public string unlockedAt;
    }

    [Serializable]
    public class PlayerProfileData
    {
        public string playerName = "Eko-Pionir";
        public int avatarIndex = 0;
        public float totalPlayTimeSeconds = 0f;
        public int totalCoinsEarned = 0;
        public int totalBuildsCompleted = 0;
        public int totalOrbsCollected = 0;
        public int totalTransitionsCompleted = 0;
        public float fastestClearSeconds = 0f;
        public List<StageProgress> stages = new List<StageProgress>();
        public List<AchievementState> achievements = new List<AchievementState>();
    }

    [Serializable]
    public class AssemblyPadData
    {
        public string padName;
        public bool pending;
        public int output;
    }

    [Serializable]
    public class SaveSlotData
    {
        public int slotIndex;
        public bool exists;
        public string slotName;
        public string savedAt;
        public long savedUnix;
        public int stageIndex;
        public int highestUnlockedStage;
        public int difficulty;
        public float playTimeSeconds;
        public int ecoCoins;
        public float cleanEnergyPercent;
        public int completedBuilds;
        public int playerLevel;
        public int playerXP;
        public float co2AvoidedKg;
        public int collectorStoredCoins;
        public Vector3 playerPosition;
        public float playerYaw;
        public List<string> purchasedPadNames = new List<string>();
        public List<AssemblyPadData> assemblyPads = new List<AssemblyPadData>();
        public List<string> collectedOrbNames = new List<string>();
        public int[] upgradeLevels = new int[UpgradeCount];
    }

    public struct UpgradeDef
    {
        public int id;
        public string titleId;
        public string titleEn;
        public string descId;
        public string descEn;
        public ThemeIcons.IconKind icon;
        public Color badgeColor;
        public int[] costs;

        public string Title => GameSettings.Language == 1 ? titleEn : titleId;
        public string Desc => GameSettings.Language == 1 ? descEn : descId;
    }

    public static readonly StageDef[] Stages =
    {
        new StageDef { index = 0, titleId = "Zona 1: Desa Pusat", titleEn = "Zone 1: Central Village", subtitleId = "PLTS Silikon, PLTB, PLTMH & transisi awal desa bersih", subtitleEn = "Silicon Solar, Wind, Micro-Hydro & starter clean village", baseStartCoins = 100, costMultiplier = 1.00f, incomeMultiplier = 1.00f, threeStarSeconds = 210f, twoStarSeconds = 330f },
        new StageDef { index = 1, titleId = "Zona 2: Bukit Angin", titleEn = "Zone 2: Wind Hill", subtitleId = "PLTS Silikon, PLTB lalu Panel Tandem Perovskite & PLTP Konvensional", subtitleEn = "Solar, Wind then Perovskite Tandem & Geothermal", baseStartCoins = 95, costMultiplier = 1.00f, incomeMultiplier = 1.08f, threeStarSeconds = 200f, twoStarSeconds = 310f },
        new StageDef { index = 2, titleId = "Zona 3: Sungai Hulu", titleEn = "Zone 3: Upstream River", subtitleId = "PLTS, PLTB, PLTMH lalu Panel Tandem Perovskite & AWE", subtitleEn = "Solar, Wind, Hydro then Perovskite Tandem & AWE", baseStartCoins = 90, costMultiplier = 1.00f, incomeMultiplier = 1.12f, threeStarSeconds = 195f, twoStarSeconds = 300f },
        new StageDef { index = 3, titleId = "Zona 4: Pesisir", titleEn = "Zone 4: Coastal Beach", subtitleId = "PLTB, PLTMH lalu Gelombang Laut, Osmotik & OTEC", subtitleEn = "Wind, Hydro then Wave, Osmotic & OTEC", baseStartCoins = 85, costMultiplier = 1.00f, incomeMultiplier = 1.18f, threeStarSeconds = 185f, twoStarSeconds = 285f },
        new StageDef { index = 4, titleId = "Zona 5: Kawah Vulkanik", titleEn = "Zone 5: Volcanic Caldera", subtitleId = "PLTB, PLTMH lalu SBSP, Fusi Nuklir/SMR & EGS", subtitleEn = "Wind, Hydro then SBSP, Nuclear Fusion/SMR & EGS", baseStartCoins = 80, costMultiplier = 1.00f, incomeMultiplier = 1.25f, threeStarSeconds = 175f, twoStarSeconds = 270f }
    };

    public static readonly AchievementDef[] Achievements =
    {
        new AchievementDef { id = "first_build", titleId = "Langkah Hijau Pertama", titleEn = "First Green Step", descId = "Bangun pembangkit energi bersih pertamamu.", descEn = "Build your first clean energy plant.", target = 1, isSecret = false, icon = ThemeIcons.IconKind.Sun },
        new AchievementDef { id = "coin_collector", titleId = "Kolektor EcoCoin", titleEn = "EcoCoin Collector", descId = "Kumpulkan total 500 EcoCoin sepanjang bermain.", descEn = "Collect 500 total EcoCoins.", target = 500, isSecret = false, icon = ThemeIcons.IconKind.Coin },
        new AchievementDef { id = "orb_hunter", titleId = "Pemburu Energy Orb", titleEn = "Energy Orb Hunter", descId = "Ambil 6 Energy Orb di sekitar pulau.", descEn = "Collect 6 Energy Orbs around the island.", target = 6, isSecret = false, icon = ThemeIcons.IconKind.Bolt },
        new AchievementDef { id = "wind_hydro", titleId = "Harmoni Angin & Air", titleEn = "Wind & Water Harmony", descId = "Bangun Turbin Angin dan Kincir Mikrohidro.", descEn = "Build both Wind Turbine and Micro-Hydro.", target = 2, isSecret = false, icon = ThemeIcons.IconKind.Wind },
        new AchievementDef { id = "clean_village", titleId = "Desa 100% Bersih", titleEn = "100% Clean Village", descId = "Capai 100% energi terbarukan dan padamkan PLTU.", descEn = "Reach 100% clean energy and shut down the coal plant.", target = 1, isSecret = false, icon = ThemeIcons.IconKind.Trophy },
        new AchievementDef { id = "speed_runner", titleId = "Transisi Kilat", titleEn = "Lightning Transition", descId = "Selesaikan transisi energi bersih di bawah 3 menit.", descEn = "Complete a clean transition under 3 minutes.", target = 1, isSecret = true, icon = ThemeIcons.IconKind.Clock },
        new AchievementDef { id = "eco_tycoon", titleId = "Sultan Energi Hijau", titleEn = "Green Energy Tycoon", descId = "Miliki minimal 1.000 EcoCoin sekaligus.", descEn = "Hold at least 1,000 EcoCoins at once.", target = 1, isSecret = true, icon = ThemeIcons.IconKind.Star }
    };

    public static readonly UpgradeDef[] Upgrades =
    {
        new UpgradeDef { id = 0, titleId = "Efisiensi Panel Surya", titleEn = "Solar Efficiency", descId = "+15% pendapatan energi surya per level", descEn = "+15% solar income per level", icon = ThemeIcons.IconKind.Sun, badgeColor = ThemeUI.Colors.SolarGold, costs = new[] { 120, 220, 350 } },
        new UpgradeDef { id = 1, titleId = "Aerodinamika Angin", titleEn = "Wind Aerodynamics", descId = "+15% pendapatan turbin angin per level", descEn = "+15% wind income per level", icon = ThemeIcons.IconKind.Wind, badgeColor = ThemeUI.Colors.WindGreen, costs = new[] { 140, 250, 380 } },
        new UpgradeDef { id = 2, titleId = "Smart Collector Grid", titleEn = "Smart Collector Grid", descId = "+250 kapasitas collector & +15% hidro/umum", descEn = "+250 collector capacity & +15% hydro/grid", icon = ThemeIcons.IconKind.Drop, badgeColor = ThemeUI.Colors.HydroBlue, costs = new[] { 150, 260, 400 } },
        new UpgradeDef { id = 3, titleId = "Sepatu Eko-Sprint", titleEn = "Eco-Sprint Boots", descId = "+12% kecepatan lari & +8% tinggi lompat", descEn = "+12% movement speed & +8% jump height", icon = ThemeIcons.IconKind.Bolt, badgeColor = ThemeUI.Colors.GoldBanner, costs = new[] { 100, 180, 280 } }
    };

    public PlayerProfileData Profile { get; private set; } = new PlayerProfileData();
    public int ActiveStageIndex { get; private set; } = 0;
    public int ActiveDifficulty { get; private set; } = 1;
    public int ActiveSaveSlot { get; private set; } = 1;
    public int[] CurrentUpgrades { get; private set; } = new int[UpgradeCount];

    private SaveSlotData pendingLoadData;
    private float playTimeFlushTimer = 0f;
    private bool windBuiltInRun = false;
    private bool hydroBuiltInRun = false;
    private int orbsCollectedInRun = 0;

    string ProfilePath => Path.Combine(Application.persistentDataPath, "ebq_profile.json");
    string SavesDir => Path.Combine(Application.persistentDataPath, "ebq_saves");
    string SlotPath(int slotIndex) => Path.Combine(SavesDir, $"slot_{slotIndex}.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("GameProgressManager");
        DontDestroyOnLoad(go);
        go.AddComponent<GameProgressManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadProfile();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
        {
            SaveProfile();
            Instance = null;
        }
    }

    void Update()
    {
        if (!HomeScreenManager.IsAtHome && !PauseMenu.IsPaused && TycoonManager.Instance != null)
        {
            float dt = Time.unscaledDeltaTime;
            Profile.totalPlayTimeSeconds += dt;
            playTimeFlushTimer += dt;
            if (playTimeFlushTimer >= 15f)
            {
                playTimeFlushTimer = 0f;
                SaveProfile();
            }
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        windBuiltInRun = false;
        hydroBuiltInRun = false;
        orbsCollectedInRun = 0;
    }

    // --- Profile & Stage Helpers ---

    public void LoadProfile()
    {
        try
        {
            if (File.Exists(ProfilePath))
            {
                string json = File.ReadAllText(ProfilePath);
                var loaded = JsonUtility.FromJson<PlayerProfileData>(json);
                if (loaded != null) Profile = loaded;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[GameProgressManager] Gagal memuat profil: " + e.Message);
        }

        EnsureProfileDefaults();
        SyncStageUnlocksWithSaves();
    }

    void EnsureProfileDefaults()
    {
        if (string.IsNullOrEmpty(Profile.playerName)) Profile.playerName = "Eko-Pionir";
        if (Profile.stages == null) Profile.stages = new List<StageProgress>();
        while (Profile.stages.Count < StageCount)
        {
            Profile.stages.Add(new StageProgress { unlocked = Profile.stages.Count == 0 });
        }
        Profile.stages[0].unlocked = true;

        if (Profile.achievements == null) Profile.achievements = new List<AchievementState>();
        foreach (var def in Achievements)
        {
            if (GetAchievementState(def.id) == null)
            {
                Profile.achievements.Add(new AchievementState { id = def.id, progress = 0, unlocked = false, unlockedAt = "" });
            }
        }
    }

    public void SaveProfile()
    {
        try
        {
            string dir = Path.GetDirectoryName(ProfilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(ProfilePath, JsonUtility.ToJson(Profile, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[GameProgressManager] Gagal menyimpan profil: " + e.Message);
        }
    }

    public void SetPlayerProfile(string name, int avatarIndex)
    {
        Profile.playerName = string.IsNullOrWhiteSpace(name) ? "Eko-Pionir" : name.Trim();
        Profile.avatarIndex = Mathf.Clamp(avatarIndex, 0, 3);
        SaveProfile();
        OnProgressUpdated?.Invoke();
    }

    public int GetTotalStars()
    {
        int total = 0;
        for (int i = 0; i < Profile.stages.Count; i++)
            total += Mathf.Clamp(Profile.stages[i].bestStars, 0, 3);
        return total;
    }

    public int GetPlayerLevel()
    {
        int xp = GetTotalStars() * 30 + GetUnlockedAchievementCount() * 40 + Profile.totalBuildsCompleted * 5;
        return 1 + (xp / 100);
    }

    public string GetPlayerRankTitle()
    {
        int lv = GetPlayerLevel();
        if (lv >= 8) return GameSettings.Tr("Pahlawan SDG 7", "SDG 7 Hero");
        if (lv >= 5) return GameSettings.Tr("Arsitek Energi Bersih", "Clean Energy Architect");
        if (lv >= 3) return GameSettings.Tr("Insinyur Hijau", "Green Engineer");
        return GameSettings.Tr("Relawan Surya", "Solar Volunteer");
    }

    public int GetUnlockedAchievementCount()
    {
        int count = 0;
        foreach (var a in Profile.achievements)
            if (a.unlocked) count++;
        return count;
    }

    public AchievementState GetAchievementState(string id)
    {
        if (Profile.achievements == null) return null;
        for (int i = 0; i < Profile.achievements.Count; i++)
            if (Profile.achievements[i].id == id) return Profile.achievements[i];
        return null;
    }

    // --- Stage & Difficulty Modifiers ---

    public StageDef CurrentStage => Stages[Mathf.Clamp(ActiveStageIndex, 0, Stages.Length - 1)];

    public int GetHighestUnlockedStageIndex()
    {
        int highest = 0;
        for (int i = 0; i < Profile.stages.Count; i++)
        {
            if (Profile.stages[i].unlocked) highest = i;
        }
        return highest;
    }

    /// <summary>
    /// Menyelaraskan keterbukaan akses level dengan save point yang ada.
    /// Jika tidak ada save (atau semua save dihapus), level kembali ke Level 1 saja.
    /// </summary>
    public void SyncStageUnlocksWithSaves(SaveSlotData specificSlot = null)
    {
        int maxUnlocked = 0;
        bool anySave = false;

        if (specificSlot != null && specificSlot.exists)
        {
            anySave = true;
            maxUnlocked = Mathf.Max(specificSlot.stageIndex, specificSlot.highestUnlockedStage);
        }
        else
        {
            for (int i = 0; i < TotalSlots; i++)
            {
                var d = ReadSaveSlot(i);
                if (d == null || !d.exists) continue;
                anySave = true;
                int slotMax = Mathf.Max(d.stageIndex, d.highestUnlockedStage);
                if (slotMax > maxUnlocked) maxUnlocked = slotMax;
            }
        }

        maxUnlocked = Mathf.Clamp(maxUnlocked, 0, StageCount - 1);

        for (int i = 0; i < Profile.stages.Count; i++)
        {
            if (!anySave)
            {
                Profile.stages[i].unlocked = (i == 0);
                Profile.stages[i].completed = false;
                Profile.stages[i].bestStars = 0;
                Profile.stages[i].bestTimeSeconds = 0f;
            }
            else
            {
                Profile.stages[i].unlocked = (i <= maxUnlocked);
                if (i > maxUnlocked)
                {
                    Profile.stages[i].completed = false;
                    Profile.stages[i].bestStars = 0;
                    Profile.stages[i].bestTimeSeconds = 0f;
                }
            }
        }
        SaveProfile();
    }

    public bool IsStageUnlocked(int index)
    {
        if (index == 0) return true;
        if (!HasAnySave()) return false;
        return index > 0 && index < Profile.stages.Count && Profile.stages[index].unlocked;
    }

    public int GetInitialCoinsForRun()
    {
        if (GameSettings.DemoMode) return Stages[0].baseStartCoins;
        float diffMult = ActiveDifficulty == 0 ? 1.35f : (ActiveDifficulty == 2 ? 0.80f : 1.0f);
        return Mathf.RoundToInt(CurrentStage.baseStartCoins * diffMult);
    }

    public float GetCostMultiplierForRun()
    {
        if (GameSettings.DemoMode) return 1f;
        float diffMult = ActiveDifficulty == 0 ? 0.85f : (ActiveDifficulty == 2 ? 1.15f : 1.0f);
        return CurrentStage.costMultiplier * diffMult;
    }

    public float GetIncomeMultiplierForType(EnergyType type)
    {
        if (GameSettings.DemoMode) return 1f;
        float stageMult = CurrentStage.incomeMultiplier;
        switch (type)
        {
            case EnergyType.Solar:
                return stageMult * (1f + 0.15f * CurrentUpgrades[0]);
            case EnergyType.Wind:
                return stageMult * (1f + 0.15f * CurrentUpgrades[1]);
            default:
                return stageMult * (1f + 0.15f * CurrentUpgrades[2]);
        }
    }

    public int GetCollectorBonusCapacity() => CurrentUpgrades[2] * 250;
    public float GetMoveSpeedMultiplier() => 1f + 0.12f * CurrentUpgrades[3];
    public float GetJumpMultiplier() => 1f + 0.08f * CurrentUpgrades[3];

    public int GetUpgradeLevel(int id) => (id >= 0 && id < CurrentUpgrades.Length) ? CurrentUpgrades[id] : 0;

    public int GetUpgradeNextCost(int id)
    {
        if (id < 0 || id >= Upgrades.Length) return -1;
        int lv = CurrentUpgrades[id];
        if (lv >= Upgrades[id].costs.Length) return -1;
        return Upgrades[id].costs[lv];
    }

    public bool TryBuyUpgrade(int id)
    {
        if (id < 0 || id >= Upgrades.Length || TycoonManager.Instance == null) return false;
        int lv = CurrentUpgrades[id];
        if (lv >= Upgrades[id].costs.Length) return false;
        int cost = Upgrades[id].costs[lv];
        if (!TycoonManager.Instance.TrySpendCoins(cost)) return false;

        CurrentUpgrades[id] = lv + 1;
        TycoonManager.Instance.NotifyUpgradesChanged();

        var collector = FindObjectOfType<EnergyCollectorPad>();
        if (collector != null)
            collector.ApplyCapacityBonus(GetCollectorBonusCapacity());

        OnProgressUpdated?.Invoke();
        return true;
    }

    // --- New Game / Save / Load Flow ---

    public void StartNewGame(int stageIndex, int difficulty, int saveSlot)
    {
        GameSaveManager.Instance?.UseManagedRun();
        ActiveStageIndex = Mathf.Clamp(stageIndex, 0, Stages.Length - 1);
        ActiveDifficulty = Mathf.Clamp(difficulty, 0, 2);
        ActiveSaveSlot = Mathf.Clamp(saveSlot, 1, TotalSlots - 1);
        GameSettings.Difficulty = ActiveDifficulty;
        CurrentUpgrades = new int[UpgradeCount];
        pendingLoadData = null;

        if (FeatureUIManager.Instance != null)
            FeatureUIManager.Instance.RunWithLoadingScreen(() => ReloadGameplayScene(skipHome: true));
        else
            ReloadGameplayScene(skipHome: true);
    }

    public bool HasAnySave() => GetMostRecentSlotIndex() >= 0;

    public int GetMostRecentSlotIndex()
    {
        int bestIdx = -1;
        long bestUnix = -1;
        for (int i = 0; i < TotalSlots; i++)
        {
            var data = ReadSaveSlot(i);
            if (data != null && data.exists && data.savedUnix > bestUnix)
            {
                bestUnix = data.savedUnix;
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    public SaveSlotData ReadSaveSlot(int slotIndex)
    {
        try
        {
            string path = SlotPath(slotIndex);
            if (!File.Exists(path)) return new SaveSlotData { slotIndex = slotIndex, exists = false };
            var data = JsonUtility.FromJson<SaveSlotData>(File.ReadAllText(path));
            if (data == null) return new SaveSlotData { slotIndex = slotIndex, exists = false };
            return data;
        }
        catch
        {
            return new SaveSlotData { slotIndex = slotIndex, exists = false };
        }
    }

    public bool SaveToSlot(int slotIndex, string customLabel = null)
    {
        var tm = TycoonManager.Instance;
        if (tm == null) return false;

        if (!Directory.Exists(SavesDir)) Directory.CreateDirectory(SavesDir);

        var data = new SaveSlotData
        {
            slotIndex = slotIndex,
            exists = true,
            slotName = !string.IsNullOrEmpty(customLabel)
                ? customLabel
                : (slotIndex == 0 ? "Auto-Save" : $"Slot {slotIndex} · {CurrentStage.Title}"),
            savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            savedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            stageIndex = ActiveStageIndex,
            highestUnlockedStage = Mathf.Max(ActiveStageIndex, GetHighestUnlockedStageIndex()),
            difficulty = ActiveDifficulty,
            playTimeSeconds = tm.ElapsedSeconds,
            ecoCoins = tm.ecoCoins,
            cleanEnergyPercent = tm.cleanEnergyPercent,
            completedBuilds = tm.completedBuilds,
            playerLevel = PlayerProgressionManager.Instance?.Level ?? 1,
            playerXP = PlayerProgressionManager.Instance?.CurrentXP ?? 0,
            co2AvoidedKg = ImpactAndAchievementsManager.Instance?.CO2AvoidedKg ?? 0f,
            upgradeLevels = (int[])CurrentUpgrades.Clone()
        };

        var collector = FindObjectOfType<EnergyCollectorPad>();
        if (collector != null)
            data.collectorStoredCoins = collector.StoredCoins;

        var player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            data.playerPosition = player.transform.position;
            data.playerYaw = player.CameraYaw;
        }

        foreach (var pad in FindObjectsOfType<TycoonBuyPad>(true))
        {
            if (!pad.IsPurchased) continue;
            string padName = pad.gameObject.name;
            data.purchasedPadNames.Add(padName);
            if (pad.CompletedOutput != pad.incomeBonus)
                data.assemblyPads.Add(new AssemblyPadData
                {
                    padName = padName,
                    pending = !pad.CompletedOutput.HasValue,
                    output = pad.CompletedOutput.GetValueOrDefault()
                });
        }

        // Save remaining orbs by storing which orb names were already collected
        var presentOrbs = new HashSet<string>();
        foreach (var orb in FindObjectsOfType<EnergyOrbPickup>())
        {
            if (orb != null) presentOrbs.Add(orb.gameObject.name);
        }
        for (int i = 1; i <= 6; i++)
        {
            string orbName = $"EnergyOrb_{i}";
            if (!presentOrbs.Contains(orbName))
                data.collectedOrbNames.Add(orbName);
        }

        File.WriteAllText(SlotPath(slotIndex), JsonUtility.ToJson(data, true));
        if (slotIndex > 0) ActiveSaveSlot = slotIndex;
        OnProgressUpdated?.Invoke();
        return true;
    }

    public bool LoadFromSlot(int slotIndex)
    {
        var data = ReadSaveSlot(slotIndex);
        if (data == null || !data.exists) return false;

        GameSaveManager.Instance?.UseManagedRun();
        pendingLoadData = data;
        ActiveStageIndex = Mathf.Clamp(data.stageIndex, 0, Stages.Length - 1);
        ActiveDifficulty = Mathf.Clamp(data.difficulty, 0, 2);
        GameSettings.Difficulty = ActiveDifficulty;
        if (slotIndex > 0) ActiveSaveSlot = slotIndex;
        SyncStageUnlocksWithSaves(data);
        CurrentUpgrades = new int[UpgradeCount];
        if (data.upgradeLevels != null)
            Array.Copy(data.upgradeLevels, CurrentUpgrades, Mathf.Min(UpgradeCount, data.upgradeLevels.Length));

        if (FeatureUIManager.Instance != null)
            FeatureUIManager.Instance.RunWithLoadingScreen(() => ReloadGameplayScene(skipHome: true));
        else
            ReloadGameplayScene(skipHome: true);
        return true;
    }

    public void DeleteSlot(int slotIndex)
    {
        string path = SlotPath(slotIndex);
        if (File.Exists(path)) File.Delete(path);
        SyncStageUnlocksWithSaves();
        OnProgressUpdated?.Invoke();
    }

    /// <summary>
    /// Membersihkan seluruh status run (slot save, file JSON legacy, upgrade sementara, quest & mitigasi run)
    /// sebelum reload pulau baru pada Rebirth, sambil tetap mempertahankan meta Prestige, Level, & Profil.
    /// </summary>
    public void PrepareForRebirthRun()
    {
        for (int i = 0; i < TotalSlots; i++)
        {
            string path = SlotPath(i);
            if (File.Exists(path)) File.Delete(path);
        }

        try
        {
            if (File.Exists(GameSaveManager.SavePath))
                File.Delete(GameSaveManager.SavePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[GameProgressManager] Gagal menghapus legacy save saat Rebirth: " + e.Message);
        }

        GameSaveManager.Instance?.UseManagedRun();
        PakKadesNPC.ResetAllPrefs();
        ExtendedDisasterManager.ResetAllPrefs();

        pendingLoadData = null;
        ActiveStageIndex = 0;
        windBuiltInRun = false;
        hydroBuiltInRun = false;
        orbsCollectedInRun = 0;
        CurrentUpgrades = new int[UpgradeCount];

        SyncStageUnlocksWithSaves();
        OnProgressUpdated?.Invoke();
    }

    public void ClearAllProgressData()
    {
        for (int i = 0; i < TotalSlots; i++)
            DeleteSlot(i);

        try
        {
            if (File.Exists(GameSaveManager.SavePath))
                File.Delete(GameSaveManager.SavePath);
            if (File.Exists(ProfilePath))
                File.Delete(ProfilePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[GameProgressManager] Gagal menghapus file save: " + e.Message);
        }

        ImpactAndAchievementsManager.ResetAllPrefs();
        PrestigeManager.ResetAllPrefs();
        ExtendedDisasterManager.ResetAllPrefs();
        PakKadesNPC.ResetAllPrefs();
        TechTreeManager.Instance?.ResetProgress();

        pendingLoadData = null;
        ActiveStageIndex = 0;
        ActiveSaveSlot = 1;
        windBuiltInRun = false;
        hydroBuiltInRun = false;
        orbsCollectedInRun = 0;

        Profile = new PlayerProfileData();
        EnsureProfileDefaults();
        SyncStageUnlocksWithSaves();
        SaveProfile();
        CurrentUpgrades = new int[UpgradeCount];
        OnProgressUpdated?.Invoke();
    }

    public void QuickSave()
    {
        if (HomeScreenManager.IsAtHome || TycoonManager.Instance == null) return;
        int targetSlot = ActiveSaveSlot > 0 ? ActiveSaveSlot : 1;
        if (SaveToSlot(targetSlot))
            OnQuickToast?.Invoke(GameSettings.Tr($"Quick-Save tersimpan ke Slot {targetSlot}!", $"Quick-Saved to Slot {targetSlot}!"));
    }

    public void QuickLoad()
    {
        int targetSlot = ActiveSaveSlot > 0 ? ActiveSaveSlot : GetMostRecentSlotIndex();
        if (targetSlot < 0)
        {
            OnQuickToast?.Invoke(GameSettings.Tr("Belum ada data save untuk dimuat.", "No save data available to load."));
            return;
        }
        LoadFromSlot(targetSlot);
    }

    public bool HasPendingLoad => pendingLoadData != null;

    public SaveSlotData ConsumePendingLoad()
    {
        var d = pendingLoadData;
        pendingLoadData = null;
        return d;
    }

    void ReloadGameplayScene(bool skipHome)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (skipHome) HomeScreenManager.SkipHomeOnNextLoad();
        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex >= 0) SceneManager.LoadScene(active.buildIndex);
        else SceneManager.LoadScene(active.name);
    }

    // --- Gameplay Hooks for Stats & Achievements ---

    public void RecordCoinsEarned(int amount, int currentWallet)
    {
        if (amount > 0)
        {
            Profile.totalCoinsEarned += amount;
            SetAchievementProgress("coin_collector", Profile.totalCoinsEarned);
        }
        if (currentWallet >= 1000)
            SetAchievementProgress("eco_tycoon", 1);
        OnProgressUpdated?.Invoke();
    }

    public void RecordOrbCollected()
    {
        Profile.totalOrbsCollected++;
        orbsCollectedInRun++;
        SetAchievementProgress("orb_hunter", Mathf.Max(orbsCollectedInRun, Profile.totalOrbsCollected));
        SaveProfile();
        OnProgressUpdated?.Invoke();
    }

    public void RecordBuildCompleted(EnergyType type, int completedBuilds)
    {
        Profile.totalBuildsCompleted++;
        SetAchievementProgress("first_build", 1);

        if (type == EnergyType.Wind) windBuiltInRun = true;
        if (type == EnergyType.Hydro) hydroBuiltInRun = true;
        int wh = (windBuiltInRun ? 1 : 0) + (hydroBuiltInRun ? 1 : 0);
        SetAchievementProgress("wind_hydro", wh);

        if (GameSettings.AutoSave && !HomeScreenManager.IsAtHome)
        {
            SaveToSlot(0, $"Auto-Save · {CurrentStage.Title}");
        }
        SaveProfile();
        OnProgressUpdated?.Invoke();
    }

    public int RecordVictory(float elapsedSeconds)
    {
        Profile.totalTransitionsCompleted++;
        if (Profile.fastestClearSeconds <= 0f || elapsedSeconds < Profile.fastestClearSeconds)
            Profile.fastestClearSeconds = elapsedSeconds;

        var def = CurrentStage;
        // Mode Penuh membutuhkan waktu perakitan 5 pembangkit yang lebih panjang dibanding Mode Demo
        float timeScale = GameSettings.DemoMode ? 1f : 3.0f;
        float threeStarLimit = def.threeStarSeconds * timeScale;
        float twoStarLimit = def.twoStarSeconds * timeScale;
        int stars = elapsedSeconds <= threeStarLimit ? 3 : (elapsedSeconds <= twoStarLimit ? 2 : 1);

        var sp = Profile.stages[ActiveStageIndex];
        sp.completed = true;
        sp.bestStars = Mathf.Max(sp.bestStars, stars);
        if (sp.bestTimeSeconds <= 0f || elapsedSeconds < sp.bestTimeSeconds)
            sp.bestTimeSeconds = elapsedSeconds;

        // Syarat membuka level & jembatan berikutnya: level ini selesai dengan minimal 2 bintang!
        if (ActiveStageIndex + 1 < Profile.stages.Count && sp.bestStars >= 2)
            Profile.stages[ActiveStageIndex + 1].unlocked = true;

        SetAchievementProgress("clean_village", 1);
        if (elapsedSeconds > 0f && elapsedSeconds <= 180f)
            SetAchievementProgress("speed_runner", 1);

        SaveProfile();
        if (!HomeScreenManager.IsAtHome)
            SaveToSlot(0, $"Auto-Save · {CurrentStage.Title}");
        OnProgressUpdated?.Invoke();
        return stars;
    }

    void SetAchievementProgress(string id, int newValue)
    {
        var def = Array.Find(Achievements, a => a.id == id);
        var state = GetAchievementState(id);
        if (def == null || state == null) return;

        state.progress = Mathf.Max(state.progress, Mathf.Clamp(newValue, 0, def.target));
        if (!state.unlocked && state.progress >= def.target)
        {
            state.unlocked = true;
            state.unlockedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            SaveProfile();
            OnAchievementUnlocked?.Invoke(def);
        }
    }
}
