using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct ZoneDefinition
{
    public int Id { get; }
    public string Name { get; }
    public int RequiredLevel { get; }
    public int RequiredEcoCoins { get; }
    public float RequiredCleanPercent { get; }

    public ZoneDefinition(int id, string name, int level, int coins, float cleanPercent)
    {
        Id = id;
        Name = name;
        RequiredLevel = level;
        RequiredEcoCoins = coins;
        RequiredCleanPercent = cleanPercent;
    }

    public string Label => $"Zona {Id} · {Name}";

    public string LockRequirements =>
        $"{Label}\nTerkunci\nLevel {RequiredLevel} • {RequiredEcoCoins} EcoCoin • {RequiredCleanPercent:0}% energi bersih";
}

public class ZoneManager : MonoBehaviour
{
    public static ZoneManager Instance { get; private set; }

    public static IReadOnlyList<ZoneDefinition> Zones { get; } = Array.AsReadOnly(new[]
    {
        new ZoneDefinition(1, "Desa Pusat", 1, 0, 0f),
        new ZoneDefinition(2, "Bukit Angin", 2, 140, 15f),
        new ZoneDefinition(3, "Sungai Hulu", 3, 220, 35f),
        new ZoneDefinition(4, "Pesisir", 5, 600, 60f),
        new ZoneDefinition(5, "Kawah Vulkanik", 7, 1200, 80f)
    });

    public event Action OnZoneUnlocked;

    private readonly bool[] unlocked = new bool[Zones.Count];
    private TycoonManager tycoon;
    private PlayerProgressionManager progression;
    private bool started;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        unlocked[0] = true;
    }

    void Start()
    {
        started = true;
        BindSystems();
    }

    void OnEnable()
    {
        if (started) BindSystems();
    }

    void BindSystems()
    {
        tycoon = TycoonManager.Instance;
        progression = PlayerProgressionManager.Instance;
        if (tycoon != null) tycoon.OnStateChanged += CheckRequirements;
        if (progression != null) progression.OnProgressionChanged += CheckRequirements;
        CheckRequirements();
    }

    void OnDisable()
    {
        if (tycoon != null) tycoon.OnStateChanged -= CheckRequirements;
        if (progression != null) progression.OnProgressionChanged -= CheckRequirements;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool IsUnlocked(int zoneId) => zoneId >= 1 && zoneId <= unlocked.Length && unlocked[zoneId - 1];

    public bool IsAccessible(int zoneId) => zoneId >= 1 && zoneId <= Zones.Count &&
        (GameSettings.DemoMode || IsUnlocked(zoneId));

    void CheckRequirements()
    {
        if (tycoon == null || progression == null) return;

        int lifetimeCoins = GameProgressManager.Instance != null && GameProgressManager.Instance.Profile != null
            ? GameProgressManager.Instance.Profile.totalCoinsEarned
            : 0;
        int effectiveCoins = Mathf.Max(tycoon.ecoCoins, lifetimeCoins);

        bool changed = false;
        for (int i = 1; i < Zones.Count; i++)
        {
            ZoneDefinition zone = Zones[i];
            if (unlocked[i] || progression.Level < zone.RequiredLevel || effectiveCoins < zone.RequiredEcoCoins ||
                tycoon.cleanEnergyPercent < zone.RequiredCleanPercent) continue;

            // Gerbang yang sudah dibuka tetap terbuka selama sesi ini.
            unlocked[i] = true;
            changed = true;
        }
        if (changed) OnZoneUnlocked?.Invoke();
    }
}
