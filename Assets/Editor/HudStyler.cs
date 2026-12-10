using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

// Rebuilds HUD_Canvas with the warm cream & lime-green Energi Bersih Quest theme
// and rewires HUDManager, PauseMenu, HomeScreenManager, and FeatureUIManager.
public static class HudStyler
{
    const string UiFolder = "Assets/Art/UI";
    const string FontDir = "Assets/Art/Fonts/";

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
        if (font != null && fontBold != null && font != fontBold)
        {
            font.fontWeightTable[7].regularTypeface = fontBold;
            EditorUtility.SetDirty(font);
        }

        ThemeUI.EnsureAssets(font, fontBold);

        for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(canvasGo.transform.GetChild(i).gameObject);
        var root = canvasGo.transform;

        // --- Top left: EcoCoin card (Warm Cream) ---
        var coinCard = ThemeUI.CreateCard("CoinCard", root, new Vector2(0, 1), new Vector2(28, -28), new Vector2(396, 130), false);
        coinCard.pivot = new Vector2(0, 1);
        var coinBadge = ThemeUI.CreateCircleBadge("CoinIcon", coinCard, ThemeUI.Colors.SolarGold, new Vector2(0, 1), new Vector2(22, -22), 62f);
        coinBadge.rectTransform.pivot = new Vector2(0, 1);
        ThemeUI.CreateIcon("CoinGlyph", coinBadge.transform, ThemeIcons.IconKind.Coin, ThemeUI.Colors.TextWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36, 36));
        ThemeUI.CreateLabel("CoinKicker", coinCard, "ECOCOIN", 15, FontStyles.Bold, ThemeUI.Colors.TextMuted, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(98, -18), new Vector2(276, 22)).characterSpacing = 6;
        hud.coinsText = ThemeUI.CreateLabel("CoinsText", coinCard, "100", 44, FontStyles.Bold, ThemeUI.Colors.TextDark, TextAlignmentOptions.MidlineLeft, new Vector2(0, 1), new Vector2(98, -62), new Vector2(276, 52));
        hud.coinsText.rectTransform.pivot = new Vector2(0f, 0.5f);
        hud.incomeText = ThemeUI.CreateLabel("IncomeText", coinCard, "", 17, FontStyles.Normal, ThemeUI.Colors.TextDark, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(22, -96), new Vector2(356, 26));

        // --- Top center: clean energy progress + mission ---
        var prog = ThemeUI.CreateCard("ProgressCard", root, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(620, 102), false);
        prog.pivot = new Vector2(0.5f, 1);
        ThemeUI.CreateLabel("ProgressKicker", prog, "ENERGI BERSIH DESA", 14, FontStyles.Bold, ThemeUI.Colors.TextMuted, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(24, -20), new Vector2(300, 22)).characterSpacing = 6;
        hud.energyPercentText = ThemeUI.CreateLabel("EnergyPercentText", prog, "0%", 30, FontStyles.Bold, ThemeUI.Colors.TextDark, TextAlignmentOptions.TopRight, new Vector2(1, 1), new Vector2(-24, -12), new Vector2(320, 44));
        hud.energyPercentText.rectTransform.pivot = new Vector2(1, 1);
        hud.energySlider = null;
        hud.segmentOnColor = ThemeUI.Colors.BtnNormal;
        hud.segmentOffColor = new Color(0.79f, 0.67f, 0.39f, 0.65f);
        hud.energySegments = ThemeUI.CreateSegmentedBar("EnergySegments", prog, new Vector2(0, 1), new Vector2(24, -66), new Vector2(572, 16), 5, 8f, 0, hud.segmentOnColor, hud.segmentOffColor);
        hud.energySegments[0].transform.parent.GetComponent<RectTransform>().pivot = new Vector2(0, 1);

        // --- Top left below CoinCard: mission card (diperbesar & sejajar 396px) ---
        var mission = ThemeUI.CreateCard("MissionPill", root, new Vector2(0, 1), new Vector2(28, -168), new Vector2(396, 140), false);
        mission.pivot = new Vector2(0, 1);
        var tag = ThemeUI.CreateSlicedBox("MissionTag", mission, ThemeUI.RibbonSprite, ThemeUI.Colors.GreenRibbon, new Vector2(0, 1), new Vector2(18, -14), new Vector2(128, 32));
        tag.pivot = new Vector2(0, 1);
        var tagLbl = ThemeUI.CreateLabel("MissionTagText", tag, "MISI AKTIF", 14.5f, FontStyles.Bold, ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124, 30));
        ThemeUI.AddTextShadow(tagLbl);
        hud.objectiveText = ThemeUI.CreateLabel("ObjectiveText", mission, "", 19, FontStyles.Bold, ThemeUI.Colors.TextDark, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(18, -54), new Vector2(360, 78));
        hud.objectiveText.rectTransform.pivot = new Vector2(0, 1);
        hud.objectiveText.enableAutoSizing = true;
        hud.objectiveText.fontSizeMin = 15; hud.objectiveText.fontSizeMax = 19.5f;
        hud.objectiveText.lineSpacing = 4f;

        // --- Top right: live weather ---
        var weather = ThemeUI.CreateCard("WeatherCard", root, new Vector2(1, 1), new Vector2(-28, -28), new Vector2(500, 114), false);
        weather.pivot = new Vector2(1, 1);
        hud.weatherText = ThemeUI.CreateLabel("WeatherText", weather, "Memuat cuaca Depok...", 17, FontStyles.Normal, ThemeUI.Colors.TextDark, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(22, -16), new Vector2(460, 84));
        hud.weatherText.rectTransform.pivot = new Vector2(0, 1);
        hud.weatherText.lineSpacing = 10;

        // --- Crosshair & controls (diperbesar, lebar 612px agar tidak bersinggungan dengan tengah/kanan) ---
        Img("Crosshair", root, circle, new Color(1, 1, 1, 0.8f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8));
        var hint = ThemeUI.CreateCard("ControlsHint", root, new Vector2(0, 0), new Vector2(28, 24), new Vector2(612, 64), false);
        hint.pivot = new Vector2(0, 0);
        var hintLbl = ThemeUI.CreateLabel("ControlsHintText", hint,
            "<b>WASD</b> Gerak  •  <b>Shift</b> Lari  •  <b>Space</b> Lompat  •  <b>E</b> Interaksi/Tukar  •  <b>Q</b> Lepas\n" +
            "<color=#1C4F12><b>T</b></color> Skill Tree  •  <b>Tab</b> Codex  •  <b>K</b> Kuis  •  <b>U</b> Upgrade  •  <b>P</b> Rebirth  •  <b>H</b> Panduan  •  <b>Esc</b> Jeda",
            13.8f, FontStyles.Normal, ThemeUI.Colors.TextDark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(588, 52));
        hintLbl.lineSpacing = 4.5f;

        // --- Toast: energy fact (y=214 agar 100% bebas dari ControlsHint, CarryBanner & UpgradePrompt) ---
        var toast = ThemeUI.CreateSlicedBox("ToastPanel", root, ThemeUI.CardSprite, ThemeUI.Colors.ToastBg, new Vector2(0.5f, 0), new Vector2(0, 214), new Vector2(820, 108));
        toast.pivot = new Vector2(0.5f, 0);
        toast.gameObject.AddComponent<CanvasGroup>();
        var toastRibbon = ThemeUI.CreateSlicedBox("ToastRibbon", toast, ThemeUI.RibbonSprite, ThemeUI.Colors.ToastKicker, new Vector2(0, 1), new Vector2(24, 12), new Vector2(260, 38));
        toastRibbon.pivot = new Vector2(0, 1);
        ThemeUI.CreateLabel("ToastKicker", toastRibbon, "FAKTA ENERGI | SDG 7", 14, FontStyles.Bold, ThemeUI.Colors.TextDark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 34));
        hud.toastText = ThemeUI.CreateLabel("ToastText", toast, "", 19, FontStyles.Bold, ThemeUI.Colors.ToastText, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(28, -36), new Vector2(804, 68));
        hud.toastText.rectTransform.pivot = new Vector2(0, 1);
        ThemeUI.AddTextShadow(hud.toastText, ThemeUI.Colors.ToastTextShadow);
        hud.toastText.enableAutoSizing = true; hud.toastText.fontSizeMin = 15; hud.toastText.fontSizeMax = 19;
        hud.toastPanel = toast.gameObject;
        toast.gameObject.SetActive(false);

        // --- Completed chip (auto-hide 5.5s, sejajar di bawah PrestigeIslandBadge) ---
        var badge = ThemeUI.CreateSlicedBox("CompletedBadge", root, ThemeUI.RibbonSprite, ThemeUI.Colors.GreenRibbon, new Vector2(0.5f, 1), new Vector2(0, -184), new Vector2(340, 40));
        badge.pivot = new Vector2(0.5f, 1);
        var badgeLbl = ThemeUI.CreateLabel("CompletedBadgeText", badge, "SDG 7 tercapai | Esc untuk menu", 15, FontStyles.Bold, ThemeUI.Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 40));
        ThemeUI.AddTextShadow(badgeLbl);
        hud.completedBadge = badge.gameObject;
        badge.gameObject.SetActive(false);

        // --- Attach/Configure PauseMenu, FeatureUIManager, HomeScreenManager ---
        var pm = canvasGo.GetComponent<PauseMenu>();
        if (pm == null) pm = canvasGo.AddComponent<PauseMenu>();
        pm.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_click.wav");

        if (canvasGo.GetComponent<FeatureUIManager>() == null)
            canvasGo.AddComponent<FeatureUIManager>();

        BuildHomeScreen(canvasGo);

        StyleWorldLabels();
        EditorUtility.SetDirty(hud);
        EditorUtility.SetDirty(pm);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvasGo.scene);
        Debug.Log("[Energi Bersih Quest] HUD restyled with warm cream & lime-green theme.");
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

    public static void RestyleAndBuildWindows()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/VillageTycoon.unity");
        Restyle();
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/VillageTycoon.unity" },
            locationPathName = "Builds/Windows/EnergiBersihQuest.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"[BATCH_BUILD] Result={report.summary.result} Errors={report.summary.totalErrors} Warnings={report.summary.totalWarnings} SizeMB={(report.summary.totalSize / (1024f * 1024f)):0.00} TimeSec={report.summary.totalTime.TotalSeconds:0.0}");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    static void BuildHomeScreen(GameObject canvasGo)
    {
        var homeMgr = canvasGo.GetComponent<HomeScreenManager>();
        if (homeMgr == null) homeMgr = canvasGo.AddComponent<HomeScreenManager>();
        homeMgr.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_click.wav");
        HomeScreenManager.BuildUI(homeMgr, canvasGo.transform, rounded, circle, font, fontBold);
        EditorUtility.SetDirty(homeMgr);
    }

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

    static Image Img(string name, Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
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
