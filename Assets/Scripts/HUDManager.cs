using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

public class HUDManager : MonoBehaviour
{
    [Header("HUD Atas")]
    public TMP_Text coinsText;
    public TMP_Text incomeText;
    public TMP_Text energyPercentText;
    public Slider energySlider;
    public Image[] energySegments;
    public Color segmentOnColor = new Color(0.24f, 0.86f, 0.52f);
    public Color segmentOffColor = new Color(1f, 1f, 1f, 0.12f);
    public TMP_Text objectiveText;

    [Header("Panel Cuaca & Waktu Realtime")]
    public TMP_Text weatherText;

    [Header("Level & XP")]
    public TMP_Text levelText;
    public RectTransform xpFill;

    [Header("Toast Edukasi SDG 7")]
    public GameObject toastPanel;
    public TMP_Text toastText;
    public float toastDuration = 4.5f;

    [Header("UI Interaksi Perbaikan Pembangkit")]
    public GameObject repairPromptPanel;
    public TMP_Text repairPromptText;
    public Image repairProgressFill;

    [Header("Banner Peringatan Bencana")]
    public GameObject disasterAlertPanel;
    public TMP_Text disasterAlertText;

    [Header("Layar Finish / Victory")]
    public GameObject victoryPanel;
    public TMP_Text victorySummaryText;
    public float victoryDelay = 2.0f;
    public GameObject completedBadge;

    private Coroutine toastRoutine;
    private Coroutine disasterRoutine;
    private int lastCoins = int.MinValue;
    private Coroutine coinPunch;
    private Vector2? toastHome;
    private PlayerProgressionManager progression;
    private TMP_Text statusText;
    private Coroutine statusRoutine;
    private bool hasWeatherSnapshot;
    private Vector3 lastWeatherMultipliers;
    private GameObject compassPanel;
    private TMP_Text compassText;
    private float compassYaw;
    private int compassSector = -1;
    private static readonly string[] CompassDirections =
    {
        "UTARA (U)", "TIMUR LAUT (TL)", "TIMUR (T)", "TENGGARA (TG)",
        "SELATAN (S)", "BARAT DAYA (BD)", "BARAT (B)", "BARAT LAUT (BL)"
    };

    private Image[] victoryStars;
    private Button nextStageButton;
    private GameObject controlsHintObj;

    public bool IsVictoryOpen => victoryPanel != null && victoryPanel.activeSelf;

    void Start()
    {
        ThemeUI.EnsureAssets();
        RestyleExistingHudCards();
        BuildQuickActionsBar();
        BuildThemedVictoryPanel();

        if (toastPanel != null) toastPanel.SetActive(false);
        if (completedBadge != null)
            completedBadge.SetActive(TycoonManager.Instance != null && TycoonManager.Instance.IsCompleted);

        controlsHintObj = transform.Find("ControlsHint")?.gameObject;
        RefreshHintVisibility();
        GameSettings.OnSettingsChanged += RefreshHintVisibility;
        GetComponent<HomeScreenManager>()?.RefreshCacheAfterHudBuild();
        if (repairPromptPanel != null) repairPromptPanel.SetActive(false);
        if (disasterAlertPanel != null) disasterAlertPanel.SetActive(false);
        EnsureDynamicHudPanels();
        EnsureProgressionHud();
        progression = PlayerProgressionManager.Instance;
        if (progression != null)
        {
            progression.OnProgressionChanged += RefreshProgression;
            progression.OnLevelUp += ShowLevelUp;
            RefreshProgression();
        }
    }

    internal void RefreshHintVisibility()
    {
        if (controlsHintObj != null)
            controlsHintObj.SetActive(GameSettings.ShowHints && !HomeScreenManager.IsAtHome);
    }

    void RestyleExistingHudCards()
    {
        string[] cardNames = { "CoinCard", "ProgressCard", "MissionPill", "WeatherCard", "ControlsHint" };
        for (int i = 0; i < cardNames.Length; i++)
        {
            var t = transform.Find(cardNames[i]);
            if (t == null) continue;
            var img = t.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = ThemeUI.CardSprite;
                img.type = Image.Type.Sliced;
                img.color = ThemeUI.ActivePanelColor;
            }
            foreach (var txt in t.GetComponentsInChildren<TMP_Text>(true))
            {
                if (txt.gameObject.name == "MissionTagText" || txt.gameObject.name == "CoinGlyph") continue;
                bool isKicker = txt.gameObject.name.Contains("Kicker") || txt.gameObject.name.Contains("Hint");
                txt.color = isKicker ? ThemeUI.Colors.TextMuted : ThemeUI.ActiveTextColor;
            }
        }

        if (objectiveText != null && objectiveText.transform.parent is RectTransform mission && mission.name == "MissionPill")
        {
            mission.anchorMin = mission.anchorMax = mission.pivot = new Vector2(0f, 1f);
            mission.anchoredPosition = new Vector2(28f, -170f);
            mission.sizeDelta = new Vector2(330f, 122f);
            var textRect = objectiveText.rectTransform;
            textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0f, 1f);
            textRect.anchoredPosition = new Vector2(16f, -50f);
            textRect.sizeDelta = new Vector2(298f, 64f);
            objectiveText.alignment = TextAlignmentOptions.TopLeft;
            objectiveText.enableAutoSizing = true;
            objectiveText.fontSizeMin = 13f;
            objectiveText.fontSizeMax = 17f;
            if (mission.Find("MissionTag") is RectTransform tag)
            {
                tag.anchorMin = tag.anchorMax = tag.pivot = new Vector2(0f, 1f);
                tag.anchoredPosition = new Vector2(16f, -12f);
            }
        }

        if (energySegments != null)
        {
            segmentOnColor = ThemeUI.Colors.BtnNormal;
            segmentOffColor = new Color(0.79f, 0.67f, 0.39f, 0.65f);
        }

        if (toastPanel != null)
        {
            var tImg = toastPanel.GetComponent<Image>();
            if (tImg != null)
            {
                tImg.sprite = ThemeUI.CardSprite;
                tImg.type = Image.Type.Sliced;
                tImg.color = ThemeUI.Colors.ToastBg;
            }

            var accent = toastPanel.transform.Find("ToastAccent");
            if (accent != null)
                accent.gameObject.SetActive(false);

            var ribbon = toastPanel.transform.Find("ToastRibbon");
            if (ribbon != null)
            {
                var rImg = ribbon.GetComponent<Image>();
                if (rImg != null) rImg.color = ThemeUI.Colors.ToastKicker;
                var rKicker = ribbon.Find("ToastKicker")?.GetComponent<TMP_Text>();
                if (rKicker != null)
                {
                    rKicker.color = ThemeUI.Colors.TextDark;
                    var rShadow = rKicker.GetComponent<Shadow>();
                    if (rShadow != null) Destroy(rShadow);
                }
            }
            else
            {
                var kicker = toastPanel.transform.Find("ToastKicker")?.GetComponent<TMP_Text>();
                if (kicker != null)
                {
                    kicker.color = ThemeUI.Colors.ToastKicker;
                    ThemeUI.AddTextShadow(kicker, ThemeUI.Colors.ToastTextShadow);
                }
            }

            if (toastText != null)
            {
                toastText.color = ThemeUI.Colors.ToastText;
                ThemeUI.AddTextShadow(toastText, ThemeUI.Colors.ToastTextShadow);
            }
        }
    }

    void BuildQuickActionsBar()
    {
        var bar = ThemeUI.CreateCard("QuickActionsBar", transform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(460f, 54f), false);
        bar.pivot = new Vector2(0.5f, 0f);

        var b1 = ThemeUI.CreateGlossyButton("BtnQuickUpgrade", bar, "UPGRADE", new Vector2(0f, 0.5f), new Vector2(12f, 0f),
            new Vector2(142f, 38f), ThemeUI.ButtonRole.Primary, () => FeatureUIManager.Instance?.OpenUpgrades(), 14f);
        b1.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);

        ThemeUI.CreateGlossyButton("BtnQuickMission", bar, "LOG MISI", new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(130f, 38f), ThemeUI.ButtonRole.Secondary, () => FeatureUIManager.Instance?.OpenMissionLog(), 14f);

        var b3 = ThemeUI.CreateGlossyButton("BtnQuickSave", bar, "SAVE (F5)", new Vector2(1f, 0.5f), new Vector2(-12f, 0f),
            new Vector2(136f, 38f), ThemeUI.ButtonRole.Secondary, () => GameProgressManager.Instance?.QuickSave(), 14f);
        b3.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

        if (HomeScreenManager.IsAtHome)
            bar.gameObject.SetActive(false);
    }

    void BuildThemedVictoryPanel()
    {
        var existing = transform.Find("VictoryPanel");
        if (existing != null)
        {
            existing.gameObject.SetActive(false);
            Destroy(existing.gameObject);
        }

        var overlay = ThemeUI.CreateOverlay("VictoryPanel", transform, ThemeUI.Colors.OverlayDim, true);
        victoryPanel = overlay.gameObject;

        var card = ThemeUI.CreateRibbonCard("VictoryCard", overlay, "LEVEL COMPLETE", new Vector2(640f, 540f), 320f, null);

        // Display the earned rating with sprite icons.
        victoryStars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            float size = i == 1 ? 92f : 74f;
            float yOff = i == 1 ? -76f : -88f;
            victoryStars[i] = ThemeUI.CreateIcon($"Star_{i}", card, ThemeIcons.IconKind.Star, ThemeUI.Colors.GoldStar,
                new Vector2(0.5f, 1f), new Vector2((i - 1) * 108f, yOff), new Vector2(size, size));
            victoryStars[i].rectTransform.pivot = new Vector2(0.5f, 1f);

            var outline = victoryStars[i].gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.24f, 0.16f, 0.04f, 1f); // Dark brown outline (or ThemeUI.Colors.TextDark)
            outline.effectDistance = new Vector2(0.5f, -0.5f);         // Outline thickness
        }

        var summaryBox = ThemeUI.CreateCard("SummaryBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(540f, 174f), true);
        victorySummaryText = ThemeUI.CreateLabel("VictorySummaryText", summaryBox, "", 19f, FontStyles.Normal, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.TopLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(492f, 146f));
        victorySummaryText.lineSpacing = 8f;

        // Home, replay, explore, and next stage actions.
        ThemeUI.CreateIconButton("BtnVictoryHome", card, ThemeIcons.IconKind.Home, new Vector2(0.5f, 0f),
            new Vector2(-210f, 34f), 62f, ThemeUI.ButtonRole.Secondary, () => HomeScreenManager.ExitToHomeScreen()).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        var exploreBtn = ThemeUI.CreateGlossyButton("ExploreButton", card, "JELAJAHI", new Vector2(0.5f, 0f),
            new Vector2(-74f, 34f), new Vector2(158f, 58f), ThemeUI.ButtonRole.Secondary, ContinueExploring, 17f);
        exploreBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        var replayBtn = ThemeUI.CreateGlossyButton("RestartButton", card, "ULANGI", new Vector2(0.5f, 0f),
            new Vector2(98f, 34f), new Vector2(146f, 58f), ThemeUI.ButtonRole.Secondary, RestartGame, 17f);
        replayBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        nextStageButton = ThemeUI.CreateIconButton("BtnNextStage", card, ThemeIcons.IconKind.Play, new Vector2(0.5f, 0f),
            new Vector2(218f, 34f), 62f, ThemeUI.ButtonRole.Primary, StartNextStage);
        nextStageButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        victoryPanel.SetActive(false);
    }

    void Update()
    {
        if (compassPanel == null) return;

        Camera camera = HomeScreenManager.IsAtHome ? null : Camera.main;
        bool visible = camera != null;
        if (compassPanel.activeSelf != visible)
            compassPanel.SetActive(visible);
        if (!visible)
        {
            compassSector = -1;
            return;
        }

        float yaw = camera.transform.eulerAngles.y;
        compassYaw = compassSector < 0
            ? yaw
            : Mathf.LerpAngle(compassYaw, yaw, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        int sector = Mathf.FloorToInt(Mathf.Repeat(compassYaw + 22.5f, 360f) / 45f);
        if (sector == compassSector) return;
        compassSector = sector;
        compassText.text = CompassDirections[sector];
    }

    void EnsureProgressionHud()
    {
        Transform parent = weatherText != null ? weatherText.transform.parent : transform;
        Vector2 anchor = parent == transform ? Vector2.one : new Vector2(1f, 0f);
        float top = parent == transform ? -145f : -8f;

        if (levelText == null || xpFill == null)
        {
            var card = ThemeUI.CreateCard("LevelCard", parent, anchor, new Vector2(-22f, top), new Vector2(238f, 55f), false);
            card.pivot = Vector2.one;
            levelText = CreateProgressionLabel("LevelText", card, new Vector2(-14f, -5f), new Vector2(210f, 29f));
            var track = CreateProgressionRect("XPTrack", card, Vector2.one, new Vector2(-14f, -38f), new Vector2(210f, 6f));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = ThemeUI.Colors.StarOff;
            trackImage.raycastTarget = false;

            var fill = new GameObject("XPFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fill.rectTransform.SetParent(track, false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            fill.color = segmentOnColor;
            fill.raycastTarget = false;
            xpFill = fill.rectTransform;
        }
        statusText = CreateProgressionLabel("ToastStatus", parent, new Vector2(-22f, top - 63f), new Vector2(340f, 36f), anchor);
        statusText.color = ThemeUI.Colors.TextWhite;
        ThemeUI.AddTextShadow(statusText);
        statusText.gameObject.SetActive(false);
    }

    static RectTransform CreateProgressionRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    TMP_Text CreateProgressionLabel(string name, Transform parent, Vector2 position, Vector2 size, Vector2? anchor = null)
    {
        var rect = CreateProgressionRect(name, parent, anchor ?? Vector2.one, position, size);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (coinsText != null) label.font = coinsText.font;
        label.fontSize = 17f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.MidlineRight;
        label.color = ThemeUI.ActiveTextColor;
        label.raycastTarget = false;
        return label;
    }

    void RefreshProgression()
    {
        int requiredXP = progression.RequiredXP;
        levelText.text = $"Level {progression.Level}   |   {progression.CurrentXP}/{requiredXP} XP";
        xpFill.anchorMax = new Vector2(Mathf.Clamp01((float)progression.CurrentXP / requiredXP), 1f);
    }

    void ShowLevelUp(int level) => ShowStatusToast($"Naik ke Level {level}!", 2.5f);

    void ShowStatusToast(string message, float duration)
    {
        if (!isActiveAndEnabled || HomeScreenManager.IsAtHome || statusText == null) return;
        if (statusRoutine != null) StopCoroutine(statusRoutine);
        statusRoutine = StartCoroutine(StatusToastCoroutine(message, duration));
    }

    IEnumerator StatusToastCoroutine(string message, float duration)
    {
        statusText.text = message;
        statusText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(duration);
        statusText.gameObject.SetActive(false);
        statusRoutine = null;
    }

    void EnsureDynamicHudPanels()
    {
        TMP_FontAsset sharedFont = coinsText != null ? coinsText.font : TMP_Settings.defaultFontAsset;
        if (compassPanel == null)
        {
            Transform coinCard = transform.Find("CoinCard");
            compassPanel = new GameObject("CompassPanel", typeof(RectTransform), typeof(Image));
            RectTransform rect = compassPanel.GetComponent<RectTransform>();
            if (coinCard != null)
            {
                rect.SetParent(coinCard, false);
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.56f);
                rect.pivot = new Vector2(1f, 0.5f);
                rect.anchoredPosition = new Vector2(-14f, 0f);
                rect.sizeDelta = new Vector2(142f, 30f);
            }
            else
            {
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -18f);
                rect.sizeDelta = new Vector2(160f, 26f);
            }

            Image background = compassPanel.GetComponent<Image>();
            background.color = new Color(0.14f, 0.19f, 0.22f, 0.90f);
            background.raycastTarget = false;

            GameObject label = new GameObject("CompassText", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(4f, 0f);
            labelRect.offsetMax = new Vector2(-4f, 0f);
            compassText = label.GetComponent<TMP_Text>();
            if (sharedFont != null) compassText.font = sharedFont;
            compassText.fontSize = 13.5f;
            compassText.fontStyle = FontStyles.Bold;
            compassText.alignment = TextAlignmentOptions.Center;
            compassText.color = new Color(0.92f, 0.98f, 1f);
            compassText.raycastTarget = false;
            compassPanel.SetActive(false);
        }

        // 1. Prompt Interaksi Perbaikan Pembangkit ([E] Perbaiki)
        if (repairPromptPanel == null)
        {
            Transform existing = transform.Find("RepairPromptPanel");
            if (existing != null)
            {
                repairPromptPanel = existing.gameObject;
                Transform txtT = existing.Find("RepairPromptText");
                if (txtT != null) repairPromptText = txtT.GetComponent<TMP_Text>();
                Transform fillT = existing.Find("RepairBarBg/RepairBarFill");
                if (fillT != null) repairProgressFill = fillT.GetComponent<Image>();
            }
            else
            {
                GameObject panel = new GameObject("RepairPromptPanel", typeof(RectTransform), typeof(Image));
                RectTransform rt = panel.GetComponent<RectTransform>();
                rt.SetParent(transform, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 240f);
                rt.sizeDelta = new Vector2(540f, 96f);

                Image bg = panel.GetComponent<Image>();
                bg.color = new Color(0.14f, 0.06f, 0.08f, 0.94f);
                bg.raycastTarget = true;

                // Tombol tahan via mouse juga didukung selain tombol keyboard E
                EventTrigger trigger = panel.AddComponent<EventTrigger>();
                var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                downEntry.callback.AddListener(_ => { var p = FindObjectOfType<PlayerController>(); if (p != null) p.SetUiRepairHeld(true); });
                var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                upEntry.callback.AddListener(_ => { var p = FindObjectOfType<PlayerController>(); if (p != null) p.SetUiRepairHeld(false); });
                trigger.triggers.Add(downEntry);
                trigger.triggers.Add(upEntry);

                GameObject txtGo = new GameObject("RepairPromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.SetParent(rt, false);
                txtRt.anchorMin = txtRt.anchorMax = txtRt.pivot = new Vector2(0.5f, 1f);
                txtRt.anchoredPosition = new Vector2(0f, -14f);
                txtRt.sizeDelta = new Vector2(500f, 38f);
                TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
                if (sharedFont != null) tmp.font = sharedFont;
                tmp.fontSize = 20f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.raycastTarget = false;
                repairPromptText = tmp;

                GameObject barBg = new GameObject("RepairBarBg", typeof(RectTransform), typeof(Image));
                RectTransform barBgRt = barBg.GetComponent<RectTransform>();
                barBgRt.SetParent(rt, false);
                barBgRt.anchorMin = barBgRt.anchorMax = barBgRt.pivot = new Vector2(0.5f, 0f);
                barBgRt.anchoredPosition = new Vector2(0f, 18f);
                barBgRt.sizeDelta = new Vector2(460f, 18f);
                barBg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.16f);

                GameObject barFill = new GameObject("RepairBarFill", typeof(RectTransform), typeof(Image));
                RectTransform fillRt = barFill.GetComponent<RectTransform>();
                fillRt.SetParent(barBgRt, false);
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = new Vector2(0f, 1f);
                fillRt.pivot = new Vector2(0f, 0.5f);
                fillRt.sizeDelta = Vector2.zero;
                Image fillImg = barFill.GetComponent<Image>();
                fillImg.color = new Color(0.24f, 0.90f, 0.52f);
                repairProgressFill = fillImg;

                repairPromptPanel = panel;
                repairPromptPanel.SetActive(false);
            }
        }

        // 2. Banner Peringatan Bencana (Tornado / Gempa Bumi)
        if (disasterAlertPanel == null)
        {
            Transform existing = transform.Find("DisasterAlertPanel");
            if (existing != null)
            {
                disasterAlertPanel = existing.gameObject;
                Transform txtT = existing.Find("DisasterAlertText");
                if (txtT != null) disasterAlertText = txtT.GetComponent<TMP_Text>();
            }
            else
            {
                GameObject panel = new GameObject("DisasterAlertPanel", typeof(RectTransform), typeof(Image));
                RectTransform rt = panel.GetComponent<RectTransform>();
                rt.SetParent(transform, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -216f);
                rt.sizeDelta = new Vector2(820f, 64f);
                Image bg = panel.GetComponent<Image>();
                bg.color = new Color(0.58f, 0.10f, 0.10f, 0.94f);
                bg.raycastTarget = false;

                GameObject txtGo = new GameObject("DisasterAlertText", typeof(RectTransform), typeof(TextMeshProUGUI));
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.SetParent(rt, false);
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(20f, 6f);
                txtRt.offsetMax = new Vector2(-20f, -6f);
                TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
                if (sharedFont != null) tmp.font = sharedFont;
                tmp.fontSize = 19f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(1f, 0.95f, 0.92f);
                tmp.raycastTarget = false;
                disasterAlertText = tmp;

                disasterAlertPanel = panel;
                disasterAlertPanel.SetActive(false);
            }
        }
    }

    public void UpdateRepairPrompt(bool visible, string plantName, float progress01)
    {
        EnsureDynamicHudPanels();
        if (repairPromptPanel == null) return;

        if (repairPromptPanel.activeSelf != visible)
            repairPromptPanel.SetActive(visible);

        if (!visible) return;

        if (repairPromptText != null)
        {
            int pct = Mathf.RoundToInt(progress01 * 100f);
            repairPromptText.text = progress01 > 0.01f
                ? $"Memperbaiki <b><color=#FFE066>{plantName}</color></b>... ({pct}%)"
                : $"Tahan <b><color=#80FFAA>[E]</color></b> untuk Memperbaiki <b><color=#FF9999>{plantName}</color></b>";
        }

        if (repairProgressFill != null)
        {
            RectTransform fillRt = repairProgressFill.rectTransform;
            fillRt.anchorMax = new Vector2(Mathf.Clamp01(progress01), 1f);
        }
    }

    public void ShowDisasterAlert(string message, float duration = 6.5f)
    {
        EnsureDynamicHudPanels();
        if (disasterAlertPanel == null || disasterAlertText == null || !isActiveAndEnabled) return;
        if (disasterRoutine != null) StopCoroutine(disasterRoutine);
        disasterRoutine = StartCoroutine(DisasterBannerCoroutine(message, duration));
    }

    IEnumerator DisasterBannerCoroutine(string message, float duration)
    {
        disasterAlertText.text = message;
        disasterAlertPanel.SetActive(true);
        Image bg = disasterAlertPanel.GetComponent<Image>();
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            if (bg != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 7f);
                bg.color = Color.Lerp(new Color(0.45f, 0.07f, 0.08f, 0.92f), new Color(0.78f, 0.14f, 0.12f, 0.96f), pulse);
            }
            yield return null;
        }
        disasterAlertPanel.SetActive(false);
        disasterRoutine = null;
    }

    public void RefreshAll(int coins, int incomePerTick, float cleanPercent, int built, int total)
    {
        if (coinsText != null)
        {
            coinsText.text = coins.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));
            if (lastCoins != int.MinValue && coins != lastCoins && isActiveAndEnabled)
            {
                if (coinPunch != null) StopCoroutine(coinPunch);
                coinPunch = StartCoroutine(Punch(coinsText.rectTransform, coins > lastCoins));
            }
            lastCoins = coins;
        }

        if (incomeText != null)
        {
            if (TycoonManager.Instance != null && TycoonManager.Instance.IsCompleted)
                incomeText.text = "100% ENERGI BERSIH";
            else
                incomeText.text = incomePerTick > 0
                    ? $"<color=#1C4F12>+{incomePerTick}</color> EcoCoin / 2 dtk"
                    : "<color=#755E38>Belum ada pendapatan</color>";
        }

        if (energyPercentText != null)
            energyPercentText.text = $"{Mathf.RoundToInt(cleanPercent)}%  <size=60%><color=#755E38>{built}/{total} pembangkit</color></size>";

        if (energySlider != null)
            energySlider.value = cleanPercent / 100f;

        if (energySegments != null)
            for (int i = 0; i < energySegments.Length; i++)
                if (energySegments[i] != null)
                    energySegments[i].color = i < built ? segmentOnColor : segmentOffColor;
    }

    IEnumerator Punch(RectTransform target, bool gain)
    {
        var baseColor = ThemeUI.ActiveTextColor;
        var flash = gain ? ThemeUI.Colors.GreenDark : ThemeUI.Colors.ErrorRed;
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / 0.25f;
            target.localScale = Vector3.one * (1f + 0.18f * k);
            coinsText.color = Color.Lerp(baseColor, flash, k);
            yield return null;
        }
        target.localScale = Vector3.one;
        coinsText.color = baseColor;
    }

    public void SetObjectiveText(string text)
    {
        if (objectiveText != null)
            objectiveText.text = text;
    }

    public void UpdateWeatherDisplay(
        string location, float windMs, float radWm2, float cloudPercent,
        float solarMult, float windMult, bool isOnline,
        float tempC = 28f, string conditionLabel = "Cerah Berawan", string timeLabel = "", bool isNight = false)
    {
        UpdateWeatherDisplay(location, windMs, radWm2, cloudPercent, solarMult, windMult, 1f,
            isOnline, tempC, conditionLabel, timeLabel, isNight);
    }

    public void UpdateWeatherDisplay(
        string location, float windMs, float radWm2, float cloudPercent,
        float solarMult, float windMult, float rainMult, bool isOnline,
        float tempC = 28f, string conditionLabel = "Cerah Berawan", string timeLabel = "", bool isNight = false)
    {
        if (weatherText == null) return;

        if (hasWeatherSnapshot && (Mathf.Abs(solarMult - lastWeatherMultipliers.x) >= 0.08f ||
            Mathf.Abs(windMult - lastWeatherMultipliers.y) >= 0.08f ||
            Mathf.Abs(rainMult - lastWeatherMultipliers.z) >= 0.08f))
        {
            ShowStatusToast("Pengali cuaca berubah.", 2f);
        }
        hasWeatherSnapshot = true;
        lastWeatherMultipliers = new Vector3(solarMult, windMult, rainMult);

        if (string.IsNullOrEmpty(timeLabel))
        {
            timeLabel = System.DateTime.Now.ToString("HH:mm") + (isNight ? " | Malam" : " | Siang");
        }

        string status = isOnline
            ? "<color=#1C4F12>LIVE</color>"
            : "<color=#9A5800>CACHE/OFFLINE</color>";

        string timeIcon = isNight ? "MALAM" : "SIANG";
        weatherText.enableAutoSizing = true;
        weatherText.fontSizeMin = 13f;
        weatherText.fontSizeMax = 18.5f;

        weatherText.text =
            $"<size=78%><color=#755E38>{location.ToUpperInvariant()}</color>  {status}  <color=#755E38>{timeLabel} ({timeIcon})</color></size>\n" +
            $"<b>{conditionLabel}</b> ({tempC:F0} C)  |  Radiasi <b>{radWm2:F0}</b> W/m2  |  Angin <b>{windMs:F1}</b> m/s\n" +
            $"<size=82%><color=#755E38>Awan {cloudPercent:F0}%  |  Efisiensi</color> Surya <color={MultColor(solarMult)}>x{solarMult:F2}</color> | Angin <color={MultColor(windMult)}>x{windMult:F2}</color> | Hujan <color={MultColor(rainMult)}>x{rainMult:F2}</color></size>";
    }

    static string MultColor(float m) => m >= 1.0f ? "#1C4F12" : (m >= 0.9f ? "#9A5800" : "#C72B23");

    public void ShowEducationToast(string message)
    {
        if (toastPanel == null || toastText == null || !isActiveAndEnabled) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastCoroutine(message));
    }

    internal void ShowAssemblyResult(int stars, int finalOutput)
    {
        ShowStatusToast($"Rakit selesai | {stars}/3 Bintang | +{finalOutput} EcoCoin/2dtk", 3.5f);
    }

    void OnDisable()
    {
        if (statusRoutine != null) StopCoroutine(statusRoutine);
        statusRoutine = null;
        if (statusText != null) statusText.gameObject.SetActive(false);
        toastRoutine = null;
        if (toastPanel == null) return;
        if (toastHome.HasValue) ((RectTransform)toastPanel.transform).anchoredPosition = toastHome.Value;
        toastPanel.SetActive(false);
    }

    void OnDestroy()
    {
        GameSettings.OnSettingsChanged -= RefreshHintVisibility;
        if (progression == null) return;
        progression.OnProgressionChanged -= RefreshProgression;
        progression.OnLevelUp -= ShowLevelUp;
    }

    IEnumerator ToastCoroutine(string message)
    {
        var rt = (RectTransform)toastPanel.transform;
        if (!toastHome.HasValue) toastHome = rt.anchoredPosition;
        Vector2 home = toastHome.Value;
        toastText.text = message;
        toastPanel.SetActive(true);
        var group = toastPanel.GetComponent<CanvasGroup>();
        yield return Fade(group, rt, home, 0f, 1f);
        yield return new WaitForSecondsRealtime(toastDuration);
        yield return Fade(group, rt, home, 1f, 0f);
        rt.anchoredPosition = home;
        toastPanel.SetActive(false);
        toastRoutine = null;
    }

    IEnumerator Fade(CanvasGroup group, RectTransform rt, Vector2 home, float from, float to)
    {
        if (group == null) yield break;
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(from, to, t / 0.3f);
            group.alpha = k;
            rt.anchoredPosition = home + Vector2.down * 24f * (1f - k);
            yield return null;
        }
        group.alpha = to;
        rt.anchoredPosition = home;
    }

    public void ShowVictoryPanel(int finalCoins, int finalIncome, float elapsedSeconds = 0f, int stars = 3)
    {
        if (victoryPanel == null) return;
        StartCoroutine(ShowVictoryAfterDelay(finalCoins, finalIncome, elapsedSeconds, stars));
    }

    IEnumerator ShowVictoryAfterDelay(int finalCoins, int finalIncome, float elapsedSeconds, int stars)
    {
        yield return new WaitForSecondsRealtime(victoryDelay);
        while (PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay || FeatureUIManager.IsPhaseOverlayOpen)
            yield return null;

        var player = FindObjectOfType<PlayerController>();
        if (player != null) player.SetInputEnabled(false);

        if (repairPromptPanel != null) repairPromptPanel.SetActive(false);
        if (disasterAlertPanel != null) disasterAlertPanel.SetActive(false);

        victoryPanel.SetActive(true);
        victoryPanel.transform.SetAsLastSibling();

        ConfettiCelebration confetti = FindObjectOfType<ConfettiCelebration>();
        if (confetti != null)
        {
            confetti.PlayCelebration();
        }

        // Animasi pop-in halus kartu Finish UI
        Transform card = victoryPanel.transform.Find("VictoryCard");
        if (card != null)
        {
            for (float t = 0f; t < 0.28f; t += Time.unscaledDeltaTime)
            {
                float s = Mathf.SmoothStep(0.82f, 1f, t / 0.28f);
                card.localScale = Vector3.one * s;
                yield return null;
            }
            card.localScale = Vector3.one;
        }

        if (victoryStars != null)
        {
            for (int i = 0; i < victoryStars.Length; i++)
                if (victoryStars[i] != null)
                    victoryStars[i].color = i < stars ? ThemeUI.Colors.GoldStar : ThemeUI.Colors.StarOff;
        }

        var pm = GameProgressManager.Instance;
        if (nextStageButton != null)
        {
            bool hasNext = pm != null && pm.ActiveStageIndex + 1 < GameProgressManager.StageCount;
            nextStageButton.interactable = hasNext && pm.IsStageUnlocked(pm.ActiveStageIndex + 1);
        }

        if (victorySummaryText != null)
        {
            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            string duration = elapsedSeconds > 0f ? $"{mins:00}:{secs:00}" : "-";
            string loc = WeatherService.Instance != null ? WeatherService.Instance.locationName : "Desa";
            string stageTitle = pm != null ? pm.CurrentStage.Title : loc;

            victorySummaryText.text =
                $"<b>100% ENERGI BERSIH</b> | {stageTitle}\n" +
                $"Waktu: <b>{duration}</b> | Bintang: <b>{stars}/3</b> | Lokasi: {loc}\n" +
                $"Pendapatan hijau: <b><color=#1C4F12>+{finalIncome}</color></b> / 2 dtk | Saldo: <b>{finalCoins}</b> EcoCoin\n" +
                "<size=85%>PLTU batu bara padam. Desa memakai surya, angin, mikrohidro, dan gardu pintar (SDG 7).</size>";
        }
    }

    public void ContinueExploring()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (completedBadge != null) completedBadge.SetActive(true);
        ConfettiCelebration confetti = FindObjectOfType<ConfettiCelebration>();
        if (confetti != null) confetti.SetUiConfettiVisible(false);
        var player = FindObjectOfType<PlayerController>();
        if (player != null) player.SetInputEnabled(true);
    }

    public void StartNextStage()
    {
        var pm = GameProgressManager.Instance;
        if (pm == null) return;
        int next = pm.ActiveStageIndex + 1;
        if (next < GameProgressManager.StageCount && pm.IsStageUnlocked(next))
            pm.StartNewGame(next, pm.ActiveDifficulty, pm.ActiveSaveSlot);
    }

    public void RestartGame()
    {
        var pm = GameProgressManager.Instance;
        if (pm != null)
        {
            pm.StartNewGame(pm.ActiveStageIndex, pm.ActiveDifficulty, pm.ActiveSaveSlot);
            return;
        }
        Time.timeScale = 1f;
        HomeScreenManager.SkipHomeOnNextLoad();
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(activeScene.name);
        }
    }
}
