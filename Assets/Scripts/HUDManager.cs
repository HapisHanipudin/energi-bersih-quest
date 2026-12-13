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
    private GameObject carryBannerPanel;
    private Image carryBannerBg;
    private TMP_Text carryBannerText;
    private TMP_Text compassText;
    private TMP_Text compassTargetText;
    private RectTransform compassNeedleRt;
    private RectTransform compassTargetArrowRt;
    private float compassYaw;
    private float targetArrowAngle;
    private bool hasCompassYaw;
    private float compassTargetTimer;
    private bool hasActiveTarget;
    private Vector3 activeTargetPos;
    private string activeTargetLabel;
    private static readonly string[] CompassDirections =
    {
        "UTARA", "TIMUR LAUT", "TIMUR", "TENGGARA",
        "SELATAN", "BARAT DAYA", "BARAT", "BARAT LAUT"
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
            completedBadge.SetActive(false);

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

        if (controlsHintObj != null || transform.Find("ControlsHint") != null)
        {
            RefreshDynamicInputPrompts();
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

    private TMP_Text lblQuickTeleport;
    private TMP_Text lblQuickHelp;
    private TMP_Text lblQuickCodex;
    private TMP_Text lblQuickTech;
    private TMP_Text lblQuickUpgrade;
    private TMP_Text lblQuickMission;
    private TMP_Text lblQuickSave;

    void BuildQuickActionsBar()
    {
        var bar = ThemeUI.CreateCard("QuickActionsBar", transform, new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(828f, 54f), false);
        bar.pivot = new Vector2(1f, 0f);

        float x = 10f;
        const float gap = 6f;
        const float h = 38f;

        var bTele = ThemeUI.CreateGlossyButton("BtnQuickTeleport", bar, "TELEPORT [G]", new Vector2(0f, 0.5f), new Vector2(x, 0f),
            new Vector2(124f, h), ThemeUI.ButtonRole.Primary, () => IslandTeleportUI.EnsureExists()?.Toggle(), 12.5f);
        bTele.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        lblQuickTeleport = bTele.GetComponentInChildren<TMP_Text>();
        x += 124f + gap;

        var bHelp = ThemeUI.CreateGlossyButton("BtnQuickHelp", bar, "PANDUAN [H]", new Vector2(0f, 0.5f), new Vector2(x, 0f),
            new Vector2(118f, h), ThemeUI.ButtonRole.Primary, () => OnboardingUI.EnsureExists()?.Toggle(), 12.5f);
        bHelp.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        lblQuickHelp = bHelp.GetComponentInChildren<TMP_Text>();
        x += 118f + gap;

        var bCodex = ThemeUI.CreateGlossyButton("BtnQuickCodex", bar, "CODEX [Tab]", new Vector2(0f, 0.5f), new Vector2(x, 0f),
            new Vector2(114f, h), ThemeUI.ButtonRole.Primary, () => EnergyCodexUI.EnsureExists()?.Toggle(), 12.5f);
        bCodex.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        lblQuickCodex = bCodex.GetComponentInChildren<TMP_Text>();
        x += 114f + gap;

        var bTech = ThemeUI.CreateGlossyButton("BtnQuickTech", bar, "SKILL [T]", new Vector2(0f, 0.5f), new Vector2(x, 0f),
            new Vector2(104f, h), ThemeUI.ButtonRole.Secondary, () => TechTreeUI.EnsureExists()?.Toggle(), 12.5f);
        bTech.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        lblQuickTech = bTech.GetComponentInChildren<TMP_Text>();
        x += 104f + gap;

        var bUp = ThemeUI.CreateGlossyButton("BtnQuickUpgrade", bar, "UPGRADE [U]", new Vector2(0f, 0.5f), new Vector2(x, 0f),
            new Vector2(118f, h), ThemeUI.ButtonRole.Secondary, () => FeatureUIManager.Instance?.OpenUpgrades(), 12.5f);
        bUp.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        lblQuickUpgrade = bUp.GetComponentInChildren<TMP_Text>();
        x += 118f + gap;

        var bMisi = ThemeUI.CreateGlossyButton("BtnQuickMission", bar, "MISI [J]", new Vector2(0f, 0.5f), new Vector2(x, 0f),
            new Vector2(96f, h), ThemeUI.ButtonRole.Secondary, () => FeatureUIManager.Instance?.OpenMissionLog(), 12.5f);
        bMisi.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        lblQuickMission = bMisi.GetComponentInChildren<TMP_Text>();
        x += 96f + gap;

        var bSave = ThemeUI.CreateGlossyButton("BtnQuickSave", bar, "SAVE [F5]", new Vector2(0f, 0.5f), new Vector2(x, 0f),
            new Vector2(102f, h), ThemeUI.ButtonRole.Secondary, () => GameProgressManager.Instance?.QuickSave(), 12.5f);
        bSave.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        lblQuickSave = bSave.GetComponentInChildren<TMP_Text>();

        GamepadInput.InputModeChanged -= OnInputModeChanged;
        GamepadInput.InputModeChanged += OnInputModeChanged;
        RefreshDynamicInputPrompts();

        if (HomeScreenManager.IsAtHome)
            bar.gameObject.SetActive(false);
    }

    void OnInputModeChanged(bool usingController)
    {
        RefreshDynamicInputPrompts();
    }

    public void RefreshDynamicInputPrompts()
    {
        if (lblQuickTeleport != null) lblQuickTeleport.text = $"TELEPORT {GamepadInput.KeyTeleport}";
        if (lblQuickHelp != null) lblQuickHelp.text = $"PANDUAN {GamepadInput.KeyGuide}";
        if (lblQuickCodex != null) lblQuickCodex.text = $"CODEX {GamepadInput.KeyCodex}";
        if (lblQuickTech != null) lblQuickTech.text = $"SKILL {GamepadInput.KeyTech}";
        if (lblQuickUpgrade != null) lblQuickUpgrade.text = $"UPGRADE {GamepadInput.KeyUpgrade}";
        if (lblQuickMission != null) lblQuickMission.text = $"MISI {GamepadInput.KeyMission}";
        if (lblQuickSave != null) lblQuickSave.text = $"SAVE {GamepadInput.KeySave}";

        Transform hintT = transform.Find("ControlsHint");
        if (hintT is RectTransform hintRt)
        {
            hintRt.anchorMin = hintRt.anchorMax = hintRt.pivot = Vector2.zero;
            hintRt.anchoredPosition = new Vector2(24f, 24f);
            hintRt.sizeDelta = new Vector2(520f, 54f);
            TMP_Text hintTxt = hintT.GetComponentInChildren<TMP_Text>(true);
            if (hintTxt != null)
            {
                hintTxt.rectTransform.sizeDelta = new Vector2(496f, 44f);
                hintTxt.fontSize = 12.5f;
                hintTxt.lineSpacing = 4f;
                hintTxt.color = ThemeUI.Colors.TextDark;
                hintTxt.text =
                    $"<b>{GamepadInput.KeyMove}</b> Gerak · <b>{GamepadInput.KeySprint}</b> Lari · <b>{GamepadInput.KeyJump}</b> Lompat · <b>{GamepadInput.KeyInteract}</b> Interaksi\n" +
                    $"<color=#1C4F12><b>{GamepadInput.KeyCodex}</b></color> Codex · <b>{GamepadInput.KeyTech}</b> Skill · <b>{GamepadInput.KeyTeleport}</b> Teleport · <b>{GamepadInput.KeyMitigation}</b> Mitigasi · <b>{GamepadInput.KeyPause}</b> Jeda";
            }
        }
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

    void UpdateCarryBanner()
    {
        if (carryBannerPanel == null || carryBannerText == null) return;
        AssemblyComponentItem carried = AssemblyComponentItem.CurrentlyCarried;
        bool show = carried != null && !HomeScreenManager.IsAtHome && !PauseMenu.IsPaused && !FeatureUIManager.IsBlockingGameplay;
        if (carryBannerPanel.activeSelf != show)
            carryBannerPanel.SetActive(show);
        if (!show) return;

        bool wrongOrder = carried.ownerSite != null && carried.ownerSite.CurrentStepIndex != carried.stepOrder;
        string dropKey = GamepadInput.IsUsingController ? "[O]" : "[Q]";
        string actKey = GamepadInput.IsUsingController ? "[X]" : "[E]";
        if (carryBannerBg != null)
            carryBannerBg.color = wrongOrder ? new Color(1.00f, 0.88f, 0.72f, 0.98f) : new Color(0.89f, 0.96f, 0.80f, 0.98f);

        if (wrongOrder && carried.ownerSite != null)
        {
            carryBannerText.text =
                $"<color=#A63218><b>Bawa {carried.componentName} · Urutan belum tepat</b></color> · " +
                $"Butuh <b>{carried.ownerSite.GetCurrentExpectedName()}</b> · <b>{actKey}</b> Tukar · <b>{dropKey}</b> Lepas";
        }
        else
        {
            carryBannerText.text =
                $"<color=#1C5E18><b>{carried.componentName}</b></color> · Langkah {carried.stepOrder + 1} · " +
                $"<b>{actKey}</b> Pasang · <b>{dropKey}</b> Lepas";
        }
    }

    void Update()
    {
        UpdateCarryBanner();
        if (compassPanel == null) return;

        Camera camera = HomeScreenManager.IsAtHome ? null : Camera.main;
        bool visible = camera != null;
        if (compassPanel.activeSelf != visible)
            compassPanel.SetActive(visible);
        if (!visible)
        {
            hasCompassYaw = false;
            return;
        }

        float yaw = camera.transform.eulerAngles.y;
        float smooth = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        compassYaw = !hasCompassYaw ? yaw : Mathf.LerpAngle(compassYaw, yaw, smooth);
        hasCompassYaw = true;

        float normYaw = Mathf.Repeat(compassYaw, 360f);
        int sector = Mathf.FloorToInt(Mathf.Repeat(normYaw + 22.5f, 360f) / 45f) % 8;
        int deg = Mathf.RoundToInt(normYaw) % 360;

        // Jarum kompas sungguhan: ujung merah menunjuk Utara sejati relatif terhadap kamera
        if (compassNeedleRt != null)
            compassNeedleRt.localEulerAngles = new Vector3(0f, 0f, compassYaw);

        if (compassText != null)
            compassText.text = $"{CompassDirections[sector]}  <color=#755E38>• {deg:000}°</color>";

        compassTargetTimer -= Time.unscaledDeltaTime;
        if (compassTargetTimer <= 0f)
        {
            compassTargetTimer = 0.25f;
            RefreshCompassObjective(camera.transform.position);
        }

        if (compassTargetArrowRt != null)
        {
            compassTargetArrowRt.gameObject.SetActive(hasActiveTarget);
            if (hasActiveTarget)
            {
                Vector3 origin = TycoonManager.Instance != null && TycoonManager.Instance.playerController != null
                    ? TycoonManager.Instance.playerController.transform.position
                    : camera.transform.position;
                Vector3 toTarget = activeTargetPos - origin;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                if (toTarget.sqrMagnitude > 0.04f)
                {
                    float targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                    float relDeg = Mathf.DeltaAngle(compassYaw, targetYaw);
                    targetArrowAngle = Mathf.LerpAngle(targetArrowAngle, -relDeg, smooth);
                    compassTargetArrowRt.localEulerAngles = new Vector3(0f, 0f, targetArrowAngle);
                }
                if (compassTargetText != null)
                    compassTargetText.text = $"<color=#1C4F12><b>▶ {activeTargetLabel}</b></color>  <color=#755E38>({Mathf.RoundToInt(dist)} m)</color>";
            }
            else if (compassTargetText != null)
            {
                compassTargetText.text = "<color=#1C4F12><b>Desa 100% Energi Bersih!</b></color>";
            }
        }
    }

    void RefreshCompassObjective(Vector3 fallbackPos)
    {
        hasActiveTarget = false;
        activeTargetLabel = "";

        Vector3 origin = TycoonManager.Instance != null && TycoonManager.Instance.playerController != null
            ? TycoonManager.Instance.playerController.transform.position
            : fallbackPos;

        // 1. Prioritas tertinggi: Pembangkit rusak yang harus diperbaiki
        PowerPlantController broken = PowerPlantController.FindNearestBroken(origin, 9999f);
        if (broken != null)
        {
            hasActiveTarget = true;
            activeTargetPos = broken.transform.position;
            activeTargetLabel = "Perbaiki " + broken.plantDisplayName;
            return;
        }

        // 2. Build Site yang sedang aktif dirakit
        if (BuildSiteController.ActiveSite != null && !BuildSiteController.ActiveSite.IsCompleted)
        {
            hasActiveTarget = true;
            activeTargetPos = BuildSiteController.ActiveSite.transform.position;
            activeTargetLabel = "Rakit " + (BuildSiteController.ActiveSite.recipe != null ? BuildSiteController.ActiveSite.recipe.displayName : "Pembangkit");
            return;
        }

        // 3. Misi Pak Kades yang sudah siap diklaim
        if (PakKadesNPC.Instance != null && PakKadesNPC.Instance.HasClaimableQuest())
        {
            hasActiveTarget = true;
            activeTargetPos = PakKadesNPC.Instance.transform.position;
            activeTargetLabel = "Pak Kades · Klaim Misi";
            return;
        }

        // 4. Tapak beli pembangkit terdekat yang belum dibangun
        TycoonBuyPad[] pads = FindObjectsOfType<TycoonBuyPad>();
        float bestDist = float.PositiveInfinity;
        TycoonBuyPad bestPad = null;
        for (int i = 0; i < pads.Length; i++)
        {
            TycoonBuyPad pad = pads[i];
            if (pad == null || pad.IsPurchased || !pad.gameObject.activeInHierarchy) continue;
            float d = Vector3.SqrMagnitude(pad.transform.position - origin);
            if (d < bestDist)
            {
                bestDist = d;
                bestPad = pad;
            }
        }
        if (bestPad != null)
        {
            hasActiveTarget = true;
            activeTargetPos = bestPad.transform.position;
            activeTargetLabel = string.IsNullOrEmpty(bestPad.buildTitle) ? "Tapak Pembangkit" : bestPad.buildTitle;
            return;
        }

        // 5. Fallback ke Pak Kades jika masih ada misi desa
        if (PakKadesNPC.Instance != null)
        {
            hasActiveTarget = true;
            activeTargetPos = PakKadesNPC.Instance.transform.position;
            activeTargetLabel = "Pak Kades";
        }
    }

    void EnsureProgressionHud()
    {
        Transform parent = weatherText != null ? weatherText.transform.parent : transform;
        Vector2 anchor = parent == transform ? Vector2.one : new Vector2(1f, 0f);
        float top = parent == transform ? -145f : -8f;

        if (levelText == null || xpFill == null)
        {
            float xOff = parent == transform ? -28f : 0f;
            float yOff = parent == transform ? -152f : -10f;
            var card = ThemeUI.CreateCard("LevelCard", parent, anchor, new Vector2(xOff, yOff), new Vector2(280f, 56f), false);
            card.pivot = Vector2.one;
            levelText = CreateProgressionLabel("LevelText", card, new Vector2(-14f, -6f), new Vector2(252f, 28f));
            var track = CreateProgressionRect("XPTrack", card, Vector2.one, new Vector2(-14f, -40f), new Vector2(252f, 7f));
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
        statusText = CreateProgressionLabel("ToastStatus", parent, new Vector2(parent == transform ? -28f : 0f, parent == transform ? -314f : -172f), new Vector2(340f, 36f), anchor);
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
        ThemeUI.EnsureAssets();
        TMP_FontAsset sharedFont = coinsText != null ? coinsText.font : ThemeUI.FontBold;
        if (compassPanel == null)
        {
            RectTransform card = ThemeUI.CreateCard("CompassPanel", transform, new Vector2(0f, 1f), new Vector2(28f, -318f), new Vector2(396f, 90f), false);
            card.pivot = new Vector2(0f, 1f);
            compassPanel = card.gameObject;

            // Dial kompas melingkar sungguhan di sisi kiri kartu
            GameObject dialGo = new GameObject("CompassDial", typeof(RectTransform), typeof(Image));
            RectTransform dialRt = dialGo.GetComponent<RectTransform>();
            dialRt.SetParent(card, false);
            dialRt.anchorMin = dialRt.anchorMax = dialRt.pivot = new Vector2(0f, 0.5f);
            dialRt.anchoredPosition = new Vector2(14f, 0f);
            dialRt.sizeDelta = new Vector2(70f, 70f);
            Image dialImg = dialGo.GetComponent<Image>();
            dialImg.sprite = ThemeUI.CompassDialSprite;
            dialImg.preserveAspect = true;
            dialImg.raycastTarget = false;

            // Huruf mata angin kecil di dalam lingkaran dial (U / T / S / B)
            CreateCompassCardinal(dialRt, "U", new Vector2(0f, 18f), ThemeUI.Colors.ErrorRed);
            CreateCompassCardinal(dialRt, "S", new Vector2(0f, -18f), ThemeUI.Colors.TextMuted);
            CreateCompassCardinal(dialRt, "T", new Vector2(18f, 0f), ThemeUI.Colors.TextMuted);
            CreateCompassCardinal(dialRt, "B", new Vector2(-18f, 0f), ThemeUI.Colors.TextMuted);

            // Panah penunjuk tujuan (mengorbit pinggir dial menuju target aktif)
            GameObject targetGo = new GameObject("CompassTargetArrow", typeof(RectTransform), typeof(Image));
            compassTargetArrowRt = targetGo.GetComponent<RectTransform>();
            compassTargetArrowRt.SetParent(dialRt, false);
            compassTargetArrowRt.anchorMin = compassTargetArrowRt.anchorMax = compassTargetArrowRt.pivot = new Vector2(0.5f, 0.5f);
            compassTargetArrowRt.anchoredPosition = Vector2.zero;
            compassTargetArrowRt.sizeDelta = new Vector2(82f, 82f);
            Image targetImg = targetGo.GetComponent<Image>();
            targetImg.sprite = ThemeUI.CompassTargetArrowSprite;
            targetImg.preserveAspect = true;
            targetImg.raycastTarget = false;

            // Jarum kompas 2-warna (Merah = Utara, Krem = Selatan) berputar real-time
            GameObject needleGo = new GameObject("CompassNeedle", typeof(RectTransform), typeof(Image));
            compassNeedleRt = needleGo.GetComponent<RectTransform>();
            compassNeedleRt.SetParent(dialRt, false);
            compassNeedleRt.anchorMin = compassNeedleRt.anchorMax = compassNeedleRt.pivot = new Vector2(0.5f, 0.5f);
            compassNeedleRt.anchoredPosition = Vector2.zero;
            compassNeedleRt.sizeDelta = new Vector2(48f, 48f);
            Image needleImg = needleGo.GetComponent<Image>();
            needleImg.sprite = ThemeUI.CompassNeedleSprite;
            needleImg.preserveAspect = true;
            needleImg.raycastTarget = false;

            // Teks arah & target di sisi kanan dial (lebih lega & besar)
            var kicker = ThemeUI.CreateLabel("CompassKicker", card, "KOMPAS  •  MERAH = UTARA", 12f, FontStyles.Bold,
                ThemeUI.Colors.TextMuted, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(96f, -11f), new Vector2(286f, 18f));
            kicker.rectTransform.pivot = new Vector2(0f, 1f);

            compassText = ThemeUI.CreateLabel("CompassText", card, "UTARA (U)  • 000°", 18f, FontStyles.Bold,
                ThemeUI.ActiveTextColor, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(96f, -32f), new Vector2(286f, 26f));
            compassText.rectTransform.pivot = new Vector2(0f, 1f);
            compassText.enableWordWrapping = false;

            compassTargetText = ThemeUI.CreateLabel("CompassTargetText", card, "Mencari tujuan terdekat...", 14.5f, FontStyles.Bold,
                ThemeUI.Colors.GreenDark, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(96f, -60f), new Vector2(286f, 22f));
            compassTargetText.rectTransform.pivot = new Vector2(0f, 1f);
            compassTargetText.enableWordWrapping = false;
            compassTargetText.overflowMode = TextOverflowModes.Ellipsis;
            compassPanel.SetActive(false);
        }

        // Banner Bawa Komponen Rakitan (muncul di atas ControlsHint, sejajar 612px agar bebas tabrakan tengah)
        if (carryBannerPanel == null)
        {
            RectTransform cb = ThemeUI.CreateCard("CarryBanner", transform, new Vector2(0f, 0f), new Vector2(28f, 96f), new Vector2(612f, 48f), false);
            cb.pivot = new Vector2(0f, 0f);
            carryBannerPanel = cb.gameObject;
            carryBannerBg = cb.GetComponent<Image>();
            carryBannerText = ThemeUI.CreateLabel("CarryText", cb, "", 14f, FontStyles.Bold, ThemeUI.Colors.TextDark,
                TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(580f, 36f));
            carryBannerText.rectTransform.pivot = new Vector2(0f, 0.5f);
            carryBannerPanel.SetActive(false);
        }

        // 1. Prompt Interaksi Perbaikan Pembangkit ([E] Perbaiki) — bertema kartu krem kartun
        if (repairPromptPanel == null)
        {
            Transform existing = transform.Find("RepairPromptPanel");
            if (existing != null)
            {
                repairPromptPanel = existing.gameObject;
                Transform txtT = existing.Find("RepairPromptText");
                if (txtT != null) repairPromptText = txtT.GetComponent<TMP_Text>();
                Transform fillT = existing.Find("RepairBarBg/FillArea/Fill") ?? existing.Find("RepairBarBg/RepairBarFill");
                if (fillT != null) repairProgressFill = fillT.GetComponent<Image>();
            }
            else
            {
                RectTransform rt = ThemeUI.CreateCard("RepairPromptPanel", transform, new Vector2(0.5f, 0f), new Vector2(0f, 154f), new Vector2(560f, 98f), false);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.GetComponent<Image>().raycastTarget = true;

                // Tombol tahan via mouse juga didukung selain tombol keyboard E
                EventTrigger trigger = rt.gameObject.AddComponent<EventTrigger>();
                var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                downEntry.callback.AddListener(_ => { var p = FindObjectOfType<PlayerController>(); if (p != null) p.SetUiRepairHeld(true); });
                var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                upEntry.callback.AddListener(_ => { var p = FindObjectOfType<PlayerController>(); if (p != null) p.SetUiRepairHeld(false); });
                trigger.triggers.Add(downEntry);
                trigger.triggers.Add(upEntry);

                var warnBadge = ThemeUI.CreateCircleBadge("RepairBadge", rt, ThemeUI.Colors.BtnDangerNormal, new Vector2(0f, 0.5f), new Vector2(18f, 0f), 46f);
                warnBadge.rectTransform.pivot = new Vector2(0f, 0.5f);
                ThemeUI.CreateIcon("WarnIcon", warnBadge.transform, ThemeIcons.IconKind.Warning, ThemeUI.Colors.TextWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));

                repairPromptText = ThemeUI.CreateLabel("RepairPromptText", rt, "", 18f, FontStyles.Bold, ThemeUI.ActiveTextColor,
                    TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(76f, -14f), new Vector2(464f, 34f));
                repairPromptText.rectTransform.pivot = new Vector2(0f, 1f);

                repairProgressFill = ThemeUI.CreateProgressBar("RepairBarBg", rt, new Vector2(0f, 0f), new Vector2(76f, 18f),
                    new Vector2(464f, 24f), 0f, ThemeUI.Colors.BtnNormal, out _);
                repairProgressFill.transform.parent.parent.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);

                repairPromptPanel = rt.gameObject;
                repairPromptPanel.SetActive(false);
            }
        }

        // 2. Banner Peringatan Bencana (Tornado / Gempa / Badai) — bertema pita merah kartun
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
                RectTransform rt = ThemeUI.CreateSlicedBox("DisasterAlertPanel", transform, ThemeUI.BannerSprite,
                    ThemeUI.Colors.BtnDangerNormal, new Vector2(0.5f, 1f), new Vector2(0f, -184f), new Vector2(780f, 62f));
                rt.pivot = new Vector2(0.5f, 1f);

                var warnIcon = ThemeUI.CreateIcon("DisasterWarnIcon", rt, ThemeIcons.IconKind.Warning, ThemeUI.Colors.GoldStar,
                    new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(30f, 30f));
                warnIcon.rectTransform.pivot = new Vector2(0f, 0.5f);

                disasterAlertText = ThemeUI.CreateLabel("DisasterAlertText", rt, "", 18f, FontStyles.Bold, ThemeUI.Colors.TextWhite,
                    TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(740f, 48f));
                ThemeUI.AddTextShadow(disasterAlertText);

                disasterAlertPanel = rt.gameObject;
                disasterAlertPanel.SetActive(false);
            }
        }
    }

    static void CreateCompassCardinal(RectTransform dialRt, string letter, Vector2 pos, Color color)
    {
        var lbl = ThemeUI.CreateLabel("Card_" + letter, dialRt, letter, 9.5f, FontStyles.Bold, color,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), pos, new Vector2(14f, 12f));
        lbl.enableWordWrapping = false;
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
                ? $"Memperbaiki <b><color=#1C4F12>{plantName}</color></b> · {pct}%"
                : $"Tahan <b><color=#1C4F12>{GamepadInput.KeyInteract}</color></b> untuk perbaiki <b><color=#B8281E>{plantName}</color></b>";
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
                bg.color = Color.Lerp(ThemeUI.Colors.BtnDangerNormal, ThemeUI.Colors.GoldBanner, pulse * 0.45f);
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

        if (controlsHintObj != null || transform.Find("ControlsHint") != null)
        {
            RefreshDynamicInputPrompts();
        }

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
            $"<size=78%><color=#755E38>{location.ToUpperInvariant()}</color>  {status}  <color=#755E38>{timeLabel}</color></size>\n" +
            $"<b>{conditionLabel}</b> {tempC:F0}°C  |  Radiasi <b>{radWm2:F0}</b> W/m2  |  Angin <b>{windMs:F1}</b> m/s\n" +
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
        GamepadInput.InputModeChanged -= OnInputModeChanged;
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

            bool hasNextStage = pm != null && pm.ActiveStageIndex + 1 < GameProgressManager.StageCount;
            bool nextUnlocked = hasNextStage && pm.IsStageUnlocked(pm.ActiveStageIndex + 1);
            string unlockHint = "";
            if (hasNextStage)
            {
                unlockHint = nextUnlocked
                    ? "\n<color=#1C4F12><b>Jembatan & pulau level berikutnya kini terbuka!</b></color>"
                    : "\n<color=#B43A1E><b>Perlu minimal 2 bintang untuk membuka jembatan & level berikutnya!</b></color>";
            }

            victorySummaryText.text =
                $"<b>100% ENERGI BERSIH</b> | {stageTitle}\n" +
                $"Waktu: <b>{duration}</b> | Bintang: <b>{stars}/3</b> | Lokasi: {loc}\n" +
                $"Pendapatan hijau: <b><color=#1C4F12>+{finalIncome}</color></b> / 2 dtk | Saldo: <b>{finalCoins}</b> EcoCoin\n" +
                $"<size=85%>Seluruh pembangkit energi bersih di pulau ini telah aktif (SDG 7).</size>{unlockHint}";
        }
    }

    public void ContinueExploring()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (completedBadge != null)
        {
            completedBadge.SetActive(true);
            StopCoroutine(nameof(HideCompletedBadgeSoon));
            StartCoroutine(nameof(HideCompletedBadgeSoon));
        }
        ConfettiCelebration confetti = FindObjectOfType<ConfettiCelebration>();
        if (confetti != null) confetti.SetUiConfettiVisible(false);
        var player = FindObjectOfType<PlayerController>();
        if (player != null) player.SetInputEnabled(true);
    }

    IEnumerator HideCompletedBadgeSoon()
    {
        yield return new WaitForSecondsRealtime(5.5f);
        if (completedBadge != null) completedBadge.SetActive(false);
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
