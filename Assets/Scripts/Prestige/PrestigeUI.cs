using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Overlay Rebirth. Tombol [P], terkunci saat beranda, jeda, codex, atau puzzle rakit terbuka.
/// </summary>
[DisallowMultipleComponent]
public class PrestigeUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    static readonly Color Panel = new Color(0.05f, 0.12f, 0.15f, 0.96f);
    static readonly Color Card = new Color(0.08f, 0.18f, 0.20f, 0.94f);
    static readonly Color Ink = new Color(0.95f, 0.97f, 0.96f, 1f);
    static readonly Color Muted = new Color(0.66f, 0.78f, 0.80f, 1f);
    static readonly Color Green = new Color(0.24f, 0.86f, 0.52f, 1f);
    static readonly Color GreenInk = new Color(0.03f, 0.16f, 0.10f, 1f);

    GameObject panelRoot;
    TMP_FontAsset uiFont;
    TMP_Text summaryText;
    TMP_Text scaleText;
    TMP_Text rewardText;
    TMP_Text reasonText;
    Button rebirthButton;
    Image rebirthImage;
    readonly TMP_Text[] perkBody = new TMP_Text[PrestigeManager.PerkCount];
    readonly Button[] perkButtons = new Button[PrestigeManager.PerkCount];
    readonly Image[] perkButtonImages = new Image[PrestigeManager.PerkCount];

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
        if (IsOpen && (blocked || Input.GetKeyDown(KeyCode.Escape)))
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

        uiFont = AssemblyVisualBuilder.ResolveProjectFont();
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

        panelRoot = CreateImage("Overlay", canvasGo.transform, Vector2.zero, Vector2.one, new Color(0.02f, 0.06f, 0.08f, 0.78f));
        RectTransform overlay = panelRoot.GetComponent<RectTransform>();
        overlay.offsetMin = Vector2.zero;
        overlay.offsetMax = Vector2.zero;

        GameObject window = CreateImage("Window", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Panel);
        RectTransform windowRect = window.GetComponent<RectTransform>();
        windowRect.sizeDelta = new Vector2(1160f, 820f);

        CreateText("Title", windowRect, "[REBIRTH] Prestige Pulau", 30f, FontStyles.Bold, Ink,
            new Vector2(0f, 1f), new Vector2(32f, -28f), new Vector2(760f, 40f), TextAlignmentOptions.MidlineLeft);
        CreateText("Hint", windowRect, "Tekan [P] untuk menutup", 16f, FontStyles.Normal, Muted,
            new Vector2(1f, 1f), new Vector2(-32f, -32f), new Vector2(280f, 28f), TextAlignmentOptions.MidlineRight);

        summaryText = CreateText("Summary", windowRect, "", 18f, FontStyles.Normal, Ink,
            new Vector2(0f, 1f), new Vector2(32f, -78f), new Vector2(1096f, 56f), TextAlignmentOptions.TopLeft);
        scaleText = CreateText("Scales", windowRect, "", 15f, FontStyles.Normal, Muted,
            new Vector2(0f, 1f), new Vector2(32f, -136f), new Vector2(1096f, 24f), TextAlignmentOptions.MidlineLeft);
        rewardText = CreateText("Reward", windowRect, "", 18f, FontStyles.Normal, Ink,
            new Vector2(0f, 1f), new Vector2(32f, -168f), new Vector2(700f, 52f), TextAlignmentOptions.TopLeft);

        rebirthButton = CreateButton("RebirthButton", windowRect, "[Lakukan Rebirth -> Pulau Baru]",
            new Vector2(1f, 1f), new Vector2(-32f, -168f), new Vector2(360f, 52f), Green, GreenInk, out rebirthImage);
        rebirthButton.onClick.AddListener(OnRebirthClicked);
        reasonText = CreateText("Reason", windowRect, "", 15f, FontStyles.Italic, Muted,
            new Vector2(1f, 1f), new Vector2(-32f, -224f), new Vector2(360f, 36f), TextAlignmentOptions.TopRight);

        CreateText("PerkHeading", windowRect, "Perk permanen Kredit Karbon", 20f, FontStyles.Bold, Green,
            new Vector2(0f, 1f), new Vector2(32f, -236f), new Vector2(640f, 32f), TextAlignmentOptions.MidlineLeft);

        for (int i = 0; i < PrestigeManager.PerkCount; i++)
        {
            int column = i % 3;
            int row = i / 3;
            float x = 32f + column * 372f;
            float y = -280f - row * 250f;
            CreatePerkCard(windowRect, i, new Vector2(x, y));
        }

        panelRoot.SetActive(false);
    }

    void CreatePerkCard(RectTransform parent, int index, Vector2 position)
    {
        PrestigePerk perk = (PrestigePerk)index;
        GameObject card = CreateImage("Perk_" + index, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Card);
        RectTransform rect = card.GetComponent<RectTransform>();
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(356f, 234f);

        CreateText("Name", rect, PrestigeManager.PerkTitle(perk), 20f, FontStyles.Bold, Ink,
            new Vector2(0f, 1f), new Vector2(18f, -16f), new Vector2(320f, 30f), TextAlignmentOptions.MidlineLeft);
        perkBody[index] = CreateText("Body", rect, "", 16f, FontStyles.Normal, Muted,
            new Vector2(0f, 1f), new Vector2(18f, -52f), new Vector2(320f, 110f), TextAlignmentOptions.TopLeft);
        perkButtons[index] = CreateButton("Buy", rect, "[Beli Perk]",
            new Vector2(0f, 0f), new Vector2(18f, 16f), new Vector2(320f, 44f), Green, GreenInk, out perkButtonImages[index]);
        RectTransform buttonRect = perkButtons[index].GetComponent<RectTransform>();
        buttonRect.pivot = new Vector2(0f, 0f);
        int captured = index;
        perkButtons[index].onClick.AddListener(() => OnBuyPerk((PrestigePerk)captured));
    }

    void Refresh()
    {
        PrestigeManager prestige = PrestigeManager.Instance;
        if (prestige == null || summaryText == null) return;

        summaryText.text =
            $"Pulau saat ini: <b>Pulau #{prestige.IslandNumber}</b>    Jumlah Rebirth: <b>{prestige.RebirthCount}</b>\n" +
            $"Kredit Karbon: <b>{prestige.CarbonCredits}</b>    Poin Riset: <b>{prestige.PrestigeResearchPoints}</b>";
        scaleText.text =
            $"Skala pulau baru  |  Harga x{prestige.PriceScale:0.00}  |  Frekuensi bencana x{prestige.DisasterFrequencyScale:0.00}  |  Permintaan daya x{prestige.PowerDemandScale:0.00}";

        TycoonManager tycoon = TycoonManager.Instance;
        float elapsed = tycoon != null ? tycoon.ElapsedSeconds : 0f;
        int credits = prestige.EstimateCarbonCredits(elapsed, prestige.AverageStars, prestige.TotalCO2AvoidedKg);
        int points = prestige.EstimateResearchPoints();
        rewardText.text =
            $"Estimasi hadiah Rebirth\n<b>+{credits} Kredit Karbon</b>    <b>+{points} Poin Riset</b>";

        bool ready = prestige.CanRebirth(out string reason);
        reasonText.text = reason;
        reasonText.color = ready ? Green : Muted;
        rebirthButton.interactable = ready;
        rebirthImage.color = ready ? Green : new Color(0.16f, 0.24f, 0.22f, 1f);
        TMP_Text rebirthLabel = rebirthButton.GetComponentInChildren<TMP_Text>();
        if (rebirthLabel != null)
            rebirthLabel.color = ready ? GreenInk : Muted;

        for (int i = 0; i < PrestigeManager.PerkCount; i++)
        {
            PrestigePerk perk = (PrestigePerk)i;
            int level = prestige.GetPerkLevel(perk);
            int cost = prestige.NextPerkCost(perk);
            string costLine = level >= PrestigeManager.MaxPerkLevel
                ? "Level maksimal"
                : $"Biaya berikutnya: {cost} Kredit Karbon";
            perkBody[i].text = $"Level {level}/{PrestigeManager.MaxPerkLevel}\n{PrestigeManager.PerkEffect(perk)}\n{costLine}";
            bool canBuy = cost > 0 && prestige.CarbonCredits >= cost;
            perkButtons[i].interactable = canBuy;
            perkButtonImages[i].color = canBuy ? Green : new Color(0.16f, 0.24f, 0.22f, 1f);
            TMP_Text label = perkButtons[i].GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = level >= PrestigeManager.MaxPerkLevel ? "[MAKS]" : "[Beli Perk]";
                label.color = canBuy ? GreenInk : Muted;
            }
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

    GameObject CreateImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin;
        Image image = go.GetComponent<Image>();
        image.color = color;
        return go;
    }

    TMP_Text CreateText(
        string name, RectTransform parent, string text, float size, FontStyles style, Color color,
        Vector2 anchor, Vector2 position, Vector2 box, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = box;
        TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) label.font = uiFont;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = align;
        label.enableWordWrapping = true;
        label.raycastTarget = false;
        return label;
    }

    Button CreateButton(
        string name, RectTransform parent, string caption, Vector2 anchor, Vector2 position, Vector2 size,
        Color background, Color ink, out Image image)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        image = go.GetComponent<Image>();
        image.color = background;
        Button button = go.GetComponent<Button>();
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        ColorBlock colors = button.colors;
        colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.55f);
        colors.fadeDuration = 0.06f;
        button.colors = colors;
        CreateText("Label", rect, caption, 16f, FontStyles.Bold, ink,
            new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAlignmentOptions.Center);
        return button;
    }
}
