using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Definisi statis satu node teknologi pada Pohon Teknologi Energi Bersih.
/// </summary>
[Serializable]
public sealed class TechNodeDefinition
{
    public string id;
    public string displayName;
    public MaturityTier maturityTier;
    public int requiredLevel;
    public int researchPointCost;
    public int requiredZoneId;
    public bool requiresEndgame;
    public string zoneLabel;
    public bool isNonRenewableClean;
    public int baseCoinCost;
    public string dec2026Note;
    public bool unlockedByDefault;

    public string GetMaturityLabel()
    {
        switch (maturityTier)
        {
            case MaturityTier.Komersial:
                return "Komersial";
            case MaturityTier.Pilot:
                return "Pilot";
            default:
                return "Riset — Belum komersial";
        }
    }
}

/// <summary>
/// Pengelola Pohon Teknologi (12 node), dompet Research Points (RP), validasi pembukaan node,
/// dan kurva belajar "Danai Riset" (hingga 3 tingkat pendanaan per node).
/// </summary>
[DefaultExecutionOrder(-90)]
public class TechTreeManager : MonoBehaviour
{
    public static TechTreeManager Instance { get; private set; }

    public const int MaxFundingTier = 3;
    public const float CostReductionPerTier = 0.08f; // -8% per tingkat, maks -24%
    public const float RiskReductionPerTier = 0.10f; // -10% per tingkat, maks -30%

    private const string PrefRpKey = "ebq_tech_rp";
    private const string PrefUnlockPrefix = "ebq_tech_unlock_";
    private const string PrefFundPrefix = "ebq_tech_fund_";

    public int ResearchPoints { get; private set; }

    public event Action OnTechTreeChanged;

    private readonly List<TechNodeDefinition> nodes = new List<TechNodeDefinition>();
    private readonly Dictionary<string, TechNodeDefinition> nodeMap = new Dictionary<string, TechNodeDefinition>(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> unlockedMap = new Dictionary<string, bool>(StringComparer.Ordinal);
    private readonly Dictionary<string, int> fundingTierMap = new Dictionary<string, int>(StringComparer.Ordinal);
    private PrestigeManager boundPrestige;

    public IReadOnlyList<TechNodeDefinition> AllNodes => nodes;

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

    /// <summary>
    /// Memastikan TechTreeManager tersedia pada GameManager atau objek manajer aktif.
    /// </summary>
    public static TechTreeManager EnsureExists()
    {
        if (Instance != null) return Instance;

        TechTreeManager existing = FindObjectOfType<TechTreeManager>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject host = null;
        if (TycoonManager.Instance != null)
            host = TycoonManager.Instance.gameObject;
        else
            host = GameObject.Find("GameManager");

        if (host == null)
            host = new GameObject("TechTreeManager");

        Instance = host.AddComponent<TechTreeManager>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        BuildCatalog();
        LoadStateFromPrefs();
        EnergyQuizUI.OnQuizResearchPointsAwarded += HandleExternalResearchPoints;
        BindPrestigeBridge();
    }

    void Update()
    {
        if (boundPrestige == null && PrestigeManager.Instance != null)
            BindPrestigeBridge();
    }

    void BindPrestigeBridge()
    {
        if (PrestigeManager.Instance == null || boundPrestige == PrestigeManager.Instance) return;
        if (boundPrestige != null)
            boundPrestige.OnResearchPointsEarned -= HandleExternalResearchPoints;
        boundPrestige = PrestigeManager.Instance;
        boundPrestige.OnResearchPointsEarned += HandleExternalResearchPoints;
    }

    void HandleExternalResearchPoints(int amount)
    {
        AddResearchPoints(amount);
    }

    void OnDestroy()
    {
        EnergyQuizUI.OnQuizResearchPointsAwarded -= HandleExternalResearchPoints;
        if (boundPrestige != null)
        {
            boundPrestige.OnResearchPointsEarned -= HandleExternalResearchPoints;
            boundPrestige = null;
        }
        if (Instance == this) Instance = null;
    }

    void BuildCatalog()
    {
        nodes.Clear();
        nodeMap.Clear();

        // Komersial (4)
        AddNode(new TechNodeDefinition
        {
            id = "plts_silikon",
            displayName = "PLTS Silikon",
            maturityTier = MaturityTier.Komersial,
            requiredLevel = 1,
            researchPointCost = 0,
            requiredZoneId = 1,
            requiresEndgame = false,
            zoneLabel = "Zona 1 (Desa Pusat)",
            isNonRenewableClean = false,
            baseCoinCost = 100,
            unlockedByDefault = true,
            dec2026Note = "Efisiensi modul silikon komersial 22-24%, umur pakai 25+ tahun, biaya/kWh sangat kompetitif."
        });

        AddNode(new TechNodeDefinition
        {
            id = "pltb_angin",
            displayName = "PLTB Turbin Angin",
            maturityTier = MaturityTier.Komersial,
            requiredLevel = 1,
            researchPointCost = 0,
            requiredZoneId = 1,
            requiresEndgame = false,
            zoneLabel = "Zona 1–5 (Dasar)",
            isNonRenewableClean = false,
            baseCoinCost = 140,
            unlockedByDefault = true,
            dec2026Note = "Teknologi angin darat & lepas pantai matang; beroperasi komersial di PLTB Sidrap & Jeneponto."
        });

        AddNode(new TechNodeDefinition
        {
            id = "pltmh_mikrohidro",
            displayName = "PLTMH Mikrohidro",
            maturityTier = MaturityTier.Komersial,
            requiredLevel = 1,
            researchPointCost = 0,
            requiredZoneId = 1,
            requiresEndgame = false,
            zoneLabel = "Zona 1, 3–5 (Dasar)",
            isNonRenewableClean = false,
            baseCoinCost = 220,
            unlockedByDefault = true,
            dec2026Note = "Memanfaatkan debit aliran sungai & beda tinggi (head) untuk pasokan listrik desa 24 jam."
        });

        AddNode(new TechNodeDefinition
        {
            id = "pltp_konvensional",
            displayName = "PLTP Konvensional",
            maturityTier = MaturityTier.Komersial,
            requiredLevel = 2,
            researchPointCost = 20,
            requiredZoneId = 2,
            requiresEndgame = false,
            zoneLabel = "Zona 2 (Bukit Angin)",
            isNonRenewableClean = false,
            baseCoinCost = 1050,
            unlockedByDefault = false,
            dec2026Note = "Pembangkit baseload 24/7 (faktor kapasitas >85%); andalan panas bumi Indonesia (Kamojang, Sarulla)."
        });

        // Pilot (5)
        AddNode(new TechNodeDefinition
        {
            id = "perovskite_tandem",
            displayName = "Panel Tandem Perovskite",
            maturityTier = MaturityTier.Pilot,
            requiredLevel = 2,
            researchPointCost = 15,
            requiredZoneId = 2,
            requiresEndgame = false,
            zoneLabel = "Zona 2 & 3",
            isNonRenewableClean = false,
            baseCoinCost = 875,
            unlockedByDefault = false,
            dec2026Note = "Sel tandem perovskite-silikon capai efisiensi lab 35,5% (LONGi, 2026) vs 22-24% silikon tunggal."
        });

        AddNode(new TechNodeDefinition
        {
            id = "awe_skykite",
            displayName = "AWE Layang-Layang Angin",
            maturityTier = MaturityTier.Pilot,
            requiredLevel = 3,
            researchPointCost = 25,
            requiredZoneId = 3,
            requiresEndgame = false,
            zoneLabel = "Zona 3 (Sungai Hulu)",
            isNonRenewableClean = false,
            baseCoinCost = 3160,
            unlockedByDefault = false,
            dec2026Note = "Sayap tertambat mengakses angin ketinggian dengan menara minimal; demo SkySails Mauritius (2021)."
        });

        AddNode(new TechNodeDefinition
        {
            id = "gelombang_laut",
            displayName = "Pembangkit Gelombang Laut",
            maturityTier = MaturityTier.Pilot,
            requiredLevel = 4,
            researchPointCost = 30,
            requiredZoneId = 4,
            requiresEndgame = false,
            zoneLabel = "Zona 4 (Pesisir)",
            isNonRenewableClean = false,
            baseCoinCost = 6595,
            unlockedByDefault = false,
            dec2026Note = "Proyek uji MARMOK-A-5 di BiMEP (2026), PacWave South (Agu 2026), & proyek gelombang Mauritius 2 MW."
        });

        AddNode(new TechNodeDefinition
        {
            id = "osmotik",
            displayName = "Pembangkit Osmotik (Blue Energy)",
            maturityTier = MaturityTier.Pilot,
            requiredLevel = 4,
            researchPointCost = 35,
            requiredZoneId = 4,
            requiresEndgame = false,
            zoneLabel = "Zona 4 (Pesisir)",
            isNonRenewableClean = false,
            baseCoinCost = 7915,
            unlockedByDefault = false,
            dec2026Note = "Daya gradien salinitas air tawar-laut; demo Denmark (2023) & Fukuoka Jepang (Agu 2025, ~880 MWh/thn)."
        });

        AddNode(new TechNodeDefinition
        {
            id = "egs_geothermal",
            displayName = "EGS Panas Bumi Lanjut",
            maturityTier = MaturityTier.Pilot,
            requiredLevel = 5,
            researchPointCost = 45,
            requiredZoneId = 5,
            requiresEndgame = false,
            zoneLabel = "Zona 5 (Kawah Vulkanik)",
            isNonRenewableClean = false,
            baseCoinCost = 28560,
            unlockedByDefault = false,
            dec2026Note = "Rekahan batuan panas kering; Fervo Energy Cape Station Utah (Sept 2026) mulai fase awal 100 MW."
        });

        // Riset — Belum komersial (3)
        AddNode(new TechNodeDefinition
        {
            id = "otec",
            displayName = "OTEC (Energi Panas Laut)",
            maturityTier = MaturityTier.Riset,
            requiredLevel = 4,
            researchPointCost = 40,
            requiredZoneId = 4,
            requiresEndgame = false,
            zoneLabel = "Zona 4 (Pesisir)",
            isNonRenewableClean = false,
            baseCoinCost = 9500,
            unlockedByDefault = false,
            dec2026Note = "Memanfaatkan beda suhu laut tropis (>=20 C); potensi Indonesia ~57 GW & inisiatif 5 MW Bali Utara (2026)."
        });

        AddNode(new TechNodeDefinition
        {
            id = "sbsp_orbital",
            displayName = "SBSP (Surya Berbasis Ruang Angkasa)",
            maturityTier = MaturityTier.Riset,
            requiredLevel = 5,
            researchPointCost = 50,
            requiredZoneId = 5,
            requiresEndgame = false,
            zoneLabel = "Zona 5 (Kawah Vulkanik)",
            isNonRenewableClean = false,
            baseCoinCost = 19835,
            unlockedByDefault = false,
            dec2026Note = "Uji transmisi daya nirkabel Caltech MAPLE & China (efisiensi 20,8% pada 100 m); masih tahap riset."
        });

        AddNode(new TechNodeDefinition
        {
            id = "fusi_smr",
            displayName = "Fusi Nuklir / SMR",
            maturityTier = MaturityTier.Riset,
            requiredLevel = 5,
            researchPointCost = 60,
            requiredZoneId = 5,
            requiresEndgame = false,
            zoneLabel = "Zona 5 (Kawah Vulkanik)",
            isNonRenewableClean = true,
            baseCoinCost = 23800,
            unlockedByDefault = false,
            dec2026Note = "Helion targetkan demo fusi 2028; SMR Linglong One menuju operasi akhir 2026. Bahan bakar terbatas."
        });
    }

    void AddNode(TechNodeDefinition node)
    {
        nodes.Add(node);
        nodeMap[node.id] = node;
    }

    void LoadStateFromPrefs()
    {
        ResearchPoints = Mathf.Max(0, PlayerPrefs.GetInt(PrefRpKey, 0));
        unlockedMap.Clear();
        fundingTierMap.Clear();

        for (int i = 0; i < nodes.Count; i++)
        {
            TechNodeDefinition node = nodes[i];
            int defaultUnlock = node.unlockedByDefault ? 1 : 0;
            bool unlocked = PlayerPrefs.GetInt(PrefUnlockPrefix + node.id, defaultUnlock) == 1;
            int tier = Mathf.Clamp(PlayerPrefs.GetInt(PrefFundPrefix + node.id, 0), 0, MaxFundingTier);
            unlockedMap[node.id] = unlocked;
            fundingTierMap[node.id] = unlocked ? tier : 0;
        }
    }

    public TechNodeDefinition GetNode(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return null;
        return nodeMap.TryGetValue(nodeId, out TechNodeDefinition def) ? def : null;
    }

    public bool IsUnlocked(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return false;
        return unlockedMap.TryGetValue(nodeId, out bool unlocked) && unlocked;
    }

    public int GetFundingTier(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return 0;
        return fundingTierMap.TryGetValue(nodeId, out int tier) ? Mathf.Clamp(tier, 0, MaxFundingTier) : 0;
    }

    /// <summary>
    /// Pengali biaya pembangunan akibat kurva belajar Danai Riset (-8% per tingkat, maks -24%).
    /// </summary>
    public float GetCostMultiplier(string nodeId)
    {
        int tier = GetFundingTier(nodeId);
        return Mathf.Clamp(1f - CostReductionPerTier * tier, 1f - CostReductionPerTier * MaxFundingTier, 1f);
    }

    /// <summary>
    /// Pengali risiko kerusakan akibat bencana (-10% per tingkat, maks -30%).
    /// </summary>
    public float GetBreakdownRiskMultiplier(string nodeId)
    {
        int tier = GetFundingTier(nodeId);
        return Mathf.Clamp(1f - RiskReductionPerTier * tier, 1f - RiskReductionPerTier * MaxFundingTier, 1f);
    }

    public int GetDiscountedCoinCost(string nodeId, int baseCoinCost)
    {
        return Mathf.Max(1, Mathf.RoundToInt(baseCoinCost * GetCostMultiplier(nodeId)));
    }

    /// <summary>
    /// Menambahkan Research Points (misalnya dari Kuis, Perakitan, atau Rebirth) dan menyimpannya.
    /// </summary>
    public void AddResearchPoints(int amount)
    {
        if (amount <= 0) return;
        ResearchPoints += amount;
        PlayerPrefs.SetInt(PrefRpKey, ResearchPoints);
        PlayerPrefs.Save();
        OnTechTreeChanged?.Invoke();
    }

    /// <summary>
    /// Mengurangi Research Points bila saldo mencukupi.
    /// </summary>
    public bool TrySpendResearchPoints(int amount)
    {
        if (amount < 0) return false;
        if (amount == 0) return true;
        if (ResearchPoints < amount) return false;

        ResearchPoints -= amount;
        PlayerPrefs.SetInt(PrefRpKey, ResearchPoints);
        PlayerPrefs.Save();
        OnTechTreeChanged?.Invoke();
        return true;
    }

    public bool IsZoneRequirementMet(TechNodeDefinition node, out string failReason)
    {
        if (node == null)
        {
            failReason = "Node tidak valid.";
            return false;
        }

        if (node.requiresEndgame)
        {
            bool zone5Unlocked = ZoneManager.Instance != null && ZoneManager.Instance.IsUnlocked(5);
            bool islandCleanComplete = TycoonManager.Instance != null
                && (TycoonManager.Instance.IsCompleted || TycoonManager.Instance.cleanEnergyPercent >= 100f);
            if (!zone5Unlocked || !islandCleanComplete)
            {
                failReason = "Butuh Endgame (Zona 5 terbuka & 100% energi bersih)";
                return false;
            }
            failReason = "";
            return true;
        }

        if (node.requiredZoneId <= 1)
        {
            failReason = "";
            return true;
        }

        bool zoneUnlocked = (ZoneManager.Instance != null && ZoneManager.Instance.IsUnlocked(node.requiredZoneId))
            || (GameProgressManager.Instance != null &&
                (GameProgressManager.Instance.IsStageUnlocked(node.requiredZoneId - 1)
                 || GameProgressManager.Instance.ActiveStageIndex >= node.requiredZoneId - 1));
        if (!zoneUnlocked)
        {
            failReason = $"Butuh {node.zoneLabel} terbuka";
            return false;
        }

        failReason = "";
        return true;
    }

    public bool CanUnlockNode(string id, out string failReason)
    {
        TechNodeDefinition node = GetNode(id);
        if (node == null)
        {
            failReason = "Node teknologi tidak ditemukan.";
            return false;
        }

        if (IsUnlocked(id))
        {
            failReason = "Node sudah terbuka.";
            return false;
        }

        int currentLevel = PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;
        if (currentLevel < node.requiredLevel)
        {
            failReason = $"Butuh Level {node.requiredLevel} (saat ini Lv {currentLevel}).";
            return false;
        }

        if (!IsZoneRequirementMet(node, out string zoneFail))
        {
            failReason = zoneFail + ".";
            return false;
        }

        if (ResearchPoints < node.researchPointCost)
        {
            failReason = $"Butuh {node.researchPointCost} RP (saat ini {ResearchPoints} RP).";
            return false;
        }

        failReason = "";
        return true;
    }

    /// <summary>
    /// Membuka node teknologi jika Level, Progres Zona, dan Research Points terpenuhi.
    /// Tidak akan pernah membuka node jika syarat belum terpenuhi.
    /// </summary>
    public bool TryUnlockNode(string id)
    {
        if (!CanUnlockNode(id, out _)) return false;

        TechNodeDefinition node = GetNode(id);
        if (node.researchPointCost > 0)
        {
            ResearchPoints -= node.researchPointCost;
            PlayerPrefs.SetInt(PrefRpKey, ResearchPoints);
        }

        unlockedMap[node.id] = true;
        PlayerPrefs.SetInt(PrefUnlockPrefix + node.id, 1);
        PlayerPrefs.Save();

        OnTechTreeChanged?.Invoke();
        return true;
    }

    public void GetNextFundingCost(string id, out int coinCost, out int rpCost)
    {
        TechNodeDefinition node = GetNode(id);
        int nextTier = Mathf.Clamp(GetFundingTier(id) + 1, 1, MaxFundingTier);
        if (node == null)
        {
            coinCost = 100 * nextTier;
            rpCost = 5 * nextTier;
            return;
        }

        switch (node.maturityTier)
        {
            case MaturityTier.Komersial:
                coinCost = 60 + (nextTier - 1) * 45;
                rpCost = 3 + (nextTier - 1) * 3;
                break;
            case MaturityTier.Pilot:
                coinCost = 90 + (nextTier - 1) * 55;
                rpCost = 5 + (nextTier - 1) * 4;
                break;
            default:
                coinCost = 120 + (nextTier - 1) * 65;
                rpCost = 8 + (nextTier - 1) * 5;
                break;
        }
    }

    public bool CanFundResearch(string id, out int coinCost, out int rpCost, out string failReason)
    {
        TechNodeDefinition node = GetNode(id);
        if (node == null)
        {
            coinCost = 0;
            rpCost = 0;
            failReason = "Node tidak ditemukan.";
            return false;
        }

        if (!IsUnlocked(id))
        {
            coinCost = 0;
            rpCost = 0;
            failReason = "Buka node terlebih dahulu sebelum mendanai riset.";
            return false;
        }

        int currentTier = GetFundingTier(id);
        if (currentTier >= MaxFundingTier)
        {
            coinCost = 0;
            rpCost = 0;
            failReason = "Pendanaan riset sudah mencapai tingkat maksimal (3/3).";
            return false;
        }

        GetNextFundingCost(id, out coinCost, out rpCost);

        int currentCoins = TycoonManager.Instance != null ? TycoonManager.Instance.ecoCoins : 0;
        if (currentCoins < coinCost)
        {
            failReason = $"Butuh {coinCost} EcoCoin (kurang {coinCost - currentCoins}).";
            return false;
        }

        if (ResearchPoints < rpCost)
        {
            failReason = $"Butuh {rpCost} RP (saat ini {ResearchPoints} RP).";
            return false;
        }

        failReason = "";
        return true;
    }

    /// <summary>
    /// Mendanai riset satu tingkat (maks 3 tingkat) untuk memangkas biaya bangun (-8%/tingkat)
    /// dan risiko kerusakan bencana (-10%/tingkat). Tidak pernah mengubah maturity tier node.
    /// </summary>
    public bool TryFundResearch(string id)
    {
        if (!CanFundResearch(id, out int coinCost, out int rpCost, out _))
            return false;

        if (TycoonManager.Instance == null || !TycoonManager.Instance.TrySpendCoins(coinCost))
            return false;

        ResearchPoints -= rpCost;
        int nextTier = Mathf.Clamp(GetFundingTier(id) + 1, 1, MaxFundingTier);
        fundingTierMap[id] = nextTier;

        PlayerPrefs.SetInt(PrefRpKey, ResearchPoints);
        PlayerPrefs.SetInt(PrefFundPrefix + id, nextTier);
        PlayerPrefs.Save();

        OnTechTreeChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Menghapus progres Pohon Teknologi yang tersimpan di PlayerPrefs (untuk reset sesi/uji coba).
    /// </summary>
    public void ResetProgress()
    {
        PlayerPrefs.DeleteKey(PrefRpKey);
        for (int i = 0; i < nodes.Count; i++)
        {
            string id = nodes[i].id;
            PlayerPrefs.DeleteKey(PrefUnlockPrefix + id);
            PlayerPrefs.DeleteKey(PrefFundPrefix + id);
        }
        PlayerPrefs.Save();
        LoadStateFromPrefs();
        OnTechTreeChanged?.Invoke();
    }
}
