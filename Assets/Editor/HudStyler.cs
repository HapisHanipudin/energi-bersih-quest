using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

// Rebuilds HUD_Canvas with the Energi Bersih Quest visual style and rewires HUDManager.
// Safe to re-run: it replaces the canvas children, keeps the HUDManager component.
public static class HudStyler
{
    const string UiFolder = "Assets/Art/UI";
    const string FontDir = "Assets/Art/Fonts/";

    static readonly Color Panel = new Color(0.06f, 0.11f, 0.14f, 0.80f);
    static readonly Color PanelSolid = new Color(0.06f, 0.11f, 0.14f, 0.96f);
    static readonly Color Text = new Color(0.96f, 0.97f, 0.96f);
    static readonly Color Muted = new Color(0.66f, 0.74f, 0.77f);
    static readonly Color Green = new Color(0.24f, 0.86f, 0.52f);
    static readonly Color Gold = new Color(1f, 0.79f, 0.24f);
    static readonly Color Track = new Color(1f, 1f, 1f, 0.12f);

    static Sprite rounded, circle;
    static TMP_FontAsset font, fontBold;

    [MenuItem("Tools/Energi Bersih Quest/Restyle HUD")]
    public static void Restyle()
    {
        var canvasGo = GameObject.Find("HUD_Canvas");
        if (canvasGo == null) { Debug.LogError("HUD_Canvas not found."); return; }
        var hud = canvasGo.GetComponent<HUDManager>();

        rounded = MakeSprite("UI_Rounded", 64, 18f, 24);
        circle = MakeSprite("UI_Circle", 64, 32f, 0);
        font = LoadFont("PlusJakartaSans-Medium");
        fontBold = LoadFont("PlusJakartaSans-ExtraBold");
        // <b> in rich text switches to the real ExtraBold face instead of faux bold.
        if (font != null && fontBold != null && font != fontBold)
        {
            font.fontWeightTable[7].regularTypeface = fontBold;
            EditorUtility.SetDirty(font);
        }

        for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(canvasGo.transform.GetChild(i).gameObject);
        var root = canvasGo.transform;

        // --- Top left: EcoCoin card ---
        var coinCard = Box("CoinCard", root, new Vector2(0, 1), new Vector2(28, -28), new Vector2(330, 128), Panel);
        var coin = Img("CoinIcon", coinCard, circle, Gold, new Vector2(0, 1), new Vector2(24, -24), new Vector2(64, 64));
        Label("CoinGlyph", coin.transform, "E", 34, FontStyles.Bold, new Color(0.45f, 0.30f, 0.02f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
        Label("CoinKicker", coinCard, "ECOCOIN", 15, FontStyles.Bold, Muted, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(104, -22), new Vector2(210, 22)).characterSpacing = 8;
        hud.coinsText = Label("CoinsText", coinCard, "100", 44, FontStyles.Bold, Text, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(104, -40), new Vector2(210, 52));
        hud.coinsText.rectTransform.pivot = new Vector2(0f, 0.5f);
        hud.coinsText.rectTransform.anchoredPosition = new Vector2(104, -66);
        hud.incomeText = Label("IncomeText", coinCard, "", 17, FontStyles.Normal, Text, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(24, -96), new Vector2(290, 24));

        // --- Top center: clean energy progress + mission ---
        var prog = Box("ProgressCard", root, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(620, 100), Panel);
        Label("ProgressKicker", prog, "ENERGI BERSIH DESA", 15, FontStyles.Bold, Muted, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(24, -20), new Vector2(300, 22)).characterSpacing = 8;
        hud.energyPercentText = Label("EnergyPercentText", prog, "0%", 32, FontStyles.Bold, Text, TextAlignmentOptions.TopRight, new Vector2(1, 1), new Vector2(-24, -10), new Vector2(320, 44));
        hud.energySlider = null;
        hud.energySegments = Segments(prog, new Vector2(24, -64), new Vector2(572, 14), 5, 8f);

        var mission = Box("MissionPill", root, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(760, 64), Panel);
        var tag = Box("MissionTag", mission, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(86, 34), Green);
        tag.pivot = new Vector2(0, 0.5f);
        Label("MissionTagText", tag, "MISI", 15, FontStyles.Bold, new Color(0.03f, 0.18f, 0.10f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 34)).characterSpacing = 6;
        hud.objectiveText = Label("ObjectiveText", mission, "", 19, FontStyles.Normal, Text, TextAlignmentOptions.MidlineLeft, new Vector2(0, 0.5f), new Vector2(114, 0), new Vector2(628, 56));
        hud.objectiveText.rectTransform.pivot = new Vector2(0, 0.5f);
        hud.objectiveText.enableAutoSizing = true;
        hud.objectiveText.fontSizeMin = 14; hud.objectiveText.fontSizeMax = 19;

        // --- Top right: live location, time & weather ---
        var weather = Box("WeatherCard", root, new Vector2(1, 1), new Vector2(-28, -28), new Vector2(540, 126), Panel);
        hud.weatherText = Label("WeatherText", weather, "Mendeteksi lokasi & cuaca live...", 18, FontStyles.Normal, Text, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(22, -14), new Vector2(496, 98));
        hud.weatherText.lineSpacing = 8;

        // --- Crosshair & controls ---
        Img("Crosshair", root, circle, new Color(1, 1, 1, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7, 7));
        var hint = Box("ControlsHint", root, new Vector2(0, 0), new Vector2(28, 28), new Vector2(580, 42), new Color(0.06f, 0.11f, 0.14f, 0.65f));
        Label("ControlsHintText", hint, "<b>WASD</b> gerak   <b>Shift</b> lari   <b>Space</b> lompat   <b>E</b> perbaiki   <b>Esc</b> menu", 15, FontStyles.Normal, Muted, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 34));

        // --- Toast: energy fact ---
        var toast = Box("ToastPanel", root, new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(860, 118), PanelSolid);
        toast.gameObject.AddComponent<CanvasGroup>();
        var accent = Box("ToastAccent", toast, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(8, 118), Green);
        accent.pivot = new Vector2(0, 0.5f); accent.anchorMin = new Vector2(0, 0); accent.anchorMax = new Vector2(0, 1); accent.sizeDelta = new Vector2(8, 0);
        Label("ToastKicker", toast, "FAKTA ENERGI  ·  SDG 7", 14, FontStyles.Bold, Green, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(32, -18), new Vector2(790, 20)).characterSpacing = 6;
        hud.toastText = Label("ToastText", toast, "", 20, FontStyles.Normal, Text, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(32, -44), new Vector2(800, 64));
        hud.toastText.enableAutoSizing = true; hud.toastText.fontSizeMin = 15; hud.toastText.fontSizeMax = 20;
        hud.toastPanel = toast.gameObject;
        toast.gameObject.SetActive(false);

        // --- Finish / Victory overlay ---
        var overlay = Box("VictoryPanel", root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.05f, 0.06f, 0.66f), useSprite: false);
        overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
        var card = Box("VictoryCard", overlay, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740, 540), PanelSolid);
        Img("VictoryBadge", card, circle, Gold, new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(86, 86)).rectTransform.pivot = new Vector2(0.5f, 1);
        Label("VictoryBadgeText", card.Find("VictoryBadge"), "★", 46, FontStyles.Bold, new Color(0.25f, 0.16f, 0.02f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 86));
        Label("VictoryKicker", card, "GOAL TUNTAS 100%  ·  SDG 7 TERCAPAI", 15, FontStyles.Bold, Green, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(640, 22)).characterSpacing = 7;
        Label("VictoryTitle", card, "Selamat! Misi Selesai!", 40, FontStyles.Bold, Text, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0, -156), new Vector2(680, 54));
        hud.victorySummaryText = Label("VictorySummaryText", card, "", 20, FontStyles.Normal, Text, TextAlignmentOptions.TopLeft, new Vector2(0.5f, 1), new Vector2(0, -224), new Vector2(580, 190));
        Btn("ExploreButton", card, "Jelajahi Desa", new Vector2(0.5f, 0), new Vector2(-160, 34), new Vector2(290, 60), false, hud.ContinueExploring);
        Btn("RestartButton", card, "Main Lagi", new Vector2(0.5f, 0), new Vector2(160, 34), new Vector2(290, 60), true, hud.RestartGame);
        hud.victoryPanel = overlay.gameObject;
        overlay.gameObject.SetActive(false);

        // Chip shown after "Jelajahi Desa".
        var badge = Box("CompletedBadge", root, new Vector2(0.5f, 1), new Vector2(0, -212), new Vector2(300, 40), Green);
        Label("CompletedBadgeText", badge, "SDG 7 tercapai · Esc untuk menu", 16, FontStyles.Bold, new Color(0.03f, 0.18f, 0.10f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 40));
        hud.completedBadge = badge.gameObject;
        badge.gameObject.SetActive(false);

        BuildPauseAndSettings(canvasGo, root);
        BuildHomeScreen(canvasGo);

        StyleWorldLabels();
        EditorUtility.SetDirty(hud);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvasGo.scene);
        Debug.Log("[Energi Bersih Quest] HUD restyled.");
    }

    static Button Btn(string name, Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, bool primary, UnityEngine.Events.UnityAction onClick)
    {
        var rt = Box(name, parent, anchor, pos, size, primary ? Green : new Color(1f, 1f, 1f, 0.25f));
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = rt.GetComponent<Image>();
        b.targetGraphic.raycastTarget = true; // Box() disables raycasts by default
        var c = b.colors;
        if (primary) { c.normalColor = Color.white; c.highlightedColor = new Color(0.85f, 1f, 0.9f); c.pressedColor = new Color(0.7f, 0.85f, 0.75f); }
        else { c.normalColor = new Color(1f, 1f, 1f, 0.45f); c.highlightedColor = Color.white; c.pressedColor = new Color(1f, 1f, 1f, 0.7f); }
        // Selected = normal, otherwise a clicked button stays lit after the pointer leaves.
        c.selectedColor = c.normalColor; c.fadeDuration = 0.08f;
        b.colors = c;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        UnityEventTools.AddPersistentListener(b.onClick, onClick);
        Label("Label", rt, text, 21, FontStyles.Bold, primary ? new Color(0.03f, 0.18f, 0.10f) : Text, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return b;
    }

    static void BuildPauseAndSettings(GameObject canvasGo, Transform root)
    {
        var pm = canvasGo.GetComponent<PauseMenu>();
        if (pm == null) pm = canvasGo.AddComponent<PauseMenu>();
        pm.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_click.wav");

        // Pause
        var pause = Overlay("PausePanel", root);
        var pc = Box("PauseCard", pause, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 430), PanelSolid);
        Label("PauseKicker", pc, "ENERGI BERSIH QUEST", 14, FontStyles.Bold, Green, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(380, 20)).characterSpacing = 8;
        Label("PauseTitle", pc, "Permainan Dijeda", 32, FontStyles.Bold, Text, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0, -58), new Vector2(380, 44));
        string[] labels = { "Lanjutkan", "Pengaturan", "Main Ulang", "Keluar" };
        UnityEngine.Events.UnityAction[] actions = { pm.Resume, pm.OpenSettings, pm.RestartFromPause, pm.Quit };
        for (int i = 0; i < 4; i++)
            Btn("Btn_" + labels[i].Replace(" ", ""), pc, labels[i], new Vector2(0.5f, 1), new Vector2(0, -130 - i * 70), new Vector2(320, 56), i == 0, actions[i]);
        pm.pausePanel = pause.gameObject;

        // Settings
        var settings = Overlay("SettingsPanel", root);
        var sc = Box("SettingsCard", settings, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 720), PanelSolid);
        Label("SettingsTitle", sc, "Pengaturan", 32, FontStyles.Bold, Text, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(40, -32), new Vector2(560, 44));
        float y = -100;
        Section(sc, "AUDIO", ref y);
        pm.masterSlider = SliderRow(sc, "Volume utama", 0, 1, false, ref y, out _);
        pm.musicSlider = SliderRow(sc, "Musik", 0, 1, false, ref y, out _);
        pm.ambientSlider = SliderRow(sc, "Suasana alam", 0, 1, false, ref y, out _);
        pm.sfxSlider = SliderRow(sc, "Efek suara", 0, 1, false, ref y, out _);
        Section(sc, "KONTROL & TAMPILAN", ref y);
        pm.sensitivitySlider = SliderRow(sc, "Sensitivitas mouse", 0.5f, 5f, false, ref y, out pm.sensitivityValue);
        pm.fovSlider = SliderRow(sc, "Bidang pandang (FOV)", 60, 100, true, ref y, out pm.fovValue);
        pm.invertToggle = ToggleRow(sc, "Balik sumbu Y", ref y);
        pm.fullscreenToggle = ToggleRow(sc, "Layar penuh", ref y);
        // Quality stepper
        Label("QualityName", sc, "Kualitas grafis", 19, FontStyles.Normal, Text, TextAlignmentOptions.MidlineLeft, new Vector2(0, 1), new Vector2(40, y), new Vector2(280, 40)).rectTransform.pivot = new Vector2(0, 0.5f);
        Btn("QualityPrev", sc, "<", new Vector2(0, 1), new Vector2(380, y + 20), new Vector2(44, 40), false, pm.QualityPrev);
        pm.qualityLabel = Label("QualityValue", sc, "Tinggi", 19, FontStyles.Bold, Text, TextAlignmentOptions.Center, new Vector2(0, 1), new Vector2(430, y), new Vector2(120, 40));
        pm.qualityLabel.rectTransform.pivot = new Vector2(0, 0.5f);
        Btn("QualityNext", sc, ">", new Vector2(0, 1), new Vector2(556, y + 20), new Vector2(44, 40), false, pm.QualityNext);
        Btn("BackButton", sc, "Kembali", new Vector2(0.5f, 0), new Vector2(0, 32), new Vector2(300, 56), true, pm.CloseSettings);
        pm.settingsPanel = settings.gameObject;

        pause.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
        EditorUtility.SetDirty(pm);
    }

    [MenuItem("Tools/Energi Bersih Quest/Build Home Screen")]
    public static void BuildHomeScreenMenu()
    {
        var canvasGo = GameObject.Find("HUD_Canvas");
        if (canvasGo == null) { Debug.LogError("HUD_Canvas not found."); return; }
        rounded = MakeSprite("UI_Rounded", 64, 18f, 24);
        circle = MakeSprite("UI_Circle", 64, 32f, 0);
        font = LoadFont("PlusJakartaSans-Medium");
        fontBold = LoadFont("PlusJakartaSans-ExtraBold");
        BuildHomeScreen(canvasGo);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvasGo.scene);
        Debug.Log("[Energi Bersih Quest] Home screen built.");
    }

    static void BuildHomeScreen(GameObject canvasGo)
    {
        var homeMgr = canvasGo.GetComponent<HomeScreenManager>();
        if (homeMgr == null) homeMgr = canvasGo.AddComponent<HomeScreenManager>();
        homeMgr.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_click.wav");
        HomeScreenManager.BuildUI(homeMgr, canvasGo.transform, rounded, circle, font, fontBold);
        EditorUtility.SetDirty(homeMgr);
    }

    static RectTransform Overlay(string name, Transform root)
    {
        var o = Box(name, root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.05f, 0.06f, 0.62f), useSprite: false);
        o.anchorMin = Vector2.zero; o.anchorMax = Vector2.one;
        o.GetComponent<Image>().raycastTarget = true; // blocks clicks to the world behind
        return o;
    }

    static void Section(Transform card, string title, ref float y)
    {
        var l = Label("Section_" + title, card, title, 14, FontStyles.Bold, Green, TextAlignmentOptions.MidlineLeft, new Vector2(0, 1), new Vector2(40, y), new Vector2(560, 24));
        l.characterSpacing = 8; l.rectTransform.pivot = new Vector2(0, 0.5f);
        y -= 38;
    }

    static Slider SliderRow(Transform card, string label, float min, float max, bool whole, ref float y, out TMP_Text valueText)
    {
        var l = Label("Label_" + label, card, label, 19, FontStyles.Normal, Text, TextAlignmentOptions.MidlineLeft, new Vector2(0, 1), new Vector2(40, y), new Vector2(240, 36));
        l.rectTransform.pivot = new Vector2(0, 0.5f);
        var track = Box("Slider_" + label, card, new Vector2(0, 1), new Vector2(290, y), new Vector2(250, 10), Track);
        track.pivot = new Vector2(0, 0.5f); track.anchoredPosition = new Vector2(290, y);
        var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(track, false); fillArea.anchorMin = Vector2.zero; fillArea.anchorMax = Vector2.one; fillArea.sizeDelta = Vector2.zero;
        var fill = Box("Fill", fillArea, Vector2.zero, Vector2.zero, Vector2.zero, Green);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.sizeDelta = Vector2.zero;
        fill.GetComponent<Image>().pixelsPerUnitMultiplier = 4.8f; // track is 10px tall
        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
        handleArea.SetParent(track, false); handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one; handleArea.sizeDelta = new Vector2(-24, 0);
        var handle = Img("Handle", handleArea, circle, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
        handle.raycastTarget = true;
        var s = track.gameObject.AddComponent<Slider>();
        s.fillRect = fill; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
        s.minValue = min; s.maxValue = max; s.wholeNumbers = whole;
        var nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav;
        track.GetComponent<Image>().raycastTarget = true;
        valueText = Label("Value_" + label, card, "", 17, FontStyles.Bold, Muted, TextAlignmentOptions.MidlineRight, new Vector2(0, 1), new Vector2(600, y), new Vector2(50, 36));
        valueText.rectTransform.pivot = new Vector2(1, 0.5f);
        y -= 50;
        return s;
    }

    static Toggle ToggleRow(Transform card, string label, ref float y)
    {
        var l = Label("Label_" + label, card, label, 19, FontStyles.Normal, Text, TextAlignmentOptions.MidlineLeft, new Vector2(0, 1), new Vector2(40, y), new Vector2(400, 36));
        l.rectTransform.pivot = new Vector2(0, 0.5f);
        var box = Box("Toggle_" + label, card, new Vector2(0, 1), new Vector2(572, y), new Vector2(32, 32), Track);
        box.pivot = new Vector2(0, 0.5f); box.anchoredPosition = new Vector2(568, y);
        box.GetComponent<Image>().raycastTarget = true;
        var check = Box("Checkmark", box, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20), Green);
        var t = box.gameObject.AddComponent<Toggle>();
        t.targetGraphic = box.GetComponent<Image>(); t.graphic = check.GetComponent<Image>();
        var nav = t.navigation; nav.mode = Navigation.Mode.None; t.navigation = nav;
        y -= 50;
        return t;
    }

    // Floating pad labels: collector label sits low, buy-pad labels high, so they never
    // stack when the player looks down the north path from spawn.
    static void StyleWorldLabels()
    {
        Material outlined = null;
        if (fontBold != null)
        {
            const string matPath = FontDir + "PlusJakartaSans-ExtraBold WorldLabel.mat";
            outlined = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (outlined == null)
            {
                outlined = new Material(fontBold.material);
                AssetDatabase.CreateAsset(outlined, matPath);
            }
            outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            outlined.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(10, 20, 26, 230));
            outlined.EnableKeyword(ShaderUtilities.Keyword_Outline);
            EditorUtility.SetDirty(outlined);
        }
        foreach (var t in Object.FindObjectsOfType<TMP_Text>(true))
        {
            if (t is TextMeshProUGUI) continue;
            bool collector = t.name == "CollectorLabel";
            bool padLabel = t.name == "PadLabel";
            bool plantLabel = t.name == "PlantNameLabel";
            if (!collector && !padLabel && !plantLabel) continue;
            if (fontBold != null)
            {
                // Labels under inactive (unbuilt) structures never ran TMP Awake, so the font/material
                // setters hit a null m_renderer. Write the serialized fields directly instead.
                var so = new SerializedObject(t);
                so.FindProperty("m_fontAsset").objectReferenceValue = fontBold;
                so.FindProperty("m_sharedMaterial").objectReferenceValue = outlined;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (plantLabel)
            {
                t.fontSize = 4.0f;
            }
            else
            {
                t.fontSize = collector ? 3.2f : 3.5f;
                var p = t.transform.localPosition;
                t.transform.localPosition = new Vector3(p.x, collector ? 1.5f : 3.4f, p.z);
            }
            EditorUtility.SetDirty(t);
        }
    }

    // One rounded pill per build stage; HUDManager lights them up as stages complete.
    static Image[] Segments(RectTransform parent, Vector2 pos, Vector2 size, int count, float gap)
    {
        var row = new GameObject("EnergySegments", typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(parent, false);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(0, 1);
        row.anchoredPosition = pos; row.sizeDelta = size;
        float w = (size.x - gap * (count - 1)) / count;
        var segs = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var seg = Box("Segment_" + (i + 1), row, new Vector2(0, 1), new Vector2(i * (w + gap), 0), new Vector2(w, size.y), Track);
            segs[i] = seg.GetComponent<Image>();
        }
        return segs;
    }

    static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, bool useSprite = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        if (useSprite)
        {
            img.sprite = rounded; img.type = Image.Type.Sliced;
            // The 24px slice border overlaps itself on boxes shorter than 48px and smears the
            // corners; scale it down so small pills and tracks get clean round ends.
            float minSide = Mathf.Min(size.x, size.y);
            if (minSide > 0f && minSide < 48f) img.pixelsPerUnitMultiplier = 48f / minSide;
        }
        img.raycastTarget = false;
        return rt;
    }

    static Image Img(string name, Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = Box(name, parent, anchor, pos, size, color, useSprite: false);
        var img = rt.GetComponent<Image>();
        img.sprite = sprite; img.type = Image.Type.Simple; img.preserveAspect = true;
        return img;
    }

    static TextMeshProUGUI Label(string name, Transform parent, string text, float sizePx, FontStyles style, Color color,
        TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.GetComponent<TextMeshProUGUI>();
        bool bold = (style & FontStyles.Bold) != 0 && fontBold != null;
        if (font != null) t.font = bold ? fontBold : font;
        t.text = text; t.fontSize = sizePx; t.fontStyle = bold ? style & ~FontStyles.Bold : style; t.color = color; t.alignment = align;
        t.enableWordWrapping = true; t.raycastTarget = false; t.richText = true;
        return t;
    }

    public static TMP_FontAsset LoadFont(string face)
    {
        string assetPath = FontDir + face + " SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontDir + face + ".ttf");
        if (ttf == null) { Debug.LogWarning(face + " not found, using TMP default font."); return TMP_Settings.defaultFontAsset; }
        var fa = TMP_FontAsset.CreateFontAsset(ttf, 72, 7, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
        fa.name = face + " SDF";
        AssetDatabase.CreateAsset(fa, assetPath);
        fa.material.name = fa.name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        foreach (var tex in fa.atlasTextures) { tex.name = fa.name + " Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); }
        if (TMP_Settings.defaultFontAsset != null)
            fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    // White anti-aliased rounded rect (or circle when radius = size/2), imported as a 9-sliced sprite.
    static Sprite MakeSprite(string name, int size, float radius, int border)
    {
        if (!AssetDatabase.IsValidFolder(UiFolder)) { Directory.CreateDirectory(UiFolder); AssetDatabase.Refresh(); }
        string path = $"{UiFolder}/{name}.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - d)));
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp.textureType != TextureImporterType.Sprite || imp.spriteBorder != new Vector4(border, border, border, border))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteBorder = new Vector4(border, border, border, border);
            imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
