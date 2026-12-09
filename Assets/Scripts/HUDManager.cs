using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HUDManager : MonoBehaviour
{
    [Header("HUD Atas")]
    public TMP_Text coinsText;
    public TMP_Text incomeText;
    public TMP_Text energyPercentText;
    public UnityEngine.UI.Slider energySlider;           // legacy single bar (optional)
    public UnityEngine.UI.Image[] energySegments;        // one pill per build stage
    public Color segmentOnColor = new Color(0.49f, 0.83f, 0.24f);
    public Color segmentOffColor = new Color(0.79f, 0.67f, 0.39f, 0.65f);
    public TMP_Text objectiveText;

    [Header("Panel Cuaca Realtime (Open-Meteo)")]
    public TMP_Text weatherText;

    [Header("Toast Edukasi SDG 7")]
    public GameObject toastPanel;
    public TMP_Text toastText;
    public float toastDuration = 4.5f;

    [Header("Layar Victory")]
    public GameObject victoryPanel;
    public TMP_Text victorySummaryText;

    [Header("Victory")]
    public float victoryDelay = 3f;          // let the player watch the smoke stop first
    public GameObject completedBadge;        // small "SDG 7 tercapai" chip shown while exploring

    private Coroutine toastRoutine;
    private int lastCoins = int.MinValue;
    private Coroutine coinPunch;
    private Vector2? toastHome;

    // Themed Level Complete widgets (created/cached at runtime)
    private UnityEngine.UI.Image[] victoryStars;
    private UnityEngine.UI.Button nextStageButton;
    private GameObject controlsHintObj;
    private GameObject quickActionsBar;

    void Start()
    {
        ThemeUI.EnsureAssets();
        ApplyCreamHudThemeIfNeeded();

        if (toastPanel != null) toastPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (completedBadge != null) completedBadge.SetActive(false);

        controlsHintObj = transform.Find("ControlsHint")?.gameObject;
        ApplyHintVisibility();
        GameSettings.OnSettingsChanged += ApplyHintVisibility;
    }

    void OnDestroy()
    {
        GameSettings.OnSettingsChanged -= ApplyHintVisibility;
    }

    void ApplyHintVisibility()
    {
        if (controlsHintObj != null && !HomeScreenManager.IsAtHome)
            controlsHintObj.SetActive(GameSettings.ShowHints);
    }

    void ApplyCreamHudThemeIfNeeded()
    {
        RestyleExistingHudCards();

        // Ensure QuickActionsBar exists on HUD_Canvas
        if (transform.Find("QuickActionsBar") == null)
        {
            BuildQuickActionsBar();
        }
        else
        {
            quickActionsBar = transform.Find("QuickActionsBar").gameObject;
        }

        // Build/refresh themed Level Complete panel
        BuildThemedVictoryPanel();

        // Sync HomeScreenManager's cached HUD object list so Home hides QuickActionsBar properly
        var home = GetComponent<HomeScreenManager>();
        if (home != null) home.RefreshCacheAfterHudBuild();
    }

    void RestyleExistingHudCards()
    {
        string[] cardNames = { "CoinCard", "ProgressCard", "MissionPill", "WeatherCard", "ControlsHint" };
        for (int i = 0; i < cardNames.Length; i++)
        {
            var t = transform.Find(cardNames[i]);
            if (t == null) continue;
            var img = t.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.sprite = ThemeUI.CardSprite;
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.color = ThemeUI.ActivePanelColor;
            }
            foreach (var txt in t.GetComponentsInChildren<TMP_Text>(true))
            {
                if (txt.gameObject.name == "MissionTagText" || txt.gameObject.name == "CoinGlyph") continue;
                bool isKicker = txt.gameObject.name.Contains("Kicker") || txt.gameObject.name.Contains("Hint");
                txt.color = isKicker ? ThemeUI.Colors.TextMuted : ThemeUI.ActiveTextColor;
            }
        }

        if (energySegments != null)
        {
            segmentOnColor = ThemeUI.Colors.BtnNormal;
            segmentOffColor = new Color(0.79f, 0.67f, 0.39f, 0.65f);
        }

        if (toastPanel != null)
        {
            var tImg = toastPanel.GetComponent<UnityEngine.UI.Image>();
            if (tImg != null)
            {
                tImg.sprite = ThemeUI.CardSprite;
                tImg.type = UnityEngine.UI.Image.Type.Sliced;
                tImg.color = ThemeUI.Colors.ToastBg;
            }

            var accent = toastPanel.transform.Find("ToastAccent");
            if (accent != null)
                accent.gameObject.SetActive(false);

            var ribbon = toastPanel.transform.Find("ToastRibbon");
            if (ribbon != null)
            {
                var rImg = ribbon.GetComponent<UnityEngine.UI.Image>();
                if (rImg != null) rImg.color = ThemeUI.Colors.ToastKicker;
                var rKicker = ribbon.Find("ToastKicker")?.GetComponent<TMP_Text>();
                if (rKicker != null)
                {
                    rKicker.color = ThemeUI.Colors.TextDark;
                    var rShadow = rKicker.GetComponent<UnityEngine.UI.Shadow>();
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
        quickActionsBar = bar.gameObject;

        var b1 = ThemeUI.CreateGlossyButton("BtnQuickUpgrade", bar, "UPGRADE (U)", new Vector2(0f, 0.5f), new Vector2(12f, 0f),
            new Vector2(142f, 38f), ThemeUI.ButtonRole.Primary, () => FeatureUIManager.Instance?.OpenUpgrades(), 14f);
        b1.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);

        var b2 = ThemeUI.CreateGlossyButton("BtnQuickMission", bar, "MISI (M)", new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(130f, 38f), ThemeUI.ButtonRole.Secondary, () => FeatureUIManager.Instance?.OpenMissionLog(), 14f);

        var b3 = ThemeUI.CreateGlossyButton("BtnQuickSave", bar, "SAVE (F5)", new Vector2(1f, 0.5f), new Vector2(-12f, 0f),
            new Vector2(136f, 38f), ThemeUI.ButtonRole.Secondary, () => GameProgressManager.Instance?.QuickSave(), 14f);
        b3.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

        if (HomeScreenManager.IsAtHome)
            quickActionsBar.SetActive(false);
    }

    void BuildThemedVictoryPanel()
    {
        var existing = transform.Find("VictoryPanel");
        if (existing != null) Destroy(existing.gameObject);

        var overlay = ThemeUI.CreateOverlay("VictoryPanel", transform, ThemeUI.Colors.OverlayDim, true);
        victoryPanel = overlay.gameObject;

        var card = ThemeUI.CreateRibbonCard("VictoryCard", overlay, "LEVEL COMPLETE", new Vector2(640f, 540f), 320f, null);

        // 3 Stars Row matching PNG bottom-right
        victoryStars = new UnityEngine.UI.Image[3];
        for (int i = 0; i < 3; i++)
        {
            float size = i == 1 ? 92f : 74f;
            float yOff = i == 1 ? -76f : -88f;
            victoryStars[i] = ThemeUI.CreateIcon($"Star_{i}", card, ThemeIcons.IconKind.Star, ThemeUI.Colors.GoldStar,
                new Vector2(0.5f, 1f), new Vector2((i - 1) * 108f, yOff), new Vector2(size, size));
            victoryStars[i].rectTransform.pivot = new Vector2(0.5f, 1f);

            var outline = victoryStars[i].gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.24f, 0.16f, 0.04f, 1f); // Dark brown outline (or ThemeUI.Colors.TextDark)
            outline.effectDistance = new Vector2(0.5f, -0.5f);         // Outline thickness
        }

        var summaryBox = ThemeUI.CreateCard("SummaryBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(540f, 174f), true);
        victorySummaryText = ThemeUI.CreateLabel("VictorySummaryText", summaryBox, "", 19f, FontStyles.Normal, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.TopLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(492f, 146f));
        victorySummaryText.lineSpacing = 8f;

        // Bottom buttons matching PNG (Home, Replay, Jelajahi, Next Stage)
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
            incomeText.text = incomePerTick > 0
                ? $"<color=#1C4F12><b>+{incomePerTick}</b></color> EcoCoin / 2 dtk"
                : "<color=#755E38>Belum ada pendapatan</color>";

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
        var baseColor = ThemeUI.Colors.TextDark;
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
        float solarMult, float windMult, bool isOnline)
    {
        if (weatherText == null) return;

        string status = isOnline
            ? "<color=#1C4F12>● LIVE</color>"
            : "<color=#9A5800>● OFFLINE</color>";
        weatherText.text =
            $"<size=72%><color=#755E38>CUACA {location.ToUpperInvariant()}</color>   {status}</size>\n" +
            $"Radiasi <b>{radWm2:F0}</b> W/m²   Angin <b>{windMs:F1}</b> m/s   Awan <b>{cloudPercent:F0}</b>%\n" +
            $"<size=82%><color=#755E38>Efisiensi</color>  Surya <color={MultColor(solarMult)}>{solarMult:F2}x</color>   Angin <color={MultColor(windMult)}>{windMult:F2}x</color></size>";
    }

    static string MultColor(float m) => m >= 1.0f ? "#1C4F12" : (m >= 0.9f ? "#9A5800" : "#C72B23");

    public void ShowEducationToast(string message)
    {
        if (toastPanel == null || toastText == null || !isActiveAndEnabled) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastCoroutine(message));
    }

    void OnDisable()
    {
        toastRoutine = null;
        if (toastPanel == null) return;
        if (toastHome.HasValue) ((RectTransform)toastPanel.transform).anchoredPosition = toastHome.Value;
        toastPanel.SetActive(false);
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
        while (PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay) yield return null;

        var player = FindObjectOfType<PlayerController>();
        if (player != null) player.SetInputEnabled(false);

        victoryPanel.transform.SetAsLastSibling();
        victoryPanel.SetActive(true);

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
            nextStageButton.interactable = hasNext;
        }

        if (victorySummaryText != null)
        {
            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            string duration = elapsedSeconds > 0f ? $"{mins:00}:{secs:00}" : "-";
            string stageTitle = pm != null ? pm.CurrentStage.Title : "Desa Pesisir Depok";

            victorySummaryText.text =
                $"<b>{stageTitle}</b> ({GameSettings.DifficultyName(GameSettings.Difficulty)})\n" +
                $"Durasi Transisi: <b>{duration}</b>   ·   Bintang: <b>{stars}/3 ★</b>\n" +
                $"Pendapatan Hijau: <b><color=#1C4F12>+{finalIncome}</color></b> / 2 dtk   ·   Saldo: <b>{finalCoins}</b> EcoCoin\n\n" +
                "<size=88%>PLTU batu bara sudah padam. Listrik desa kini 100% dari energi bersih!</size>";
        }
    }

    public void ContinueExploring()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (completedBadge != null) completedBadge.SetActive(true);
        var player = FindObjectOfType<PlayerController>();
        if (player != null) player.SetInputEnabled(true);
    }

    public void StartNextStage()
    {
        var pm = GameProgressManager.Instance;
        if (pm == null) { RestartGame(); return; }
        int nextIdx = Mathf.Min(GameProgressManager.StageCount - 1, pm.ActiveStageIndex + 1);
        pm.StartNewGame(nextIdx, pm.ActiveDifficulty, pm.ActiveSaveSlot);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        HomeScreenManager.SkipHomeOnNextLoad();
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
            SceneManager.LoadScene(activeScene.buildIndex);
        else
            SceneManager.LoadScene(activeScene.name);
    }
}
