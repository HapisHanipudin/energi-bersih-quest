using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dampak lingkungan (CO2 dihindari, rumah teraliri) + 8 lencana. Dibuat otomatis saat runtime.
/// </summary>
public class ImpactAndAchievementsManager : MonoBehaviour
{
    public static ImpactAndAchievementsManager Instance { get; private set; }

    public float CO2AvoidedKg { get; set; }
    public int PoweredHomesCount { get; private set; }
    public int UnlockedCount { get; private set; }

    const int TotalHomes = 24;
    const float ExplorerMeters = 300f;
    const float FastDemoSeconds = 600f;

    static readonly string[] Ids = { "first_build", "clean_50", "clean_100", "level_3", "quiz_master", "survivor_repair", "fast_demo", "explorer" };
    static readonly string[] Names =
    {
        "Pembangun Pertama", "Setengah Bersih (50%)", "Kota 100% Bersih", "Level 3 Tercapai",
        "Master Kuis Energi", "Penyintas & Teknisi", "Misi Kilat (Demo)", "Penjelajah Kota"
    };

    TMP_Text readout;
    TycoonManager subscribedTycoon;
    PlayerProgressionManager subscribedProgress;
    Transform player;
    Vector3 lastPos;
    float walked;
    bool hadBroken;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("ImpactAndAchievementsManager").AddComponent<ImpactAndAchievementsManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        CO2AvoidedKg = PlayerPrefs.GetFloat("impact_co2", 0f);
        BuildReadout();
        RefreshReadout();
    }

    void OnDestroy()
    {
        Unsubscribe();
        if (Instance == this) Instance = null;
    }

    public static bool IsUnlocked(string id) => PlayerPrefs.GetInt("ach_" + id, 0) == 1;

    public static void ResetAllPrefs()
    {
        for (int i = 0; i < Ids.Length; i++)
            PlayerPrefs.DeleteKey("ach_" + Ids[i]);
        PlayerPrefs.DeleteKey("quiz_correct");
        PlayerPrefs.DeleteKey("impact_co2");
        PlayerPrefs.Save();

        if (Instance != null)
        {
            Instance.CO2AvoidedKg = 0f;
            Instance.PoweredHomesCount = 0;
            Instance.walked = 0f;
            Instance.hadBroken = false;
            Instance.RefreshReadout();
        }
    }

    public static void Unlock(string id)
    {
        int idx = System.Array.IndexOf(Ids, id);
        if (idx < 0 || IsUnlocked(id)) return;
        PlayerPrefs.SetInt("ach_" + id, 1);
        PlayerPrefs.Save();
        TycoonManager.Instance?.hudManager?.ShowEducationToast($"[LENCANA] {Names[idx]} terbuka!");
        if (Instance != null) Instance.RefreshReadout();
    }

    /// <summary>Dipanggil EnergyQuizUI setiap jawaban benar.</summary>
    public static void RegisterQuizCorrect()
    {
        int n = PlayerPrefs.GetInt("quiz_correct", 0) + 1;
        PlayerPrefs.SetInt("quiz_correct", n);
        if (n >= 7) Unlock("quiz_master");
    }

    void Subscribe()
    {
        TycoonManager t = TycoonManager.Instance;
        if (t != subscribedTycoon)
        {
            if (subscribedTycoon != null) subscribedTycoon.OnStateChanged -= OnState;
            subscribedTycoon = t;
            if (t != null) t.OnStateChanged += OnState;
        }
        PlayerProgressionManager p = PlayerProgressionManager.Instance;
        if (p != subscribedProgress)
        {
            if (subscribedProgress != null) subscribedProgress.OnLevelUp -= OnLevel;
            subscribedProgress = p;
            if (p != null) p.OnLevelUp += OnLevel;
        }
    }

    void Unsubscribe()
    {
        if (subscribedTycoon != null) subscribedTycoon.OnStateChanged -= OnState;
        if (subscribedProgress != null) subscribedProgress.OnLevelUp -= OnLevel;
    }

    void OnLevel(int level) { if (level >= 3) Unlock("level_3"); }

    void OnState()
    {
        TycoonManager t = TycoonManager.Instance;
        if (t == null) return;
        if (t.completedBuilds >= 1) Unlock("first_build");
        if (t.cleanEnergyPercent >= 50f) Unlock("clean_50");
        if (t.cleanEnergyPercent >= 100f) Unlock("clean_100");
        if (t.IsCompleted && t.ElapsedSeconds <= FastDemoSeconds && GameSettings.DemoMode) Unlock("fast_demo");
        PoweredHomesCount = Mathf.Clamp(Mathf.RoundToInt(t.cleanEnergyPercent / 100f * TotalHomes), 0, TotalHomes);
        RefreshReadout();
    }

    void Update()
    {
        Subscribe();
        bool visible = !HomeScreenManager.IsAtHome;
        if (readoutCard != null && readoutCard.activeSelf != visible) readoutCard.SetActive(visible);
        else if (readoutCard == null && readout != null && readout.gameObject.activeSelf != visible) readout.gameObject.SetActive(visible);
        TycoonManager t = TycoonManager.Instance;
        if (!visible || t == null) return;

        // Akumulasi CO2: pembangkit bersih + income per tick (tetap aktif pasca-100% untuk riset/endgame)
        if (!PauseMenu.IsPaused)
            CO2AvoidedKg += (t.incomePerTick * 0.05f + t.cleanEnergyPercent * 0.02f) * Time.deltaTime;

        // Lencana teknisi: pembangkit rusak -> semua pulih
        bool broken = PowerPlantController.HasAnyBrokenPlant();
        if (hadBroken && !broken) Unlock("survivor_repair");
        hadBroken = broken;

        // Lencana penjelajah: total jarak jalan
        if (player == null) { PlayerController pc = FindObjectOfType<PlayerController>(); if (pc != null) { player = pc.transform; lastPos = player.position; } }
        else
        {
            Vector3 d = player.position - lastPos; d.y = 0f;
            if (d.magnitude < 5f) walked += d.magnitude;
            lastPos = player.position;
            if (walked >= ExplorerMeters) Unlock("explorer");
        }

        if (Time.frameCount % 30 == 0)
        {
            PlayerPrefs.SetFloat("impact_co2", CO2AvoidedKg);
            RefreshReadout();
        }
    }

    void OnApplicationQuit() { PlayerPrefs.SetFloat("impact_co2", CO2AvoidedKg); PlayerPrefs.Save(); }

    GameObject readoutCard;

    void RefreshReadout()
    {
        UnlockedCount = 0;
        for (int i = 0; i < Ids.Length; i++) if (IsUnlocked(Ids[i])) UnlockedCount++;
        if (readoutCard != null)
        {
            bool show = !HomeScreenManager.IsAtHome;
            if (readoutCard.activeSelf != show) readoutCard.SetActive(show);
        }
        if (readout != null)
            readout.text = $"CO2: <color=#1C4F12><b>{CO2AvoidedKg:0} kg</b></color>  •  Rumah: <b>{PoweredHomesCount}/{TotalHomes}</b>  •  Lencana: <color=#945905><b>{UnlockedCount}/{Ids.Length}</b></color>";
    }

    void BuildReadout()
    {
        ThemeUI.EnsureAssets();
        GameObject cgo = new GameObject("ImpactCanvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        cgo.transform.SetParent(transform, false);
        Canvas c = cgo.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 5;
        var scaler = cgo.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform card = ThemeUI.CreateCard("ImpactReadoutCard", cgo.transform, new Vector2(1f, 0f),
            new Vector2(-28f, 86f), new Vector2(506f, 44f), false);
        card.pivot = new Vector2(1f, 0f);
        readoutCard = card.gameObject;

        readout = ThemeUI.CreateLabel("ImpactReadout", card, "", 13.5f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 32f));
        readout.enableWordWrapping = false;
        readoutCard.SetActive(!HomeScreenManager.IsAtHome);
    }
}
