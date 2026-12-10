using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Overlay Rebirth bertema kartun (ThemeUI). Tombol [P], terkunci saat beranda, jeda, codex, atau puzzle rakit terbuka.
/// </summary>
[DisallowMultipleComponent]
public class PrestigeUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    GameObject panelRoot;
    TMP_Text summaryText;
    TMP_Text scaleText;
    TMP_Text rewardText;
    TMP_Text reasonText;
    Button rebirthButton;
    readonly TMP_Text[] perkBody = new TMP_Text[PrestigeManager.PerkCount];
    readonly Button[] perkButtons = new Button[PrestigeManager.PerkCount];

    bool wasCursorLocked;
    PlayerController cachedPlayer;
    bool built;

    void OnEnable()
    {
        if (PrestigeManager.Instance != null)
            PrestigeManager.Instance.OnPrestigeChanged += HandleChanged;
    }

    void Start()
    {
        TycoonManager tycoon = TycoonManager.Instance;
        if (tycoon != null)
            tycoon.OnStateChanged += HandleChanged;
    }

    void OnDestroy()
    {
        if (PrestigeManager.Instance != null)
            PrestigeManager.Instance.OnPrestigeChanged -= HandleChanged;
        if (TycoonManager.Instance != null)
            TycoonManager.Instance.OnStateChanged -= HandleChanged;
        if (IsOpen)
            IsOpen = false;
    }

    void HandleChanged()
    {
        if (IsOpen) Refresh();
    }

    void Update()
    {
        bool blocked = HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay
            || EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen
            || TechTreeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen;
        if (IsOpen && (blocked || Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetCancelDown()))
        {
            SetOpen(false);
            return;
        }

        if (blocked) return;
        if (!Input.GetKeyDown(KeyCode.P)) return;
        SetOpen(!IsOpen);
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        if (open && (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay
            || EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen
            || TechTreeUI.IsOpen || EnergyQuizUI.IsOpen
            || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen))
            return;

        if (open)
        {
            cachedPlayer = FindObjectOfType<PlayerController>();
            wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            if (cachedPlayer != null)
                cachedPlayer.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsOpen = true;
            if (!built) BuildUi();
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
            Refresh();
            return;
        }

        IsOpen = false;
        if (panelRoot != null)
            panelRoot.SetActive(false);
        if (cachedPlayer != null && !PauseMenu.IsPaused && !HomeScreenManager.IsAtHome)
        {
            cachedPlayer.SetInputEnabled(true);
            cachedPlayer.SetCursorLocked(wasCursorLocked);
        }
        else if (!PauseMenu.IsPaused && !HomeScreenManager.IsAtHome)
        {
            Cursor.lockState = wasCursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !wasCursorLocked;
        }
    }

    void BuildUi()
    {
        built = true;
        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        ThemeUI.EnsureAssets();

        GameObject canvasGo = new GameObject("PrestigeCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 58;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        RectTransform overlay = ThemeUI.CreateOverlay("Overlay", canvasGo.transform, ThemeUI.Colors.OverlayDim, true);
        panelRoot = overlay.gameObject;

        RectTransform windowRect = ThemeUI.CreateRibbonCard("Window", overlay, "REBIRTH & PRESTIGE PULAU",
            new Vector2(1180f, 840f), 450f, () => SetOpen(false));

        // Kartu ringkasan atas inset krem
        RectTransform summaryBox = ThemeUI.CreateCard("SummaryBox", windowRect, new Vector2(0.5f, 1f), new Vector2(0f, -58f),
            new Vector2(1116f, 174f), true);
        summaryBox.pivot = new Vector2(0.5f, 1f);

        summaryText = ThemeUI.CreateLabel("Summary", summaryBox, "", 18f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(680f, 54f));
        summaryText.rectTransform.pivot = new Vector2(0f, 1f);

        scaleText = ThemeUI.CreateLabel("Scales", summaryBox, "", 14.5f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(22f, -72f), new Vector2(680f, 24f));
        scaleText.rectTransform.pivot = new Vector2(0f, 1f);

        rewardText = ThemeUI.CreateLabel("Reward", summaryBox, "", 17f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(22f, -104f), new Vector2(680f, 56f));
        rewardText.rectTransform.pivot = new Vector2(0f, 1f);

        rebirthButton = ThemeUI.CreateGlossyButton("RebirthButton", summaryBox, "REBIRTH → PULAU BARU",
            new Vector2(1f, 1f), new Vector2(-22f, -34f), new Vector2(360f, 56f),
            ThemeUI.ButtonRole.Primary, OnRebirthClicked, 18f);
        rebirthButton.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

        reasonText = ThemeUI.CreateLabel("Reason", summaryBox, "", 14f, FontStyles.Italic, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.TopRight, new Vector2(1f, 1f), new Vector2(-22f, -100f), new Vector2(360f, 54f));
        reasonText.rectTransform.pivot = new Vector2(1f, 1f);

        var perkHead = ThemeUI.CreateLabel("PerkHeading", windowRect, "PERK PERMANEN KREDIT KARBON", 18.5f, FontStyles.Bold,
            ThemeUI.Colors.GreenDark, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(34f, -244f), new Vector2(640f, 32f));
        perkHead.rectTransform.pivot = new Vector2(0f, 1f);

        for (int i = 0; i < PrestigeManager.PerkCount; i++)
        {
            int column = i % 3;
            int row = i / 3;
            float x = 32f + column * 376f;
            float y = -284f - row * 252f;
            CreatePerkCard(windowRect, i, new Vector2(x, y));
        }

        var footer = ThemeUI.CreateLabel("Hint", windowRect, "Tekan <b>[P]</b> atau <b>[Esc]</b> untuk menutup.", 14f, FontStyles.Italic,
            ThemeUI.Colors.TextMuted, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(34f, 16f), new Vector2(460f, 26f));
        footer.rectTransform.pivot = new Vector2(0f, 0f);

        panelRoot.SetActive(false);
    }

    void CreatePerkCard(RectTransform parent, int index, Vector2 position)
    {
        PrestigePerk perk = (PrestigePerk)index;
        RectTransform rect = ThemeUI.CreateCard("Perk_" + index, parent, new Vector2(0f, 1f), position,
            new Vector2(360f, 236f), true);
        rect.pivot = new Vector2(0f, 1f);
        rect.GetComponent<Image>().color = ThemeUI.Colors.CreamRow;

        var title = ThemeUI.CreateLabel("Name", rect, PrestigeManager.PerkTitle(perk), 19f, FontStyles.Bold,
            ThemeUI.ActiveTextColor, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(324f, 32f));
        title.rectTransform.pivot = new Vector2(0f, 1f);

        perkBody[index] = ThemeUI.CreateLabel("Body", rect, "", 15f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(18f, -52f), new Vector2(324f, 114f));
        perkBody[index].rectTransform.pivot = new Vector2(0f, 1f);
        perkBody[index].lineSpacing = 4f;

        int captured = index;
        perkButtons[index] = ThemeUI.CreateGlossyButton("Buy", rect, "BELI PERK",
            new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(324f, 44f),
            ThemeUI.ButtonRole.Primary, () => OnBuyPerk((PrestigePerk)captured), 15.5f);
        perkButtons[index].GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
    }

    void Refresh()
    {
        PrestigeManager prestige = PrestigeManager.Instance;
        if (prestige == null || summaryText == null) return;

        summaryText.text =
            $"Pulau saat ini: <b>Pulau #{prestige.IslandNumber}</b>    •    Jumlah Rebirth: <b>{prestige.RebirthCount}</b>\n" +
            $"Kredit Karbon: <color=#1C4F12><b>{prestige.CarbonCredits}</b></color>    •    Poin Riset: <color=#1A5C8F><b>{prestige.PrestigeResearchPoints} RP</b></color>";
        scaleText.text =
            $"Skala pulau baru  |  Harga x{prestige.PriceScale:0.00}  |  Bencana x{prestige.DisasterFrequencyScale:0.00}  |  Permintaan daya x{prestige.PowerDemandScale:0.00}";

        TycoonManager tycoon = TycoonManager.Instance;
        float elapsed = tycoon != null ? tycoon.ElapsedSeconds : 0f;
        int credits = prestige.EstimateCarbonCredits(elapsed, prestige.AverageStars, prestige.TotalCO2AvoidedKg);
        int points = prestige.EstimateResearchPoints();
        rewardText.text =
            $"<b>Estimasi Hadiah Rebirth:</b>  <color=#1C4F12><b>+{credits} Kredit Karbon</b></color>   •   <color=#1A5C8F><b>+{points} Poin Riset</b></color>";

        bool ready = prestige.CanRebirth(out string reason);
        reasonText.text = reason;
        reasonText.color = ready ? ThemeUI.Colors.GreenDark : ThemeUI.Colors.TextMuted;
        rebirthButton.interactable = ready;
        ThemeUI.ApplyGlossyButtonRole(rebirthButton, ready ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary);

        for (int i = 0; i < PrestigeManager.PerkCount; i++)
        {
            PrestigePerk perk = (PrestigePerk)i;
            int level = prestige.GetPerkLevel(perk);
            int cost = prestige.NextPerkCost(perk);
            string costLine = level >= PrestigeManager.MaxPerkLevel
                ? "<color=#1C4F12><b>Level maksimal tercapai</b></color>"
                : $"<color=#945905><b>Biaya berikutnya: {cost} Kredit Karbon</b></color>";
            perkBody[i].text = $"<b>Level {level}/{PrestigeManager.MaxPerkLevel}</b>\n{PrestigeManager.PerkEffect(perk)}\n{costLine}";
            bool canBuy = cost > 0 && prestige.CarbonCredits >= cost;
            perkButtons[i].interactable = canBuy;
            TMP_Text label = perkButtons[i].GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = level >= PrestigeManager.MaxPerkLevel ? "MAKSIMAL" : "BELI PERK";
            ThemeUI.ApplyGlossyButtonRole(perkButtons[i], canBuy ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Secondary);
        }
    }

    void OnRebirthClicked()
    {
        PlayClick();
        PrestigeManager prestige = PrestigeManager.Instance;
        if (prestige == null) return;
        prestige.ExecuteRebirth();
        if (IsOpen) Refresh();
    }

    void OnBuyPerk(PrestigePerk perk)
    {
        PlayClick();
        PrestigeManager prestige = PrestigeManager.Instance;
        if (prestige == null) return;
        prestige.TryBuyPerk(perk);
        Refresh();
    }

    static void PlayClick()
    {
        PauseMenu pause = FindObjectOfType<PauseMenu>();
        if (pause == null || pause.clickClip == null || TycoonManager.Instance == null) return;
        TycoonManager.Instance.PlaySfx(pause.clickClip, 0.85f);
    }
}
