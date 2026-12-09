using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tingkat kematangan teknologi pembangkit energi per Desember 2026.
/// </summary>
public enum MaturityTier
{
    Komersial,
    Pilot,
    Riset
}

/// <summary>
/// Jenis mini-puzzle perakitan interaktif untuk tiap langkah komponen.
/// </summary>
public enum MiniPuzzleType
{
    None,
    TiltAngle,
    WireColor,
    PipeSlope,
    LayerStack,
    BladeBalance,
    PressureControl,
    MembraneOrder,
    KitePath
}

/// <summary>
/// Data satu langkah perakitan komponen di BuildSite.
/// </summary>
[Serializable]
public class AssemblyStepData
{
    public int stepIndex;
    public string componentId;
    public string componentName;

    [TextArea(2, 3)]
    public string instruction;

    [TextArea(2, 4)]
    public string educationText;

    public MiniPuzzleType miniPuzzle = MiniPuzzleType.None;
    public Vector3 localOffset;
    public GameObject componentPrefab;
}

/// <summary>
/// Resep ScriptableObject untuk mendefinisikan pembangkit energi dan langkah rakitnya.
/// </summary>
[CreateAssetMenu(fileName = "Recipe_Generator", menuName = "Energi Bersih Quest/Generator Recipe")]
public class GeneratorRecipe : ScriptableObject
{
    [Header("Identitas Resep")]
    public string recipeId = "plts_silikon";
    public string displayName = "PLTS Silikon";
    public int zoneIndex = 0;
    public EnergyType energyType = EnergyType.Solar;

    [Header("Status Kematangan Teknologi")]
    public MaturityTier maturityTier = MaturityTier.Komersial;
    public bool isNonRenewableClean = false;

    [Header("Ekonomi & Progres")]
    public int requiredLevel = 1;
    public int coinCost = 100;
    public int researchPointCost = 0;
    public int baseOutput = 20;
    public float cleanEnergyPercent = 15f;
    public int assemblyXP = 50;

    [Header("Pengali Skor Bintang (1-3 Bintang)")]
    public float star1Factor = 0.8f;
    public float star2Factor = 1.0f;
    public float star3Factor = 1.15f;

    [Header("Daftar Langkah Perakitan Berurutan")]
    public List<AssemblyStepData> steps = new List<AssemblyStepData>();

    /// <summary>
    /// Mengambil pengali output berdasarkan skor bintang (1..3).
    /// </summary>
    public float GetStarFactor(int stars)
    {
        switch (stars)
        {
            case 3: return star3Factor;
            case 2: return star2Factor;
            default: return star1Factor;
        }
    }

    /// <summary>
    /// Mengembalikan label status kematangan teknologi dalam Bahasa Indonesia.
    /// </summary>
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
