using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Simpan/muat progres ke JSON. F5 = simpan cepat. Auto-save saat build selesai & keluar game.
/// </summary>
public class GameSaveManager : MonoBehaviour
{
    public static GameSaveManager Instance { get; private set; }

    public const int MaxOfflineBonus = 150;
    public static string SavePath => Path.Combine(Application.persistentDataPath, "energi_bersih_save.json");

    /// <summary>Santai / Normal / Tantangan. Disimpan di PlayerPrefs, dipakai UI lain bila perlu.</summary>
    public static string DifficultyMode
    {
        get => PlayerPrefs.GetString("difficulty_mode", "Normal");
        set => PlayerPrefs.SetString("difficulty_mode", value == "Santai" || value == "Tantangan" ? value : "Normal");
    }

    [Serializable]
    class SaveData
    {
        public int ecoCoins;
        public float cleanEnergyPercent;
        public int completedBuilds;
        public int level;
        public int currentXP;
        public float co2AvoidedKg;
        public string difficultyMode;
        public int incomePerTick;
        public long lastSavedUnixUtc;
    }

    TycoonManager hooked;
    int lastBuilds = -1;
    bool loaded;

    internal void UseManagedRun() => loaded = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("GameSaveManager").AddComponent<GameSaveManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (hooked != null) hooked.OnStateChanged -= OnState;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        TycoonManager t = TycoonManager.Instance;
        if (t != hooked)
        {
            if (hooked != null) hooked.OnStateChanged -= OnState;
            hooked = t;
            if (t != null) { t.OnStateChanged += OnState; lastBuilds = t.completedBuilds; }
        }

        // Muat otomatis hanya pada Mode Penuh agar Mode Demo selalu mulai bersih.
        if (!loaded && t != null && !HomeScreenManager.IsAtHome && PlayerProgressionManager.Instance != null)
        {
            loaded = true;
            if (!GameSettings.DemoMode)
                LoadIfExists();
        }

        if (Input.GetKeyDown(KeyCode.F5) && !HomeScreenManager.IsAtHome && !PauseMenu.IsPaused &&
            !FeatureUIManager.IsBlockingGameplay && !FeatureUIManager.IsPhaseOverlayOpen)
            SaveNow(GameProgressManager.Instance == null);
    }

    void OnState()
    {
        if (hooked == null) return;
        if (lastBuilds >= 0 && hooked.completedBuilds > lastBuilds) SaveNow(false);
        lastBuilds = hooked.completedBuilds;
    }

    void OnApplicationQuit()
    {
        if (loaded && !HomeScreenManager.IsAtHome) SaveNow(false);
    }

    public bool SaveNow(bool toast = true)
    {
        TycoonManager t = TycoonManager.Instance;
        PlayerProgressionManager p = PlayerProgressionManager.Instance;
        if (t == null || p == null) return false;
        SaveData d = new SaveData
        {
            ecoCoins = t.ecoCoins,
            cleanEnergyPercent = t.cleanEnergyPercent,
            completedBuilds = t.completedBuilds,
            level = p.Level,
            currentXP = p.CurrentXP,
            co2AvoidedKg = ImpactAndAchievementsManager.Instance != null ? ImpactAndAchievementsManager.Instance.CO2AvoidedKg : 0f,
            difficultyMode = DifficultyMode,
            incomePerTick = t.incomePerTick,
            lastSavedUnixUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(d, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[GameSave] Gagal menyimpan: " + e.Message);
            return false;
        }
        if (toast) t.hudManager?.ShowEducationToast("[SAVE] Progres tersimpan ke JSON.");
        return true;
    }

    /// <summary>
    /// Pulihkan koin, XP/level, CO2, kesulitan + bonus offline (hanya Mode Penuh, maks 150 koin).
    /// Catatan: bangunan/persen bersih berbasis objek scene sehingga tidak ditimpa otomatis.
    /// </summary>
    public bool LoadIfExists()
    {
        TycoonManager t = TycoonManager.Instance;
        PlayerProgressionManager p = PlayerProgressionManager.Instance;
        if (t == null || p == null || !File.Exists(SavePath)) return false;
        SaveData d;
        try { d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath)); }
        catch (Exception e) { Debug.LogWarning("[GameSave] Gagal memuat: " + e.Message); return false; }
        if (d == null) return false;

        t.ecoCoins = Mathf.Max(0, d.ecoCoins);
        t.TrySpendCoins(0); // memicu OnStateChanged

        if (p.Level == 1 && p.CurrentXP == 0)
        {
            int total = d.currentXP;
            for (int l = 1; l < d.level; l++) total += PlayerProgressionManager.XPToNextLevel(l);
            p.AddXP(total, "Muat Simpanan");
        }
        if (ImpactAndAchievementsManager.Instance != null)
            ImpactAndAchievementsManager.Instance.CO2AvoidedKg = Mathf.Max(0f, d.co2AvoidedKg);
        DifficultyMode = d.difficultyMode;

        if (!GameSettings.DemoMode && d.lastSavedUnixUtc > 0)
        {
            double minutes = (DateTimeOffset.UtcNow.ToUnixTimeSeconds() - d.lastSavedUnixUtc) / 60.0;
            int bonus = Mathf.Clamp((int)(minutes * Mathf.Max(0, d.incomePerTick)), 0, MaxOfflineBonus);
            if (bonus > 0)
            {
                t.AddCoins(bonus);
                t.hudManager?.ShowEducationToast($"[SAVE] Selamat datang kembali! Bonus offline +{bonus} EcoCoin.");
            }
        }
        return true;
    }

    public void ClearSave()
    {
        try { if (File.Exists(SavePath)) File.Delete(SavePath); }
        catch (Exception e) { Debug.LogWarning("[GameSave] Gagal menghapus: " + e.Message); }
    }
}
