using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Modal Teleport cepat antar pulau yang sudah terbuka (Pulau 1–5).
/// Pulau yang belum terbuka tidak dapat dipilih.
/// Dibuka via tombol [G] (Keyboard), [D-Up] (Controller), atau tombol TELEPORT di QuickActionsBar.
/// </summary>
public class IslandTeleportUI : MonoBehaviour
{
    public static IslandTeleportUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    private sealed class IslandRow
    {
        public int stageIdx;
        public TMP_Text title;
        public TMP_Text status;
        public Button button;
        public TMP_Text buttonLabel;
    }

    private GameObject overlayRoot;
    private readonly List<IslandRow> rows = new List<IslandRow>();
    private bool wasCursorLocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureExists();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        IsOpen = false;
        EnsureExists();
    }

    public static IslandTeleportUI EnsureExists()
    {
        if (Instance != null) return Instance;
        IslandTeleportUI existing = FindObjectOfType<IslandTeleportUI>(true);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject host = GameObject.Find("StageZoneSpawnController");
        if (host == null) host = new GameObject("IslandTeleportUI");
        Instance = host.AddComponent<IslandTeleportUI>();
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
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            IsOpen = false;
            Instance = null;
        }
    }

    void Update()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return;
        if (TycoonManager.Instance == null) return;

        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.G) || GamepadInput.GetCancelDown())
            {
                Close();
            }
            return;
        }

        if (FeatureUIManager.IsBlockingGameplay || EnergyCodexUI.IsOpen || TechTreeUI.IsOpen ||
            PrestigeUI.IsOpen || EnergyQuizUI.IsOpen || PakKadesNPC.IsOpen ||
            ExtendedDisasterManager.IsMitigationOpen || OnboardingUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.G) || GamepadInput.GetTeleportToggleDown())
        {
            Open();
        }
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return;
        EnsureUiBuilt();
        if (overlayRoot == null) return;

        RefreshRows();
        wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
        overlayRoot.transform.SetAsLastSibling();
        overlayRoot.SetActive(true);
        IsOpen = true;

        var pc = FindObjectOfType<PlayerController>();
        if (pc != null) pc.SetInputEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (overlayRoot != null) overlayRoot.SetActive(false);

        var pc = FindObjectOfType<PlayerController>();
        if (pc != null && !HomeScreenManager.IsAtHome && !PauseMenu.IsPaused && !FeatureUIManager.IsBlockingGameplay)
        {
            pc.SetInputEnabled(true);
            pc.SetCursorLocked(wasCursorLocked || true);
        }
    }

    void EnsureUiBuilt()
    {
        if (overlayRoot != null) return;
        HUDManager hud = FindObjectOfType<HUDManager>();
        Transform canvasRoot = hud != null ? hud.transform : null;
        if (canvasRoot == null) return;

        ThemeUI.EnsureAssets();
        RectTransform overlay = ThemeUI.CreateOverlay("IslandTeleportModal", canvasRoot, ThemeUI.Colors.OverlayDim, true);
        overlayRoot = overlay.gameObject;

        RectTransform card = ThemeUI.CreateRibbonCard("TeleportCard", overlay, "TELEPORT PULAU",
            new Vector2(720f, 560f), 320f, Close);

        var lead = ThemeUI.CreateLabel("Lead", card,
            "Pilih pulau yang sudah terbuka untuk berpindah cepat.",
            15.5f, FontStyles.Normal, ThemeUI.Colors.TextMuted, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(640f, 28f));
        lead.rectTransform.pivot = new Vector2(0.5f, 1f);

        rows.Clear();
        float startY = -108f;
        float rowH = 74f;
        float gap = 10f;

        for (int i = 0; i < GameProgressManager.StageCount; i++)
        {
            int idx = i;
            float y = startY - i * (rowH + gap);

            RectTransform rowCard = ThemeUI.CreateCard($"TeleportRow_{i}", card,
                new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(640f, rowH), true);
            rowCard.pivot = new Vector2(0.5f, 1f);

            var badge = ThemeUI.CreateCircleBadge("NumBadge", rowCard, ThemeUI.Colors.GreenRibbon,
                new Vector2(0f, 0.5f), new Vector2(18f, 0f), 40f);
            badge.rectTransform.pivot = new Vector2(0f, 0.5f);
            ThemeUI.CreateLabel("Num", badge.transform, (i + 1).ToString(), 18f, FontStyles.Bold,
                ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));

            var titleLbl = ThemeUI.CreateLabel("Title", rowCard, "", 18f, FontStyles.Bold,
                ThemeUI.ActiveTextColor, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(72f, -12f), new Vector2(390f, 26f));
            titleLbl.rectTransform.pivot = new Vector2(0f, 1f);

            var statusLbl = ThemeUI.CreateLabel("Status", rowCard, "", 13.5f, FontStyles.Normal,
                ThemeUI.Colors.TextMuted, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0f), new Vector2(72f, 12f), new Vector2(390f, 24f));
            statusLbl.rectTransform.pivot = new Vector2(0f, 0f);

            var btn = ThemeUI.CreateGlossyButton("BtnTeleport", rowCard, "TELEPORT",
                new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(146f, 44f),
                ThemeUI.ButtonRole.Primary, () => TeleportToIsland(idx), 15f);
            btn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            rows.Add(new IslandRow
            {
                stageIdx = i,
                title = titleLbl,
                status = statusLbl,
                button = btn,
                buttonLabel = btn.GetComponentInChildren<TMP_Text>()
            });
        }

        overlayRoot.SetActive(false);
    }

    void RefreshRows()
    {
        var pm = GameProgressManager.Instance;
        for (int i = 0; i < rows.Count; i++)
        {
            IslandRow r = rows[i];
            bool unlocked = i == 0 || (pm != null && pm.IsStageUnlocked(i));
            bool hasBroken = HasBrokenPlantOnIsland(i);
            string stageTitle = i < GameProgressManager.Stages.Length
                ? GameProgressManager.Stages[i].Title
                : $"Pulau {i + 1}";

            r.title.text = stageTitle;
            if (!unlocked)
            {
                r.status.text = "Terkunci · selesaikan pulau sebelumnya minimal 2 bintang";
                r.status.color = ThemeUI.Colors.TextMuted;
            }
            else if (hasBroken)
            {
                r.status.text = "Ada pembangkit rusak · segera perbaiki";
                r.status.color = ThemeUI.Colors.ErrorRed;
            }
            else if (pm != null && pm.ActiveStageIndex == i)
            {
                r.status.text = "Pulau misi aktif saat ini";
                r.status.color = ThemeUI.Colors.GreenDark;
            }
            else
            {
                r.status.text = "Pulau terbuka · siap dikunjungi";
                r.status.color = ThemeUI.Colors.TextMuted;
            }

            r.button.interactable = unlocked;
            if (r.buttonLabel != null)
                r.buttonLabel.text = unlocked ? "TELEPORT" : "TERKUNCI";
            ThemeUI.ApplyGlossyButtonRole(r.button, unlocked ? (hasBroken ? ThemeUI.ButtonRole.Danger : ThemeUI.ButtonRole.Primary) : ThemeUI.ButtonRole.Secondary, unlocked);
        }
    }

    static bool HasBrokenPlantOnIsland(int stageIdx)
    {
        for (int i = 0; i < PowerPlantController.AllPlants.Count; i++)
        {
            PowerPlantController p = PowerPlantController.AllPlants[i];
            if (p != null && p.gameObject.activeInHierarchy && p.isBroken && p.islandStageIndex == stageIdx)
                return true;
        }
        return false;
    }

    void TeleportToIsland(int stageIdx)
    {
        var pm = GameProgressManager.Instance;
        if (stageIdx > 0 && (pm == null || !pm.IsStageUnlocked(stageIdx))) return;

        PlayerController player = FindObjectOfType<PlayerController>();
        if (player == null) return;

        StageZoneSpawnController.GetStageSpawnInfo(stageIdx, out _, out Vector3 spawnXZ, out float yaw, out string label);
        if (stageIdx == 0)
        {
            // Titik aman di tengah Desa Pusat
            spawnXZ = new Vector3(0f, 0f, -6f);
            yaw = 0f;
        }
        float y = StageZoneSpawnController.SampleTerrainHeight(spawnXZ, 0f);
        player.TeleportTo(new Vector3(spawnXZ.x, y + 0.35f, spawnXZ.z), yaw);

        Close();
        TycoonManager.Instance?.hudManager?.ShowEducationToast($"Berpindah ke {label}.");
    }
}
