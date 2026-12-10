using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Shared visual theme matching the warm cream & lime-green cartoon reference sheet.
// Generates crisp anti-aliased 9-sliced sprites once and provides reusable uGUI builders.
public static class ThemeUI
{
    public static class Colors
    {
        // Panel & container surfaces
        public static readonly Color CreamPanel = new Color(0.96f, 0.89f, 0.69f, 1f);       // #F5E3B0
        public static readonly Color CreamInset = new Color(0.90f, 0.80f, 0.54f, 1f);       // #E6CC8A
        public static readonly Color CreamRow = new Color(0.93f, 0.85f, 0.62f, 1f);         // #EDD99E
        public static readonly Color CreamDeep = new Color(0.79f, 0.67f, 0.39f, 1f);        // #C9AB63
        public static readonly Color OverlayDim = new Color(0.08f, 0.12f, 0.14f, 0.68f);
        public static readonly Color ScrimHome = new Color(0.06f, 0.11f, 0.13f, 0.28f);

        // Ribbon & glossy accents
        public static readonly Color GreenRibbon = new Color(0.50f, 0.84f, 0.25f, 1f);      // #80D640
        public static readonly Color GreenDark = new Color(0.11f, 0.31f, 0.07f, 1f);        // #1C4F12
        public static readonly Color GoldBanner = new Color(0.97f, 0.68f, 0.10f, 1f);       // #F7AD1A
        public static readonly Color GoldStar = new Color(1.00f, 0.82f, 0.18f, 1f);         // #FFD12E
        public static readonly Color GoldDark = new Color(0.58f, 0.35f, 0.02f, 1f);         // #945905
        public static readonly Color StarOff = new Color(0.75f, 0.66f, 0.44f, 0.55f);

        // 4-state button tint palette (multiplied with glossy white sprite)
        public static readonly Color BtnNormal = new Color(0.49f, 0.83f, 0.24f, 1f);        // #7DD43D
        public static readonly Color BtnHover = new Color(1.00f, 0.74f, 0.18f, 1f);         // #FFBD2E
        public static readonly Color BtnClicked = new Color(0.95f, 0.33f, 0.22f, 1f);       // #F25438
        public static readonly Color BtnDisabled = new Color(0.54f, 0.57f, 0.60f, 1f);      // #8A9199

        public static readonly Color BtnSecondaryNormal = new Color(0.87f, 0.76f, 0.48f, 1f);
        public static readonly Color BtnDangerNormal = new Color(0.92f, 0.34f, 0.25f, 1f);
        public static readonly Color BtnInfoNormal = new Color(0.22f, 0.63f, 0.89f, 1f);

        // Semantic & energy colors
        public static readonly Color TextDark = new Color(0.24f, 0.18f, 0.09f, 1f);         // #3D2E17
        public static readonly Color TextMuted = new Color(0.46f, 0.37f, 0.22f, 1f);        // #755E38
        public static readonly Color TextWhite = new Color(0.99f, 0.99f, 0.97f, 1f);
        public static readonly Color TextShadow = new Color(0.12f, 0.25f, 0.06f, 0.45f);
        public static readonly Color SolarGold = new Color(0.96f, 0.72f, 0.12f, 1f);
        public static readonly Color WindGreen = new Color(0.32f, 0.78f, 0.30f, 1f);
        public static readonly Color HydroBlue = new Color(0.22f, 0.63f, 0.89f, 1f);
        public static readonly Color HydroDark = new Color(0.10f, 0.36f, 0.56f, 1f);        // #1A5C8F
        public static readonly Color ErrorRed = new Color(0.78f, 0.17f, 0.14f, 1f);

        // Toast notification banner (deep forest green for crisp contrast)
        public static readonly Color ToastBg = new Color(1.00f, 0.74f, 0.18f, 1f);            // #FFBD2E
        public static readonly Color ToastKicker = new Color(0.24f, 0.18f, 0.06f, 0.85f);     // Dark brown/black for kicker
        public static readonly Color ToastText = new Color(0.10f, 0.09f, 0.07f, 1f);          // Near-black (#1A1712)
        public static readonly Color ToastTextShadow = new Color(0f, 0f, 0f, 0f);             // Transparent (no shadow)

        // High-contrast overrides
        public static readonly Color HighContrastPanel = new Color(0.99f, 0.96f, 0.86f, 1f);
        public static readonly Color HighContrastText = new Color(0.08f, 0.06f, 0.03f, 1f);
    }

    public enum ButtonRole
    {
        Primary,
        Secondary,
        Danger
    }

    private static Sprite cardSprite;
    private static Sprite insetSprite;
    private static Sprite ribbonSprite;
    private static Sprite buttonSprite;
    private static Sprite bannerSprite;
    private static Sprite circleSprite;
    private static Sprite compassDialSprite;
    private static Sprite compassNeedleSprite;
    private static Sprite compassTargetArrowSprite;
    private static TMP_FontAsset cachedFont;
    private static TMP_FontAsset cachedFontBold;

    public static void EnsureAssets(TMP_FontAsset font = null, TMP_FontAsset fontBold = null)
    {
        if (font != null) cachedFont = font;
        if (fontBold != null) cachedFontBold = fontBold;
        if (cachedFont == null) FindFontsInProjectOrScene();

        if (cardSprite == null) cardSprite = BuildBorderedCardSprite("Theme_Card", 96, 22f, 4f, new Color(1f, 0.99f, 0.95f), new Color(0.84f, 0.73f, 0.46f), true);
        if (insetSprite == null) insetSprite = BuildBorderedCardSprite("Theme_Inset", 64, 14f, 2f, new Color(0.80f, 0.68f, 0.42f), new Color(0.96f, 0.90f, 0.72f), false);
        if (ribbonSprite == null) ribbonSprite = BuildGlossyPillSprite("Theme_Ribbon", 96, 16f, 3f, true);
        if (buttonSprite == null) buttonSprite = BuildGlossyPillSprite("Theme_Button", 96, 18f, 3f, true);
        if (bannerSprite == null) bannerSprite = BuildBorderedCardSprite("Theme_Banner", 96, 20f, 4f, Color.white, new Color(0.85f, 0.56f, 0.05f), true);
        if (circleSprite == null) circleSprite = BuildCircleGlossSprite("Theme_Circle", 64);
        if (compassDialSprite == null) compassDialSprite = BuildCompassDialSprite("Theme_CompassDial", 128);
        if (compassNeedleSprite == null) compassNeedleSprite = BuildCompassNeedleSprite("Theme_CompassNeedle", 128);
        if (compassTargetArrowSprite == null) compassTargetArrowSprite = BuildCompassTargetArrowSprite("Theme_CompassTargetArrow", 128);
    }

    public static Sprite CardSprite { get { EnsureAssets(); return cardSprite; } }
    public static Sprite InsetSprite { get { EnsureAssets(); return insetSprite; } }
    public static Sprite RibbonSprite { get { EnsureAssets(); return ribbonSprite; } }
    public static Sprite ButtonSprite { get { EnsureAssets(); return buttonSprite; } }
    public static Sprite BannerSprite { get { EnsureAssets(); return bannerSprite; } }
    public static Sprite CircleSprite { get { EnsureAssets(); return circleSprite; } }
    public static Sprite CompassDialSprite { get { EnsureAssets(); return compassDialSprite; } }
    public static Sprite CompassNeedleSprite { get { EnsureAssets(); return compassNeedleSprite; } }
    public static Sprite CompassTargetArrowSprite { get { EnsureAssets(); return compassTargetArrowSprite; } }
    public static TMP_FontAsset FontRegular { get { EnsureAssets(); return cachedFont; } }
    public static TMP_FontAsset FontBold { get { EnsureAssets(); return cachedFontBold != null ? cachedFontBold : cachedFont; } }

    static void FindFontsInProjectOrScene()
    {
        foreach (var tmp in UnityEngine.Object.FindObjectsOfType<TMP_Text>(true))
        {
            if (tmp.font == null) continue;
            if (cachedFontBold == null && tmp.font.name.Contains("ExtraBold")) cachedFontBold = tmp.font;
            else if (cachedFont == null && tmp.font.name.Contains("Medium")) cachedFont = tmp.font;
        }
        if (cachedFont == null) cachedFont = TMP_Settings.defaultFontAsset;
        if (cachedFontBold == null) cachedFontBold = cachedFont;
    }

    public static float FontScaleMultiplier => GameSettings.LargeText ? 1.15f : 1f;
    public static Color ActivePanelColor => GameSettings.HighContrast ? Colors.HighContrastPanel : Colors.CreamPanel;
    public static Color ActiveTextColor => GameSettings.HighContrast ? Colors.HighContrastText : Colors.TextDark;

    public static RectTransform CreateOverlay(string name, Transform parent, Color? color = null, bool blockRaycasts = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.color = color ?? Colors.OverlayDim;
        img.raycastTarget = blockRaycasts;
        return rt;
    }

    public static RectTransform CreateCard(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, bool isInset = false)
    {
        EnsureAssets();
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = isInset ? insetSprite : cardSprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = isInset ? Colors.CreamInset : ActivePanelColor;
        img.raycastTarget = false;

        float minSide = Mathf.Min(size.x, size.y);
        if (minSide > 0f && minSide < 64f)
            img.pixelsPerUnitMultiplier = 64f / minSide;

        return rt;
    }

    // Builds a warm cream card with a top-center green ribbon header overlapping its top edge.
    public static RectTransform CreateRibbonCard(
        string name, Transform parent, string headerTitle, Vector2 size,
        float ribbonWidth = 300f, Action onClose = null)
    {
        var card = CreateCard(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, size, false);
        card.GetComponent<UnityEngine.UI.Image>().raycastTarget = true; // blocks click-through inside card

        var ribbon = CreateSlicedBox("RibbonHeader", card, ribbonSprite, Colors.GreenRibbon,
            new Vector2(0.5f, 1f), new Vector2(0f, 12f), new Vector2(ribbonWidth, 54f));
        ribbon.pivot = new Vector2(0.5f, 1f);

        var title = CreateLabel("RibbonTitle", ribbon, headerTitle.ToUpperInvariant(), 23f, FontStyles.Bold,
            Colors.TextWhite, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f),
            new Vector2(ribbonWidth - 24f, 44f));
        AddTextShadow(title);

        if (onClose != null)
        {
            CreateCloseButton(card, onClose);
        }

        return card;
    }

    public static UnityEngine.UI.Button CreateCloseButton(Transform card, Action onClose)
    {
        EnsureAssets();
        var btn = CreateIconButton("CloseButton", card, ThemeIcons.IconKind.Cross, new Vector2(1f, 1f), new Vector2(12f, 12f),
            48f, ButtonRole.Danger, () => onClose?.Invoke(), Colors.TextWhite, 0.46f);
        btn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
        return btn;
    }

    public static UnityEngine.UI.Image CreateIcon(
        string name, Transform parent, ThemeIcons.IconKind kind, Color color,
        Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = ThemeIcons.Get(kind);
        img.type = UnityEngine.UI.Image.Type.Simple;
        img.preserveAspect = true;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static UnityEngine.UI.Button CreateIconButton(
        string name, Transform parent, ThemeIcons.IconKind kind, Vector2 anchor, Vector2 pos, float diameter,
        ButtonRole role, UnityAction onClick, Color? iconColor = null, float iconRatio = 0.54f)
    {
        EnsureAssets();
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(diameter, diameter);

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = circleSprite;
        img.type = UnityEngine.UI.Image.Type.Simple;
        img.preserveAspect = true;
        img.color = Color.white;
        img.raycastTarget = true;

        var btn = go.GetComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;

        var colors = btn.colors;
        colors.normalColor = role == ButtonRole.Primary
            ? Colors.BtnNormal
            : (role == ButtonRole.Danger ? Colors.BtnDangerNormal : Colors.BtnSecondaryNormal);
        colors.highlightedColor = Colors.BtnHover;
        colors.pressedColor = Colors.BtnClicked;
        colors.disabledColor = Colors.BtnDisabled;
        colors.selectedColor = colors.normalColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        var nav = btn.navigation;
        nav.mode = UnityEngine.UI.Navigation.Mode.None;
        btn.navigation = nav;

        if (onClick != null)
            btn.onClick.AddListener(onClick);

        Color ic = iconColor ?? (role == ButtonRole.Secondary ? ActiveTextColor : Colors.TextWhite);
        float iconSize = diameter * iconRatio;
        CreateIcon("Icon", rt, kind, ic, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(iconSize, iconSize));
        return btn;
    }

    public static UnityEngine.UI.Image CreateProgressBar(
        string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
        float fillNormalized, Color fillColor, out RectTransform fillRect)
    {
        EnsureAssets();
        var track = CreateSlicedBox(name, parent, insetSprite, Colors.CreamDeep, anchor, pos, size);
        var fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(track, false);
        fillArea.anchorMin = Vector2.zero;
        fillArea.anchorMax = Vector2.one;
        fillArea.offsetMin = new Vector2(4f, 4f);
        fillArea.offsetMax = new Vector2(-4f, -4f);

        fillRect = CreateSlicedBox("Fill", fillArea, ribbonSprite, fillColor, Vector2.zero, Vector2.zero, Vector2.zero);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(Mathf.Clamp01(fillNormalized), 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        return fillRect.GetComponent<UnityEngine.UI.Image>();
    }

    public static UnityEngine.UI.Image[] CreateSegmentedBar(
        string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
        int segmentCount, float gap, int activeCount, Color onColor, Color offColor)
    {
        EnsureAssets();
        var row = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(parent, false);
        row.anchorMin = row.anchorMax = row.pivot = anchor;
        row.anchoredPosition = pos;
        row.sizeDelta = size;

        var segs = new UnityEngine.UI.Image[segmentCount];
        float w = (size.x - gap * (segmentCount - 1)) / Mathf.Max(1, segmentCount);
        for (int i = 0; i < segmentCount; i++)
        {
            var box = CreateSlicedBox($"Seg_{i + 1}", row, buttonSprite, i < activeCount ? onColor : offColor,
                new Vector2(0f, 0.5f), new Vector2(i * (w + gap), 0f), new Vector2(w, size.y));
            box.pivot = new Vector2(0f, 0.5f);
            segs[i] = box.GetComponent<UnityEngine.UI.Image>();
        }
        return segs;
    }

    public static RectTransform CreateSlicedBox(
        string name, Transform parent, Sprite sprite, Color color,
        Vector2 anchor, Vector2 pos, Vector2 size)
    {
        EnsureAssets();
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = sprite != null ? sprite : insetSprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;

        float minSide = Mathf.Min(size.x, size.y);
        if (minSide > 0f && minSide < 56f)
            img.pixelsPerUnitMultiplier = 56f / minSide;

        return rt;
    }

    public static UnityEngine.UI.Image CreateCircleBadge(
        string name, Transform parent, Color color, Vector2 anchor, Vector2 pos, float diameter)
    {
        EnsureAssets();
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(diameter, diameter);

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = circleSprite;
        img.type = UnityEngine.UI.Image.Type.Simple;
        img.preserveAspect = true;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static UnityEngine.UI.Button CreateGlossyButton(
        string name, Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size,
        ButtonRole role, UnityAction onClick, float fontSize = 21f, Sprite overrideSprite = null)
    {
        EnsureAssets();
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = overrideSprite != null ? overrideSprite : buttonSprite;
        img.type = overrideSprite == circleSprite ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
        img.color = Color.white;
        img.raycastTarget = true;

        float minSide = Mathf.Min(size.x, size.y);
        if (img.type == UnityEngine.UI.Image.Type.Sliced && minSide > 0f && minSide < 56f)
            img.pixelsPerUnitMultiplier = 56f / minSide;

        var btn = go.GetComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;

        var colors = btn.colors;
        colors.normalColor = role == ButtonRole.Primary
            ? Colors.BtnNormal
            : (role == ButtonRole.Danger ? Colors.BtnDangerNormal : Colors.BtnSecondaryNormal);
        colors.highlightedColor = Colors.BtnHover;
        colors.pressedColor = Colors.BtnClicked;
        colors.disabledColor = Colors.BtnDisabled;
        colors.selectedColor = colors.normalColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        var nav = btn.navigation;
        nav.mode = UnityEngine.UI.Navigation.Mode.None;
        btn.navigation = nav;

        if (onClick != null)
            btn.onClick.AddListener(onClick);

        Color textColor = role == ButtonRole.Secondary ? ActiveTextColor : Colors.TextWhite;
        var label = CreateLabel("Label", rt, text, fontSize, FontStyles.Bold, textColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f),
            new Vector2(Mathf.Max(16f, size.x - 16f), size.y));

        if (role != ButtonRole.Secondary)
            AddTextShadow(label);

        return btn;
    }

    public static TextMeshProUGUI CreateLabel(
        string name, Transform parent, string text, float sizePx, FontStyles style, Color color,
        TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        EnsureAssets();
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var t = go.GetComponent<TextMeshProUGUI>();
        bool bold = (style & FontStyles.Bold) != 0;
        var font = bold ? FontBold : FontRegular;
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = sizePx * FontScaleMultiplier;
        t.fontStyle = bold ? (style & ~FontStyles.Bold) : style;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }

    public static UnityEngine.UI.Slider CreateThemedSlider(
        string name, Transform parent, float min, float max, bool wholeNumbers,
        Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor)
    {
        EnsureAssets();
        var track = CreateSlicedBox(name, parent, insetSprite, Colors.CreamDeep, anchor, pos, size);
        track.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(track, false);
        fillArea.anchorMin = Vector2.zero;
        fillArea.anchorMax = Vector2.one;
        fillArea.offsetMin = new Vector2(4f, 4f);
        fillArea.offsetMax = new Vector2(-4f, -4f);

        var fill = CreateSlicedBox("Fill", fillArea, ribbonSprite, fillColor, Vector2.zero, Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.sizeDelta = Vector2.zero;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
        handleArea.SetParent(track, false);
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.sizeDelta = new Vector2(-24f, 0f);

        var handle = CreateCircleBadge("Handle", handleArea, Colors.BtnHover, new Vector2(0.5f, 0.5f), Vector2.zero, 28f);
        handle.raycastTarget = true;

        var slider = track.gameObject.AddComponent<UnityEngine.UI.Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = wholeNumbers;

        var nav = slider.navigation;
        nav.mode = UnityEngine.UI.Navigation.Mode.None;
        slider.navigation = nav;
        return slider;
    }

    public static UnityEngine.UI.Toggle CreatePillToggle(
        string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        EnsureAssets();
        var track = CreateSlicedBox(name, parent, insetSprite, Colors.CreamDeep, anchor, pos, size);
        track.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

        var check = CreateSlicedBox("Checkmark", track, buttonSprite, Colors.BtnNormal,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 8f, size.y - 8f));
        var onLabel = CreateLabel("OnText", check, "ON", 13f, FontStyles.Bold, Colors.TextWhite,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 8f, size.y - 8f));
        AddTextShadow(onLabel);

        var offLabel = CreateLabel("OffText", track, "OFF", 13f, FontStyles.Bold, Colors.TextMuted,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        offLabel.transform.SetAsFirstSibling();

        var toggle = track.gameObject.AddComponent<UnityEngine.UI.Toggle>();
        toggle.targetGraphic = track.GetComponent<UnityEngine.UI.Image>();
        toggle.graphic = check.GetComponent<UnityEngine.UI.Image>();
        var nav = toggle.navigation;
        nav.mode = UnityEngine.UI.Navigation.Mode.None;
        toggle.navigation = nav;
        return toggle;
    }

    public static TMP_InputField CreateInputField(
        string name, Transform parent, string placeholderText, bool isPassword,
        Vector2 anchor, Vector2 pos, Vector2 size)
    {
        EnsureAssets();
        var root = CreateSlicedBox(name, parent, insetSprite, Colors.CreamRow, anchor, pos, size);
        root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

        var viewport = new GameObject("Text Area", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D)).GetComponent<RectTransform>();
        viewport.SetParent(root, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(16f, 6f);
        viewport.offsetMax = new Vector2(-16f, -6f);

        var placeholder = CreateLabel("Placeholder", viewport, placeholderText, 19f, FontStyles.Normal,
            Colors.TextMuted, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.zero, Vector2.zero);
        placeholder.rectTransform.anchorMin = Vector2.zero;
        placeholder.rectTransform.anchorMax = Vector2.one;
        placeholder.rectTransform.offsetMin = Vector2.zero;
        placeholder.rectTransform.offsetMax = Vector2.zero;

        var textComp = CreateLabel("Text", viewport, "", 19f, FontStyles.Bold,
            ActiveTextColor, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.zero, Vector2.zero);
        textComp.rectTransform.anchorMin = Vector2.zero;
        textComp.rectTransform.anchorMax = Vector2.one;
        textComp.rectTransform.offsetMin = Vector2.zero;
        textComp.rectTransform.offsetMax = Vector2.zero;
        textComp.enableWordWrapping = false;

        var input = root.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = viewport;
        input.textComponent = textComp;
        input.placeholder = placeholder;
        input.fontAsset = FontRegular;
        input.pointSize = 19f * FontScaleMultiplier;
        input.contentType = isPassword ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
        return input;
    }

    public static RectTransform CreateScrollArea(
        string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, out RectTransform content)
    {
        EnsureAssets();
        var root = CreateCard(name, parent, anchor, pos, size, true);
        root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D)).GetComponent<RectTransform>();
        viewport.SetParent(root, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(10f, 10f);
        viewport.offsetMax = new Vector2(-10f, -10f);

        content = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);

        var vlg = content.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var fitter = content.GetComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        var scroll = root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 28f;
        return root;
    }

    public static void AddTextShadow(TMP_Text text, Color? shadowColor = null)
    {
        if (text == null) return;
        var shadow = text.GetComponent<UnityEngine.UI.Shadow>();
        if (shadow == null) shadow = text.gameObject.AddComponent<UnityEngine.UI.Shadow>();
        shadow.effectColor = shadowColor ?? Colors.TextShadow;
        shadow.effectDistance = new Vector2(0f, -2f);
    }

    // --- Procedural Anti-Aliased 9-Sliced Sprites ---

    static float RoundedRectSdf(float x, float y, float halfW, float halfH, float radius)
    {
        float qx = Mathf.Abs(x) - (halfW - radius);
        float qy = Mathf.Abs(y) - (halfH - radius);
        return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
    }

    static Sprite BuildBorderedCardSprite(string name, int size, float radius, float border, Color outerColor, Color innerTone, bool bottomShadow)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = name;
        float half = size * 0.5f;
        float shadowPad = bottomShadow ? 4f : 0f;
        float halfH = half - shadowPad * 0.5f;

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float px = x + 0.5f - half;
            float py = y + 0.5f - (half + shadowPad * 0.5f);
            float d = RoundedRectSdf(px, py, half - 1f, halfH - 1f, radius);
            float alpha = Mathf.Clamp01(0.5f - d);

            Color c = Color.white;
            if (d > -border)
            {
                c = outerColor;
            }
            else if (d > -(border + 2.5f))
            {
                c = Color.Lerp(innerTone, outerColor, 0.25f);
            }

            if (bottomShadow && alpha < 0.99f)
            {
                float dShadow = RoundedRectSdf(px, y + 0.5f - (half - shadowPad * 0.5f), half - 1f, halfH - 1f, radius);
                float shAlpha = Mathf.Clamp01(0.5f - dShadow) * 0.28f;
                if (shAlpha > alpha)
                {
                    c = new Color(0.25f, 0.18f, 0.08f, shAlpha);
                    alpha = shAlpha;
                }
            }

            tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
        }

        tex.Apply();
        int b = Mathf.RoundToInt(radius + 4);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    static Sprite BuildGlossyPillSprite(string name, int size, float radius, float whiteBorder, bool topHighlight)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = name;
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float px = x + 0.5f - half;
            float py = y + 0.5f - half;
            float d = RoundedRectSdf(px, py, half - 1f, half - 3f, radius);
            float alpha = Mathf.Clamp01(0.5f - d);

            // Base grayscale luminance so ColorBlock tint stays vivid
            float v = 1f;
            if (d > -whiteBorder)
            {
                // Subtle bright rim
                v = 1f;
            }
            else
            {
                float ny = (float)y / size;
                if (topHighlight && ny > 0.56f && ny < 0.88f)
                    v = 1.0f;
                else if (ny < 0.22f)
                    v = 0.82f;
                else
                    v = 0.93f;
            }

            if (alpha < 0.99f)
            {
                float dShadow = RoundedRectSdf(px, py + 3f, half - 1f, half - 3f, radius);
                float shAlpha = Mathf.Clamp01(0.5f - dShadow) * 0.25f;
                if (shAlpha > alpha)
                {
                    tex.SetPixel(x, y, new Color(0.15f, 0.12f, 0.06f, shAlpha));
                    continue;
                }
            }

            tex.SetPixel(x, y, new Color(v, v, v, alpha));
        }

        tex.Apply();
        int b = Mathf.RoundToInt(radius + 4);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    static Sprite BuildCircleGlossSprite(string name, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = name;
        float half = size * 0.5f;
        float radius = half - 2f;

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float px = x + 0.5f - half;
            float py = y + 0.5f - half;
            float d = Mathf.Sqrt(px * px + py * py) - radius;
            float alpha = Mathf.Clamp01(0.5f - d);
            float v = (d > -3.5f) ? 1f : (y > size * 0.55f ? 1f : (y < size * 0.22f ? 0.84f : 0.94f));
            tex.SetPixel(x, y, new Color(v, v, v, alpha));
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static void ApplyGlossyButtonRole(UnityEngine.UI.Button btn, ButtonRole role, bool? setTextShadow = null)
    {
        if (btn == null) return;
        EnsureAssets();
        if (btn.targetGraphic is UnityEngine.UI.Image img)
        {
            if (img.sprite == null) img.sprite = buttonSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = Color.white;
        }
        var colors = btn.colors;
        colors.normalColor = role == ButtonRole.Primary
            ? Colors.BtnNormal
            : (role == ButtonRole.Danger ? Colors.BtnDangerNormal : Colors.BtnSecondaryNormal);
        colors.highlightedColor = Colors.BtnHover;
        colors.pressedColor = Colors.BtnClicked;
        colors.disabledColor = Colors.BtnDisabled;
        colors.selectedColor = colors.normalColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.color = role == ButtonRole.Secondary ? ActiveTextColor : Colors.TextWhite;
            bool wantShadow = setTextShadow ?? (role != ButtonRole.Secondary);
            var sh = label.GetComponent<UnityEngine.UI.Shadow>();
            if (wantShadow) AddTextShadow(label);
            else if (sh != null) UnityEngine.Object.Destroy(sh);
        }
    }

    static Sprite BuildCompassDialSprite(string name, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = size * 0.5f;
        float outerR = half - 2f;
        float bezelInner = outerR - 8f;
        float faceR = bezelInner - 2f;

        Color rimWhite = new Color(1f, 0.99f, 0.94f, 1f);
        Color brassGold = new Color(0.84f, 0.63f, 0.22f, 1f);
        Color brassDark = new Color(0.52f, 0.36f, 0.12f, 1f);
        Color faceTop = new Color(0.99f, 0.95f, 0.83f, 1f);
        Color faceBot = new Color(0.90f, 0.82f, 0.58f, 1f);
        Color tickDark = new Color(0.32f, 0.23f, 0.11f, 0.9f);
        Color tickRed = new Color(0.84f, 0.22f, 0.16f, 1f);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float px = x + 0.5f - half;
            float py = y + 0.5f - half;
            float r = Mathf.Sqrt(px * px + py * py);
            float alpha = Mathf.Clamp01(0.5f - (r - outerR));
            if (alpha <= 0.001f)
            {
                tex.SetPixel(x, y, Color.clear);
                continue;
            }

            Color c;
            if (r > outerR - 2.4f)
            {
                c = rimWhite;
            }
            else if (r > bezelInner)
            {
                float ny = (py / outerR) * 0.5f + 0.5f;
                c = Color.Lerp(brassDark, brassGold, Mathf.Clamp01(ny * 1.15f));
            }
            else if (r > faceR)
            {
                c = brassDark;
            }
            else
            {
                float ny = (py / faceR) * 0.5f + 0.5f;
                c = Color.Lerp(faceBot, faceTop, ny);

                // Subtle inner compass ring
                float innerRing = Mathf.Abs(r - faceR * 0.72f);
                if (innerRing < 1.2f)
                    c = Color.Lerp(c, brassDark, (1f - innerRing / 1.2f) * 0.28f);

                // 8 directional ticks around perimeter
                float ang = Mathf.Atan2(px, py); // 0 = top (North)
                float sectorStep = Mathf.PI * 0.25f;
                float nearest = Mathf.Round(ang / sectorStep) * sectorStep;
                float dAng = Mathf.Abs(ang - nearest) * r;
                bool isCardinal = Mathf.Abs(Mathf.Round(ang / sectorStep)) % 2 == 0;
                float tickLen = isCardinal ? 9f : 5.5f;
                float tickHalfW = isCardinal ? 1.8f : 1.15f;
                if (r > faceR - tickLen && r < faceR - 1.5f && dAng < tickHalfW)
                {
                    bool isNorth = Mathf.Abs(nearest) < 0.05f && py > 0f;
                    float tAlpha = Mathf.Clamp01(1f - (dAng / tickHalfW) * 0.4f);
                    c = Color.Lerp(c, isNorth ? tickRed : tickDark, tAlpha);
                }
            }

            tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite BuildCompassNeedleSprite(string name, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = size * 0.5f;
        float scale = half - 6f;

        Color northLight = new Color(0.96f, 0.28f, 0.20f, 1f);
        Color northDark = new Color(0.76f, 0.15f, 0.12f, 1f);
        Color southLight = new Color(0.96f, 0.93f, 0.84f, 1f);
        Color southDark = new Color(0.70f, 0.64f, 0.52f, 1f);
        Color outlineCol = new Color(0.24f, 0.16f, 0.07f, 1f);
        Color pinGold = new Color(1.00f, 0.82f, 0.20f, 1f);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x + 0.5f - half) / scale;
            float ny = (y + 0.5f - half) / scale;

            // Diamond needle pointing UP (+Y = North tip at +0.76, South tail at -0.62)
            float halfWidth = 0.21f;
            float dNorth = TriangleSdf(nx, ny, new Vector2(-halfWidth, 0f), new Vector2(halfWidth, 0f), new Vector2(0f, 0.78f));
            float dSouth = TriangleSdf(nx, ny, new Vector2(-halfWidth * 0.88f, 0f), new Vector2(halfWidth * 0.88f, 0f), new Vector2(0f, -0.62f));
            float dPin = Mathf.Sqrt(nx * nx + ny * ny) - 0.16f;
            float dAll = Mathf.Min(Mathf.Min(dNorth, dSouth), dPin);

            float alpha = Mathf.Clamp01(0.5f - dAll * scale);
            if (alpha <= 0.001f)
            {
                tex.SetPixel(x, y, Color.clear);
                continue;
            }

            Color c;
            if (dPin < 0.02f)
            {
                c = dPin > -0.045f ? outlineCol : pinGold;
            }
            else if (dAll > -0.045f)
            {
                c = outlineCol;
            }
            else if (ny >= 0f)
            {
                c = nx < 0f ? northLight : northDark;
            }
            else
            {
                c = nx < 0f ? southLight : southDark;
            }

            tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite BuildCompassTargetArrowSprite(string name, int size)
    {
        // Orbiting chevron marker near the top rim (+Y) that rotates around compass center to point at objective
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = size * 0.5f;
        float scale = half - 2f;

        Color fill = new Color(0.45f, 0.90f, 0.22f, 1f);
        Color rim = new Color(0.11f, 0.31f, 0.07f, 1f);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x + 0.5f - half) / scale;
            float ny = (y + 0.5f - half) / scale;

            float dTri = TriangleSdf(nx, ny, new Vector2(-0.18f, 0.72f), new Vector2(0.18f, 0.72f), new Vector2(0f, 0.99f));
            float alpha = Mathf.Clamp01(0.5f - dTri * scale);
            if (alpha <= 0.001f)
            {
                tex.SetPixel(x, y, Color.clear);
                continue;
            }

            Color c = dTri > -0.045f ? rim : fill;
            tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static float TriangleSdf(float px, float py, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 p = new Vector2(px, py);
        Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
        Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Mathf.Max(0.0001f, Vector2.Dot(e0, e0)));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Mathf.Max(0.0001f, Vector2.Dot(e1, e1)));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Mathf.Max(0.0001f, Vector2.Dot(e2, e2)));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(
            Vector2.Min(new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                        new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
            new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }
}
