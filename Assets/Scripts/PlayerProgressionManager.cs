using System;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class PlayerProgressionManager : MonoBehaviour
{
    public static PlayerProgressionManager Instance { get; private set; }

    public int Level { get; private set; } = 1;
    public int CurrentXP { get; private set; }
    public int RequiredXP => XPToNextLevel(Level);

    public event Action OnProgressionChanged;
    public event Action<int> OnLevelUp;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static int XPToNextLevel(int level) =>
        Mathf.RoundToInt(150f * Mathf.Pow(Mathf.Max(1, level), 1.35f));

    internal void RestoreProgress(int level, int xp)
    {
        Level = Mathf.Max(1, level);
        CurrentXP = Mathf.Clamp(xp, 0, RequiredXP - 1);
        OnProgressionChanged?.Invoke();
    }

    public void AddXP(int amount, string source)
    {
        if (amount <= 0) return;

        int previousLevel = Level;
        long remainingXP = (long)CurrentXP + amount;
        int requiredXP = RequiredXP;
        while (remainingXP >= requiredXP)
        {
            remainingXP -= requiredXP;
            Level++;
            requiredXP = RequiredXP;
        }

        int newLevel = Level;
        CurrentXP = (int)remainingXP;
        OnProgressionChanged?.Invoke();
        for (int level = previousLevel + 1; level <= newLevel; level++)
            OnLevelUp?.Invoke(level);
    }
}
