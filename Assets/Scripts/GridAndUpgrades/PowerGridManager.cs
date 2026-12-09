using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengelola keseimbangan pasokan (SupplyKW) vs beban desa (DemandKW),
/// status blackout jaringan (hanya di luar Mode Demo), dan indikator HUD Grid.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(90)]
public class PowerGridManager : MonoBehaviour
{
    public const float BasePlantSupplyKW = 25f;
    public const float BaseVillageDemandKW = 20f;
    public const float DemandPerPlantTierKW = 18f;
    public const float BlackoutDelaySeconds = 12f;

    public static PowerGridManager Instance { get; private set; }

    public event Action OnGridChanged;

    public float SupplyKW { get; private set; }
    public float DemandKW { get; private set; }
    public bool IsBlackout { get; private set; }
    public float SurplusRatio { get; private set; } = 1f;

    private readonly HashSet<StreetLampController> blackoutSuppressedLamps = new HashSet<StreetLampController>();

    private GameObject hudPillRoot;
    private Image statusAccentImage;
    private TMP_Text statusLabel;
    private float deficitSeconds;
    private float pollTimer;
    private string lastHudText;
    private bool lastHudVisible;

    static readonly Color GlassColor = new Color(0.06f, 0.11f, 0.14f, 0.88f);
    static readonly Color GreenColor = new Color(0.24f, 0.86f, 0.52f, 1f);
    static readonly Color AmberColor = new Color(1.0f, 0.79f, 0.24f, 1f);
    static readonly Color RedColor = new Color(1.0f, 0.36f, 0.36f, 1f);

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

    public static PowerGridManager EnsureExists()
    {
        if (Instance != null) return Instance;

        PowerGridManager existing = FindObjectOfType<PowerGridManager>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject host = GameObject.Find("GameManager");
        if (host == null && TycoonManager.Instance != null)
            host = TycoonManager.Instance.gameObject;
        if (host == null)
        {
            TycoonManager tycoon = FindObjectOfType<TycoonManager>(true);
            if (tycoon != null) host = tycoon.gameObject;
        }
        if (host == null) return null;

        return host.AddComponent<PowerGridManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        GameSettings.DemoModeChanged += HandleModeOrStateChanged;
    }

    void Start()
    {
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.OnStateChanged += HandleModeOrStateChanged;

        RecalculateGridNow();
        EnsureHudPill();
        RefreshHudPill(force: true);
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        GameSettings.DemoModeChanged -= HandleModeOrStateChanged;
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.OnStateChanged -= HandleModeOrStateChanged;
        RestoreStreetLamps();
        Instance = null;
    }

    void HandleModeOrStateChanged()
    {
        RecalculateGridNow();
        RefreshHudPill(force: true);
    }

    void Update()
    {
        pollTimer += Time.unscaledDeltaTime;
        if (pollTimer >= 0.25f)
        {
            pollTimer = 0f;
            RecalculateGridNow();
        }

        UpdateBlackoutTimer();
        if (IsBlackout)
            SuppressActiveStreetLamps();

        EnsureHudPill();
        RefreshHudPill(force: false);
    }

    public void RecalculateGridNow()
    {
        float supply = 0f;
        int activeNonCoalCount = 0;

        List<PowerPlantController> plants = PowerPlantController.AllPlants;
        PowerPlantUpgradeManager upgrades = PowerPlantUpgradeManager.Instance;

        for (int i = 0; i < plants.Count; i++)
        {
            PowerPlantController plant = plants[i];
            if (plant == null || !plant.gameObject.activeInHierarchy || plant.isCoalPlant)
                continue;

            activeNonCoalCount++;
            if (plant.isBroken)
                continue;

            float baseKw = Mathf.Max(BasePlantSupplyKW, plant.incomeContribution);
            float mult = upgrades != null ? upgrades.GetOutputMultiplier(plant) : 1f;
            supply += baseKw * mult;
        }

        TycoonManager tycoon = TycoonManager.Instance;
        int completedBuilds = tycoon != null ? tycoon.completedBuilds : 0;
        int tierCount = Mathf.Max(completedBuilds, activeNonCoalCount);

        float demandScale = 1f;
        if (!GameSettings.DemoMode && PrestigeManager.Instance != null)
            demandScale = Mathf.Max(1f, PrestigeManager.Instance.PowerDemandScale);

        float demand = (BaseVillageDemandKW + DemandPerPlantTierKW * tierCount) * demandScale;

        bool changed = !Mathf.Approximately(SupplyKW, supply) || !Mathf.Approximately(DemandKW, demand);
        SupplyKW = supply;
        DemandKW = demand;
        SurplusRatio = demand > 0.01f ? supply / demand : 1f;

        if (changed)
            OnGridChanged?.Invoke();
    }

    void UpdateBlackoutTimer()
    {
        TycoonManager tycoon = TycoonManager.Instance;
        bool eligible = !GameSettings.DemoMode
            && !HomeScreenManager.IsAtHome
            && tycoon != null
            && tycoon.completedBuilds > 0;

        if (!eligible || SupplyKW >= DemandKW)
        {
            deficitSeconds = 0f;
            if (IsBlackout)
            {
                bool notifyRecovery = eligible && SupplyKW >= DemandKW;
                SetBlackoutState(false, notifyRecovery);
            }
            return;
        }

        if (!PauseMenu.IsPaused)
            deficitSeconds += Time.deltaTime;

        if (!IsBlackout && deficitSeconds > BlackoutDelaySeconds)
        {
            SetBlackoutState(true, notifyRecovery: false);
        }
    }

    void SetBlackoutState(bool active, bool notifyRecovery)
    {
        if (IsBlackout == active) return;
        IsBlackout = active;

        HUDManager hud = TycoonManager.Instance != null ? TycoonManager.Instance.hudManager : null;
        if (active)
        {
            SuppressActiveStreetLamps();
            if (hud != null)
            {
                hud.ShowEducationToast(
                    "[GRID] BLACKOUT! Pasokan listrik kurang dari beban desa. Upgrade pembangkit [U] atau perbaiki yang rusak!");
            }
        }
        else
        {
            RestoreStreetLamps();
            if (notifyRecovery && hud != null)
            {
                hud.ShowEducationToast("[GRID] Jaringan listrik desa kembali stabil!");
            }
        }

        OnGridChanged?.Invoke();
        RefreshHudPill(force: true);
    }

    void SuppressActiveStreetLamps()
    {
        List<StreetLampController> lamps = StreetLampController.AllLamps;
        for (int i = lamps.Count - 1; i >= 0; i--)
        {
            StreetLampController lamp = lamps[i];
            if (lamp == null || !lamp.isPowered) continue;
            blackoutSuppressedLamps.Add(lamp);
            lamp.SetPowered(false);
        }
    }

    void RestoreStreetLamps()
    {
        foreach (StreetLampController lamp in blackoutSuppressedLamps)
        {
            if (lamp != null)
                lamp.SetPowered(true);
        }
        blackoutSuppressedLamps.Clear();
    }

    void EnsureHudPill()
    {
        if (hudPillRoot != null) return;

        HUDManager hud = TycoonManager.Instance != null ? TycoonManager.Instance.hudManager : null;
        if (hud == null) hud = FindObjectOfType<HUDManager>();
        Canvas canvas = hud != null ? hud.GetComponent<Canvas>() : FindObjectOfType<Canvas>();
        if (canvas == null) return;

        hudPillRoot = new GameObject("PowerGridStatusPill", typeof(RectTransform), typeof(Image));
        RectTransform rt = hudPillRoot.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(276f, 36f);
        rt.anchoredPosition = ResolvePillAnchoredPosition(canvas.transform);

        Image bg = hudPillRoot.GetComponent<Image>();
        bg.color = GlassColor;
        bg.raycastTarget = false;

        GameObject accentGo = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
        RectTransform accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.SetParent(rt, false);
        accentRt.anchorMin = new Vector2(0f, 0f);
        accentRt.anchorMax = new Vector2(0f, 1f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.anchoredPosition = Vector2.zero;
        accentRt.sizeDelta = new Vector2(5f, 0f);
        statusAccentImage = accentGo.GetComponent<Image>();
        statusAccentImage.color = GreenColor;
        statusAccentImage.raycastTarget = false;

        GameObject labelGo = new GameObject("GridText", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.SetParent(rt, false);
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(14f, 4f);
        labelRt.offsetMax = new Vector2(-12f, -4f);

        TextMeshProUGUI tmp = labelGo.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = hud != null && hud.coinsText != null
            ? hud.coinsText.font
            : AssemblyVisualBuilder.ResolveProjectFont();
        if (font != null) tmp.font = font;
        tmp.fontSize = 15.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.MidlineRight;
        tmp.color = new Color(0.95f, 0.97f, 0.96f, 1f);
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
        statusLabel = tmp;

        lastHudVisible = !HomeScreenManager.IsAtHome;
        hudPillRoot.SetActive(lastHudVisible);
    }

    static Vector2 ResolvePillAnchoredPosition(Transform canvasRoot)
    {
        Transform levelCard = FindChildByName(canvasRoot, "LevelCard");
        if (levelCard is RectTransform levelRt)
        {
            Vector3[] corners = new Vector3[4];
            levelRt.GetWorldCorners(corners);
            // corners[0] = bottom-left, corners[3] = bottom-right in world space;
            // convert bottom-right into canvas local space (top-right anchor origin).
            Vector3 bottomRightLocal = canvasRoot.InverseTransformPoint(corners[3]);
            RectTransform canvasRt = canvasRoot as RectTransform;
            if (canvasRt != null)
            {
                float topRightY = canvasRt.rect.yMax;
                float belowLevelY = (bottomRightLocal.y - topRightY) - 8f;
                return new Vector2(-24f, Mathf.Min(-184f, belowLevelY));
            }
        }
        return new Vector2(-24f, -184f);
    }

    static Transform FindChildByName(Transform root, string targetName)
    {
        if (root == null) return null;
        if (root.name == targetName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = FindChildByName(root.GetChild(i), targetName);
            if (hit != null) return hit;
        }
        return null;
    }

    void RefreshHudPill(bool force)
    {
        if (hudPillRoot == null || statusLabel == null) return;

        bool visible = !HomeScreenManager.IsAtHome;
        if (force || hudPillRoot.activeSelf != visible)
        {
            hudPillRoot.SetActive(visible);
            lastHudVisible = visible;
        }
        if (!visible) return;

        TycoonManager tycoon = TycoonManager.Instance;
        bool hasBuiltPlant = tycoon != null && tycoon.completedBuilds > 0;

        string stateLabel;
        string stateHex;
        Color accent;

        if (IsBlackout)
        {
            stateLabel = "BLACKOUT";
            stateHex = "#FF5B5B";
            accent = RedColor;
        }
        else if (!GameSettings.DemoMode && hasBuiltPlant && SupplyKW < DemandKW)
        {
            stateLabel = "DEFISIT";
            stateHex = "#FFC93C";
            accent = AmberColor;
        }
        else
        {
            stateLabel = "STABIL";
            stateHex = "#3DDC84";
            accent = GreenColor;
        }

        int sup = Mathf.RoundToInt(SupplyKW);
        int dem = Mathf.RoundToInt(DemandKW);
        string text = $"Grid: {sup}/{dem} kW | <color={stateHex}>{stateLabel}</color>";

        if (force || text != lastHudText)
        {
            lastHudText = text;
            statusLabel.text = text;
            if (statusAccentImage != null)
                statusAccentImage.color = accent;
        }
    }
}
