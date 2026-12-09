using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Antarmuka mini-puzzle perakitan ringan untuk langkah seperti TiltAngle, WireColor, dan lainnya.
/// Dibangun otomatis saat runtime tanpa memerlukan prefab scene tambahan.
/// </summary>
public class AssemblyMiniPuzzleUI : MonoBehaviour
{
    public static AssemblyMiniPuzzleUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    struct CalibrationSpec
    {
        public string title;
        public string subtitle;
        public string unit;
        public float minVal;
        public float maxVal;
        public float targetMin;
        public float targetMax;
        public float startVal;
        public string hint;
    }

    private static readonly Dictionary<MiniPuzzleType, CalibrationSpec> CalibrationSpecs =
        new Dictionary<MiniPuzzleType, CalibrationSpec>
        {
            {
                MiniPuzzleType.TiltAngle,
                new CalibrationSpec
                {
                    title = "Kalibrasi Sudut Kemiringan Panel (TiltAngle)",
                    subtitle = "Atur sudut panel surya agar menangkap radiasi matahari optimal.",
                    unit = "°",
                    minVal = 0f,
                    maxVal = 60f,
                    targetMin = 20f,
                    targetMax = 35f,
                    startVal = 8f,
                    hint = "Zona optimal: 20° – 35°"
                }
            },
            {
                MiniPuzzleType.PipeSlope,
                new CalibrationSpec
                {
                    title = "Kalibrasi Kemiringan Pipa Pesat (PipeSlope)",
                    subtitle = "Atur kemiringan penstock agar debit air memutar turbin maksimal.",
                    unit = "°",
                    minVal = 5f,
                    maxVal = 55f,
                    targetMin = 25f,
                    targetMax = 38f,
                    startVal = 12f,
                    hint = "Zona optimal: 25° – 38°"
                }
            },
            {
                MiniPuzzleType.BladeBalance,
                new CalibrationSpec
                {
                    title = "Penyeimbangan Sudut Bilah Turbin (BladeBalance)",
                    subtitle = "Sesuaikan sudut pitch bilah rotor agar putaran stabil tanpa getaran.",
                    unit = "°",
                    minVal = 0f,
                    maxVal = 45f,
                    targetMin = 12f,
                    targetMax = 20f,
                    startVal = 35f,
                    hint = "Zona optimal: 12° – 20°"
                }
            },
            {
                MiniPuzzleType.PressureControl,
                new CalibrationSpec
                {
                    title = "Kontrol Tekanan Fluida Panas Bumi (PressureControl)",
                    subtitle = "Jaga tekanan injeksi reservoir EGS agar tetap aman dan produktif.",
                    unit = " bar",
                    minVal = 40f,
                    maxVal = 200f,
                    targetMin = 110f,
                    targetMax = 140f,
                    startVal = 65f,
                    hint = "Zona optimal: 110 – 140 bar"
                }
            },
            {
                MiniPuzzleType.KitePath,
                new CalibrationSpec
                {
                    title = "Ketinggian Lintasan Layang-Layang AWE (KitePath)",
                    subtitle = "Pilih ketinggian terbang untuk menangkap angin jet yang konsisten.",
                    unit = " m",
                    minVal = 100f,
                    maxVal = 600f,
                    targetMin = 300f,
                    targetMax = 420f,
                    startVal = 150f,
                    hint = "Zona optimal: 300 – 420 m"
                }
            }
        };

    struct SequenceSpec
    {
        public string title;
        public string subtitle;
        public string[] labels;
        public string[] choices;
        public int[] expectedChoiceIndices;
    }

    private static readonly Dictionary<MiniPuzzleType, SequenceSpec> SequenceSpecs =
        new Dictionary<MiniPuzzleType, SequenceSpec>
        {
            {
                MiniPuzzleType.WireColor,
                new SequenceSpec
                {
                    title = "Koneksi Kabel Inverter (WireColor)",
                    subtitle = "Klik tiap slot untuk mencocokkan warna kabel DC/AC ke terminal inverter.",
                    labels = new[] { "Terminal Positif (+ DC)", "Terminal Negatif (- DC)", "Terminal Grounding (PE)" },
                    choices = new[] { "Merah (+)", "Hitam (-)", "Hijau (Ground)" },
                    expectedChoiceIndices = new[] { 0, 1, 2 }
                }
            },
            {
                MiniPuzzleType.LayerStack,
                new SequenceSpec
                {
                    title = "Susunan Lapisan Tandem Perovskite (LayerStack)",
                    subtitle = "Urutkan lapisan sel tandem dari atas (cahaya masuk) ke bawah.",
                    labels = new[] { "Lapisan Atas (Cahaya Biru)", "Lapisan Tengah (Interkoneksi)", "Lapisan Bawah (Inframerah)" },
                    choices = new[] { "Sel Perovskite", "Lapisan Rekombinasi", "Sel Silikon" },
                    expectedChoiceIndices = new[] { 0, 1, 2 }
                }
            },
            {
                MiniPuzzleType.MembraneOrder,
                new SequenceSpec
                {
                    title = "Susunan Modul Membran Osmotik (MembraneOrder)",
                    subtitle = "Cocokkan aliran kompartemen air tawar, membran, dan air laut.",
                    labels = new[] { "Kompartemen Umpan", "Pemisah Selektif", "Kompartemen Tarik (Draw)" },
                    choices = new[] { "Air Tawar Sungai", "Membran Semi-Permeabel", "Air Laut Asin" },
                    expectedChoiceIndices = new[] { 0, 1, 2 }
                }
            }
        };

    private GameObject overlayRoot;
    private GameObject calibrationGroup;
    private GameObject sequenceGroup;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private TMP_Text feedbackText;

    private Slider calibrationSlider;
    private TMP_Text calibrationReadoutText;
    private Image calibrationBarFill;

    private readonly Button[] seqButtons = new Button[3];
    private readonly TMP_Text[] seqLabelTexts = new TMP_Text[3];
    private readonly TMP_Text[] seqValueTexts = new TMP_Text[3];
    private readonly int[] seqCurrentIndices = new int[3];

    private MiniPuzzleType activeType;
    private Action onSuccessCallback;
    private Action<string> onErrorCallback;
    private bool wasCursorLocked;
    private PlayerController cachedPlayer;

    public static AssemblyMiniPuzzleUI EnsureExists()
    {
        if (Instance != null) return Instance;
        AssemblyMiniPuzzleUI found = FindObjectOfType<AssemblyMiniPuzzleUI>(true);
        if (found != null)
        {
            Instance = found;
            return found;
        }
        GameObject go = new GameObject("AssemblyMiniPuzzleUI");
        Instance = go.AddComponent<AssemblyMiniPuzzleUI>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildUi();
        if (overlayRoot != null) overlayRoot.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        IsOpen = false;
    }

    void Update()
    {
        if (IsOpen && PauseMenu.IsPaused)
        {
            CloseWithoutCompleting();
        }
    }

    public void OpenPuzzle(MiniPuzzleType type, string stepName, Action onSuccess, Action<string> onError)
    {
        if (type == MiniPuzzleType.None)
        {
            onSuccess?.Invoke();
            return;
        }

        if (overlayRoot == null) BuildUi();

        activeType = type;
        onSuccessCallback = onSuccess;
        onErrorCallback = onError;

        cachedPlayer = FindObjectOfType<PlayerController>();
        wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
        if (cachedPlayer != null) cachedPlayer.SetInputEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        IsOpen = true;
        overlayRoot.SetActive(true);
        overlayRoot.transform.SetAsLastSibling();
        feedbackText.text = $"<color=#A9BCC4>Langkah aktif: <b>{stepName}</b></color>";

        if (CalibrationSpecs.TryGetValue(type, out CalibrationSpec cal))
        {
            calibrationGroup.SetActive(true);
            sequenceGroup.SetActive(false);
            titleText.text = cal.title;
            subtitleText.text = cal.subtitle;
            calibrationSlider.minValue = cal.minVal;
            calibrationSlider.maxValue = cal.maxVal;
            calibrationSlider.SetValueWithoutNotify(cal.startVal);
            UpdateCalibrationVisual(cal.startVal);
        }
        else if (SequenceSpecs.TryGetValue(type, out SequenceSpec seq))
        {
            calibrationGroup.SetActive(false);
            sequenceGroup.SetActive(true);
            titleText.text = seq.title;
            subtitleText.text = seq.subtitle;
            for (int i = 0; i < 3; i++)
            {
                seqLabelTexts[i].text = seq.labels[i];
                seqCurrentIndices[i] = (i + 1) % seq.choices.Length;
                RefreshSequenceButtonText(i, seq);
            }
        }
        else
        {
            CloseAndRestoreCursor();
            onSuccess?.Invoke();
        }
    }

    public void CancelForDisaster()
    {
        if (!IsOpen) return;
        CloseWithoutCompleting();
    }

    void CloseWithoutCompleting()
    {
        onSuccessCallback = null;
        onErrorCallback = null;
        CloseAndRestoreCursor();
    }

    void CloseAndRestoreCursor()
    {
        IsOpen = false;
        if (overlayRoot != null) overlayRoot.SetActive(false);
        if (cachedPlayer != null)
        {
            cachedPlayer.SetInputEnabled(true);
            cachedPlayer.SetCursorLocked(wasCursorLocked);
        }
        else
        {
            Cursor.lockState = wasCursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !wasCursorLocked;
        }
    }

    void OnCalibrationSliderChanged(float val)
    {
        UpdateCalibrationVisual(val);
    }

    void UpdateCalibrationVisual(float val)
    {
        if (!CalibrationSpecs.TryGetValue(activeType, out CalibrationSpec spec)) return;

        float center = 0.5f * (spec.targetMin + spec.targetMax);
        float halfSpan = Mathf.Max(1f, 0.5f * (spec.maxVal - spec.minVal));
        float eff = Mathf.Clamp01(1f - Mathf.Abs(val - center) / halfSpan);
        bool inZone = val >= spec.targetMin && val <= spec.targetMax;

        string colorHex = inZone ? "#3DDC84" : "#FFC93C";
        calibrationReadoutText.text =
            $"Nilai saat ini: <color={colorHex}><b>{val:F0}{spec.unit}</b></color>   •   " +
            $"Efisiensi: <color={colorHex}><b>{Mathf.RoundToInt(eff * 100f)}%</b></color>\n" +
            $"<size=80%><color=#A9BCC4>{spec.hint}</color></size>";

        if (calibrationBarFill != null)
        {
            calibrationBarFill.color = inZone ? new Color(0.24f, 0.86f, 0.52f) : new Color(1f, 0.79f, 0.24f);
            calibrationBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(eff), 1f);
        }
    }

    void OnCycleSequence(int slot)
    {
        if (!SequenceSpecs.TryGetValue(activeType, out SequenceSpec seq)) return;
        seqCurrentIndices[slot] = (seqCurrentIndices[slot] + 1) % seq.choices.Length;
        RefreshSequenceButtonText(slot, seq);
    }

    void RefreshSequenceButtonText(int slot, SequenceSpec seq)
    {
        int choiceIdx = seqCurrentIndices[slot];
        seqValueTexts[slot].text = seq.choices[choiceIdx];

        Image img = seqButtons[slot].GetComponent<Image>();
        if (img != null)
        {
            if (activeType == MiniPuzzleType.WireColor)
            {
                img.color = choiceIdx == 0
                    ? new Color(0.75f, 0.18f, 0.18f, 0.9f)
                    : choiceIdx == 1
                        ? new Color(0.14f, 0.16f, 0.20f, 0.95f)
                        : new Color(0.16f, 0.65f, 0.36f, 0.9f);
            }
            else
            {
                img.color = new Color(0.14f, 0.24f, 0.30f, 0.92f);
            }
        }
    }

    void OnConfirmClicked()
    {
        if (CalibrationSpecs.TryGetValue(activeType, out CalibrationSpec cal))
        {
            float val = calibrationSlider.value;
            if (val >= cal.targetMin && val <= cal.targetMax)
            {
                Action cb = onSuccessCallback;
                onSuccessCallback = null;
                CloseAndRestoreCursor();
                cb?.Invoke();
            }
            else
            {
                string msg = $"Belum tepat ({val:F0}{cal.unit}). {cal.hint}";
                feedbackText.text = $"<color=#FF6B6B>[X] {msg}</color>";
                onErrorCallback?.Invoke(msg);
            }
            return;
        }

        if (SequenceSpecs.TryGetValue(activeType, out SequenceSpec seq))
        {
            bool allMatch = true;
            for (int i = 0; i < 3; i++)
            {
                if (seqCurrentIndices[i] != seq.expectedChoiceIndices[i])
                {
                    allMatch = false;
                    break;
                }
            }

            if (allMatch)
            {
                Action cb = onSuccessCallback;
                onSuccessCallback = null;
                CloseAndRestoreCursor();
                cb?.Invoke();
            }
            else
            {
                string msg = "Urutan/warna koneksi masih ada yang tertukar. Periksa kembali tiap terminal!";
                feedbackText.text = $"<color=#FF6B6B>[X] {msg}</color>";
                onErrorCallback?.Invoke(msg);
            }
        }
    }

    void BuildUi()
    {
        EnsureEventSystem();

        GameObject canvasGo = new GameObject("MiniPuzzleCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        TMP_FontAsset font = AssemblyVisualBuilder.ResolveProjectFont();

        overlayRoot = new GameObject("MiniPuzzleOverlay", typeof(RectTransform), typeof(Image));
        RectTransform ort = overlayRoot.GetComponent<RectTransform>();
        ort.SetParent(canvasGo.transform, false);
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;
        overlayRoot.GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.07f, 0.72f);

        GameObject card = new GameObject("PuzzleCard", typeof(RectTransform), typeof(Image));
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.SetParent(ort, false);
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(680f, 470f);
        card.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.14f, 0.96f);

        titleText = CreateText("Title", crt, font, 26f, FontStyles.Bold, Color.white, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(32f, -28f), new Vector2(616f, 40f));
        subtitleText = CreateText("Subtitle", crt, font, 18f, FontStyles.Normal, new Color(0.76f, 0.84f, 0.87f), TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(32f, -72f), new Vector2(616f, 52f));

        // Calibration group
        calibrationGroup = new GameObject("CalibrationGroup", typeof(RectTransform));
        RectTransform calRt = calibrationGroup.GetComponent<RectTransform>();
        calRt.SetParent(crt, false);
        calRt.anchorMin = calRt.anchorMax = calRt.pivot = new Vector2(0.5f, 0.5f);
        calRt.anchoredPosition = new Vector2(0f, -10f);
        calRt.sizeDelta = new Vector2(600f, 200f);

        calibrationReadoutText = CreateText("Readout", calRt, font, 20f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(580f, 64f));

        calibrationSlider = CreateSlider(calRt, new Vector2(0f, -92f), new Vector2(540f, 32f));
        calibrationSlider.onValueChanged.AddListener(OnCalibrationSliderChanged);

        GameObject barBg = new GameObject("EffBarBg", typeof(RectTransform), typeof(Image));
        RectTransform barBgRt = barBg.GetComponent<RectTransform>();
        barBgRt.SetParent(calRt, false);
        barBgRt.anchorMin = barBgRt.anchorMax = barBgRt.pivot = new Vector2(0.5f, 1f);
        barBgRt.anchoredPosition = new Vector2(0f, -148f);
        barBgRt.sizeDelta = new Vector2(540f, 18f);
        barBg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

        GameObject barFill = new GameObject("EffBarFill", typeof(RectTransform), typeof(Image));
        RectTransform barFillRt = barFill.GetComponent<RectTransform>();
        barFillRt.SetParent(barBgRt, false);
        barFillRt.anchorMin = Vector2.zero;
        barFillRt.anchorMax = new Vector2(0.5f, 1f);
        barFillRt.pivot = new Vector2(0f, 0.5f);
        barFillRt.sizeDelta = Vector2.zero;
        calibrationBarFill = barFill.GetComponent<Image>();
        calibrationBarFill.color = new Color(0.24f, 0.86f, 0.52f);

        // Sequence / WireColor group
        sequenceGroup = new GameObject("SequenceGroup", typeof(RectTransform));
        RectTransform seqRt = sequenceGroup.GetComponent<RectTransform>();
        seqRt.SetParent(crt, false);
        seqRt.anchorMin = seqRt.anchorMax = seqRt.pivot = new Vector2(0.5f, 0.5f);
        seqRt.anchoredPosition = new Vector2(0f, -10f);
        seqRt.sizeDelta = new Vector2(616f, 210f);

        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            float y = -22f - i * 64f;
            seqLabelTexts[i] = CreateText("SlotLabel_" + i, seqRt, font, 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(10f, y), new Vector2(280f, 48f));

            GameObject btnGo = new GameObject("SlotBtn_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform brt = btnGo.GetComponent<RectTransform>();
            brt.SetParent(seqRt, false);
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = new Vector2(-10f, y);
            brt.sizeDelta = new Vector2(290f, 48f);
            btnGo.GetComponent<Image>().color = new Color(0.14f, 0.24f, 0.30f, 0.92f);

            Button b = btnGo.GetComponent<Button>();
            b.onClick.AddListener(() => OnCycleSequence(idx));
            seqButtons[i] = b;

            seqValueTexts[i] = CreateText("Value", brt, font, 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(270f, 42f));
        }

        feedbackText = CreateText("Feedback", crt, font, 17f, FontStyles.Normal, new Color(0.80f, 0.88f, 0.90f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(600f, 36f));

        GameObject confirmGo = new GameObject("ConfirmButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform confirmRt = confirmGo.GetComponent<RectTransform>();
        confirmRt.SetParent(crt, false);
        confirmRt.anchorMin = confirmRt.anchorMax = confirmRt.pivot = new Vector2(0.5f, 0f);
        confirmRt.anchoredPosition = new Vector2(0f, 28f);
        confirmRt.sizeDelta = new Vector2(280f, 52f);
        confirmGo.GetComponent<Image>().color = new Color(0.24f, 0.86f, 0.52f);
        confirmGo.GetComponent<Button>().onClick.AddListener(OnConfirmClicked);

        CreateText("ConfirmText", confirmRt, font, 20f, FontStyles.Bold, new Color(0.03f, 0.18f, 0.10f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 48f)).text = "Kunci & Pasang";
    }

    static TMP_Text CreateText(
        string name, RectTransform parent, TMP_FontAsset font, float size, FontStyles style,
        Color color, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Slider CreateSlider(RectTransform parent, Vector2 pos, Vector2 size)
    {
        GameObject root = new GameObject("CalibrationSlider", typeof(RectTransform), typeof(Slider));
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        RectTransform bgrt = bg.GetComponent<RectTransform>();
        bgrt.SetParent(rt, false);
        bgrt.anchorMin = new Vector2(0f, 0.3f);
        bgrt.anchorMax = new Vector2(1f, 0.7f);
        bgrt.offsetMin = Vector2.zero;
        bgrt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        RectTransform fart = fillArea.GetComponent<RectTransform>();
        fart.SetParent(rt, false);
        fart.anchorMin = new Vector2(0f, 0.3f);
        fart.anchorMax = new Vector2(1f, 0.7f);
        fart.offsetMin = Vector2.zero;
        fart.offsetMax = Vector2.zero;

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        RectTransform frt = fill.GetComponent<RectTransform>();
        frt.SetParent(fart, false);
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        fill.GetComponent<Image>().color = new Color(0.24f, 0.86f, 0.52f);

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        RectTransform hart = handleArea.GetComponent<RectTransform>();
        hart.SetParent(rt, false);
        hart.anchorMin = Vector2.zero;
        hart.anchorMax = Vector2.one;
        hart.offsetMin = new Vector2(10f, 0f);
        hart.offsetMax = new Vector2(-10f, 0f);

        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        RectTransform hrt = handle.GetComponent<RectTransform>();
        hrt.SetParent(hart, false);
        hrt.sizeDelta = new Vector2(26f, 34f);
        Image handleImg = handle.GetComponent<Image>();
        handleImg.color = Color.white;

        Slider slider = root.GetComponent<Slider>();
        slider.fillRect = frt;
        slider.handleRect = hrt;
        slider.targetGraphic = handleImg;
        return slider;
    }

    static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}
