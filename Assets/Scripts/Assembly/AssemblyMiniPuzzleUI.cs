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
[DefaultExecutionOrder(-50)]
public class AssemblyMiniPuzzleUI : MonoBehaviour
{
    public static AssemblyMiniPuzzleUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    sealed class CalibrationSpec
    {
        public readonly string title, instruction, unit, lesson;
        public readonly int min, max, low, high, start;

        public CalibrationSpec(string title, string instruction, string unit, int min, int max,
            int low, int high, int start, string lesson)
        {
            this.title = title;
            this.instruction = instruction;
            this.unit = unit;
            this.min = min;
            this.max = max;
            this.low = low;
            this.high = high;
            this.start = start;
            this.lesson = lesson;
        }
    }

    // Rentang latihan mengikuti kondisi tapak dalam simulasi.
    static CalibrationSpec CalibrationFor(MiniPuzzleType type, string step)
    {
        switch (type)
        {
            case MiniPuzzleType.TiltAngle when step == "Pondasi turbin":
                return new CalibrationSpec("Survei titik angin",
                    "Geser untuk memilih lokasi: 1 = lembah terlindung, 2 = bukit terbuka, 3 = belakang tebing.",
                    "", 1, 3, 2, 2, 1, "Titik 2 menerima angin stabil. Titik 1 terlindung dan titik 3 mengalami turbulensi.");
            case MiniPuzzleType.TiltAngle:
                return new CalibrationSpec("Kemiringan panel surya",
                    "Geser sudut panel ke rentang hijau hasil survei matahari di tapak ini.",
                    " derajat", 0, 60, 20, 35, 8, "Sudut pemasangan membantu panel menangkap cahaya pada kondisi tapak ini.");
            case MiniPuzzleType.PipeSlope when step == "Segmen menara 2":
                return new CalibrationSpec("Ketegakan menara",
                    "Geser segmen sampai sumbunya tegak terhadap bidang datar.",
                    " derajat", 80, 100, 90, 90, 84, "Menara tegak menyalurkan beban rotor sesuai rancangan pondasi.");
            case MiniPuzzleType.PipeSlope:
                return new CalibrationSpec("Kemiringan pipa pesat",
                    "Geser sudut turun pipa hingga sejajar dengan jalur pada gambar tapak.",
                    " derajat", 5, 55, 25, 38, 12, "Pipa mengikuti profil tapak. Beda tinggi muka air menyediakan energi untuk turbin.");
            case MiniPuzzleType.BladeBalance:
                return new CalibrationSpec("Keseimbangan tiga bilah",
                    "Kedua bilah lain memiliki pitch 16 derajat. Geser pitch bilah ketiga agar seragam.",
                    " derajat", 0, 35, 16, 16, 30, "Sudut pitch yang seragam menyeimbangkan gaya angkat ketiga bilah.");
            case MiniPuzzleType.PressureControl when step == "Intake / bendungan kecil":
                return new CalibrationSpec("Bukaan pintu intake",
                    "Geser bukaan pintu ke rentang debit rencana. Sisakan air untuk sungai hilir.",
                    "%", 0, 100, 45, 60, 20, "Pintu intake mengatur debit yang masuk ke bak penenang.");
            case MiniPuzzleType.PressureControl when step == "Separator uap":
                return new CalibrationSpec("Tekanan separator",
                    "Geser pengaturan tekanan separator ke rentang operasi tapak.",
                    " bar", 1, 15, 6, 8, 12, "Separator memasok uap ke turbin dan mengalirkan cairan ke jalur reinjeksi.");
            case MiniPuzzleType.PressureControl when step == "Menara pendingin":
                return new CalibrationSpec("Tekanan pompa air pendingin",
                    "Geser tekanan keluaran pompa agar air pendingin mencapai distributor menara.",
                    " bar", 0, 8, 2, 3, 6, "Pompa mengalirkan air pendingin. Menara membuang panas air ke udara.");
            case MiniPuzzleType.PressureControl:
                return new CalibrationSpec("Kontrol tekanan sistem",
                    "Geser tekanan ke rentang operasi yang ditentukan untuk simulasi ini.",
                    " bar", 40, 200, 110, 140, 65, "Menjaga tekanan dalam rentang rancangan membantu sistem bekerja stabil.");
            case MiniPuzzleType.KitePath:
                return new CalibrationSpec("Lintasan layang-layang energi",
                    "Geser ketinggian terbang ke lapisan angin stabil hasil survei.",
                    " m", 100, 600, 300, 420, 150, "Angin stabil membantu layang-layang menarik kabel penggerak generator.");
            default: return null;
        }
    }

    sealed class SequenceSpec
    {
        public string title, instruction, lesson;
        public string[] labels, choices;
    }

    static SequenceSpec SequenceFor(MiniPuzzleType type, string step)
    {
        switch (type)
        {
            case MiniPuzzleType.WireColor when step == "Generator" || step.StartsWith("Kabel ke ", StringComparison.Ordinal):
                return new SequenceSpec
                {
                    title = "Sambungan tiga fasa",
                    instruction = "Klik tiap pilihan sesuai diagram simulasi: L1 cokelat, L2 hitam, L3 abu-abu.",
                    labels = new[] { "Terminal L1", "Terminal L2", "Terminal L3" },
                    choices = new[] { "Cokelat", "Hitam", "Abu-abu" },
                    lesson = "Mencocokkan label fasa menjaga urutan fasa yang dirancang untuk sambungan jaringan."
                };
            case MiniPuzzleType.WireColor:
                return new SequenceSpec
                {
                    title = "Terminal daya dan proteksi",
                    instruction = "Klik tiap pilihan sesuai diagram: positif merah, negatif hitam, proteksi hijau-kuning.",
                    labels = new[] { "Positif (+ DC)", "Negatif (- DC)", "Proteksi (PE)" },
                    choices = new[] { "Merah", "Hitam", "Hijau-kuning" },
                    lesson = "Polaritas menjaga rangkaian DC bekerja benar. PE menghubungkan rangka ke sistem pembumian."
                };
            case MiniPuzzleType.LayerStack:
                return new SequenceSpec
                {
                    title = "Lapisan sel tandem",
                    instruction = "Klik tiap posisi untuk menyusun sel dari sisi cahaya masuk hingga bagian bawah.",
                    labels = new[] { "Lapisan atas", "Penghubung", "Lapisan bawah" },
                    choices = new[] { "Sel perovskit", "Lapisan rekombinasi", "Sel silikon" },
                    lesson = "Lapisan atas dan bawah menyerap bagian spektrum yang berbeda."
                };
            case MiniPuzzleType.MembraneOrder:
                return new SequenceSpec
                {
                    title = "Susunan modul osmotik",
                    instruction = "Klik tiap posisi untuk menyusun aliran dari air tawar ke air asin melalui membran.",
                    labels = new[] { "Umpan", "Pemisah", "Larutan penarik" },
                    choices = new[] { "Air tawar", "Membran semipermeabel", "Air laut" },
                    lesson = "Air bergerak menembus membran menuju larutan yang lebih pekat."
                };
            default: return null;
        }
    }

    private GameObject overlayRoot;
    private GameObject calibrationGroup;
    private GameObject sequenceGroup;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private TMP_Text feedbackText;

    private Slider calibrationSlider;
    private TMP_Text calibrationReadoutText;
    private RectTransform targetBand;
    private TMP_Text noticeText;

    private readonly Button[] seqButtons = new Button[3];
    private readonly TMP_Text[] seqLabelTexts = new TMP_Text[3];
    private readonly TMP_Text[] seqValueTexts = new TMP_Text[3];

    sealed class PuzzleRun
    {
        public string stepName;
        public CalibrationSpec calibration;
        public SequenceSpec sequence;
        public Action success;
        public Action<string> error;
        public BuildSiteController site;
        public int stepIndex;
        public float value;
        public readonly int[] choices = { 1, 2, 0 };
    }

    private PuzzleRun active;
    private readonly List<PuzzleRun> suspended = new List<PuzzleRun>();
    private float noticeUntil;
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
        if (Instance != this) return;
        if (IsOpen) CloseAndRestoreCursor();
        Instance = null;
    }

    void Update()
    {
        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || PauseMenu.IsPaused ||
                (active.site != null && !active.site.isActiveAndEnabled))
                SuspendPuzzle();
            return;
        }

        if (PauseMenu.IsPaused || HomeScreenManager.IsAtHome || FeatureUIManager.IsBlockingGameplay || EnergyCodexUI.IsOpen)
        {
            noticeText.enabled = false;
            return;
        }

        PuzzleRun retry = FindNearbyPuzzle();
        if (retry != null)
        {
            noticeText.enabled = true;
            noticeText.text = $"[R] Lanjutkan kalibrasi: {retry.stepName}";
            if (Input.GetKeyDown(KeyCode.R))
            {
                suspended.Remove(retry);
                ShowPuzzle(retry);
            }
        }
        else noticeText.enabled = Time.unscaledTime < noticeUntil;
    }

    PuzzleRun FindNearbyPuzzle()
    {
        PuzzleRun nearest = null;
        float best = float.PositiveInfinity;
        for (int i = suspended.Count - 1; i >= 0; i--)
        {
            var run = suspended[i];
            if (run.site == null)
            {
                if (run.success?.Target is BuildSiteController) suspended.RemoveAt(i);
                else if (nearest == null) nearest = run;
                continue;
            }
            if (run.site.IsCompleted || run.site.CurrentStepIndex != run.stepIndex)
            {
                suspended.RemoveAt(i);
                continue;
            }
            if (!run.site.isActiveAndEnabled || run.site.IsPausedByDisaster || cachedPlayer == null) continue;
            float distance = Vector3.Distance(run.site.transform.position, cachedPlayer.transform.position);
            if (distance > run.site.commissionTestRange + 1f || distance >= best) continue;
            best = distance;
            nearest = run;
        }
        return nearest;
    }

    public void OpenPuzzle(MiniPuzzleType type, string stepName, Action onSuccess, Action<string> onError)
    {
        if (type == MiniPuzzleType.None)
        {
            onSuccess?.Invoke();
            return;
        }
        if (active != null) SuspendPuzzle();

        var site = onSuccess?.Target as BuildSiteController ?? BuildSiteController.ActiveSite;
        var run = new PuzzleRun
        {
            stepName = stepName ?? "",
            site = site,
            stepIndex = site != null ? site.CurrentStepIndex : 0,
            calibration = CalibrationFor(type, stepName),
            sequence = SequenceFor(type, stepName ?? ""),
            success = onSuccess,
            error = onError
        };
        if (run.calibration == null && run.sequence == null)
        {
            onSuccess?.Invoke();
            return;
        }
        if (run.calibration != null) run.value = run.calibration.start;
        ShowPuzzle(run);
    }

    void ShowPuzzle(PuzzleRun run)
    {
        active = run;
        if (cachedPlayer == null) cachedPlayer = FindObjectOfType<PlayerController>();
        wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
        if (cachedPlayer != null) cachedPlayer.SetInputEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        IsOpen = true;
        overlayRoot.SetActive(true);
        noticeText.enabled = false;
        feedbackText.text = $"{run.stepName}   |   [Esc] Jeda, [R] lanjutkan di tapak";
        CalibrationSpec cal = run.calibration;
        calibrationGroup.SetActive(cal != null);
        sequenceGroup.SetActive(cal == null);
        if (cal != null)
        {
            titleText.text = cal.title;
            subtitleText.text = cal.instruction;
            float savedValue = run.value;
            calibrationSlider.minValue = cal.min;
            calibrationSlider.maxValue = cal.max;
            float span = cal.max - cal.min;
            // Setengah langkah di tiap ujung menunjukkan area pembulatan nilai slider.
            targetBand.anchorMin = new Vector2(Mathf.Clamp01((cal.low - .5f - cal.min) / span), .35f);
            targetBand.anchorMax = new Vector2(Mathf.Clamp01((cal.high + .5f - cal.min) / span), .65f);
            calibrationSlider.SetValueWithoutNotify(savedValue);
            UpdateCalibrationVisual(savedValue);
            return;
        }
        titleText.text = run.sequence.title;
        subtitleText.text = run.sequence.instruction;
        for (int i = 0; i < seqButtons.Length; i++)
        {
            seqLabelTexts[i].text = run.sequence.labels[i];
            RefreshSequenceButtonText(i);
        }
    }

    public void CancelForDisaster()
    {
        if (IsOpen) SuspendPuzzle();
    }

    void SuspendPuzzle()
    {
        suspended.Add(active);
        noticeUntil = 0f;
        CloseAndRestoreCursor();
    }

    void CloseAndRestoreCursor()
    {
        active = null;
        IsOpen = false;
        overlayRoot.SetActive(false);
        bool lockCursor = wasCursorLocked && !PauseMenu.IsPaused && !HomeScreenManager.IsAtHome;
        if (cachedPlayer != null)
        {
            cachedPlayer.SetInputEnabled(!HomeScreenManager.IsAtHome);
            cachedPlayer.SetCursorLocked(lockCursor);
        }
        else
        {
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }

    void UpdateCalibrationVisual(float value)
    {
        CalibrationSpec cal = active?.calibration;
        if (cal == null) return;
        active.value = value;
        float distance = Mathf.Max(0f, cal.low - value, value - cal.high);
        string status = distance == 0 ? "[OK] Sesuai" : value < cal.low ? "[!] Terlalu rendah" : "[!] Terlalu tinggi";
        Color tint = distance == 0 ? Good : distance <= (cal.max - cal.min) * .15f ? Near : Far;
        calibrationSlider.targetGraphic.color = tint;
        string range = cal.low == cal.high ? cal.low.ToString() : $"{cal.low} - {cal.high}";
        calibrationReadoutText.text = $"<b>{value:0}{cal.unit}</b>   |   Target {range}{cal.unit}\n" +
            $"<color=#{ColorUtility.ToHtmlStringRGB(tint)}>{status}</color>";
    }

    static readonly Color Good = new Color(.36f, .91f, .63f);
    static readonly Color Near = new Color(1f, .82f, .32f);
    static readonly Color Far = new Color(1f, .52f, .48f);

    void OnCycleSequence(int slot)
    {
        if (active?.sequence == null) return;
        active.choices[slot] = (active.choices[slot] + 1) % active.sequence.choices.Length;
        RefreshSequenceButtonText(slot);
    }

    void RefreshSequenceButtonText(int slot)
    {
        int choice = active.choices[slot];
        bool match = choice == slot;
        seqValueTexts[slot].text = (match ? "[OK] " : "[X] ") + active.sequence.choices[choice];
        seqButtons[slot].image.color = match ? new Color(.12f, .43f, .28f) : new Color(.48f, .20f, .17f);
    }

    void OnConfirmClicked()
    {
        if (active == null) return;
        CalibrationSpec cal = active.calibration;
        bool correct = cal != null
            ? active.value >= cal.low && active.value <= cal.high
            : active.choices[0] == 0 && active.choices[1] == 1 && active.choices[2] == 2;
        if (!correct)
        {
            string message = cal != null ? "Geser penanda ke zona hijau." : "Klik pilihan bertanda [X] sampai semua sesuai.";
            feedbackText.text = $"<color=#FFAC99>[!] {message}</color>";
            active.error?.Invoke(message);
            return;
        }
        var success = active.success;
        noticeText.text = "[OK] " + (cal != null ? cal.lesson : active.sequence.lesson);
        noticeUntil = Time.unscaledTime + 5f;
        CloseAndRestoreCursor();
        noticeText.enabled = true;
        success?.Invoke();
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

        noticeText = CreateText("Pemberitahuan", canvasGo.GetComponent<RectTransform>(), font, 20f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center, new Vector2(.5f, 1f), new Vector2(0f, -76f), new Vector2(720f, 70f));
        noticeText.enabled = false;

        GameObject card = new GameObject("PuzzleCard", typeof(RectTransform), typeof(Image));
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.SetParent(ort, false);
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(680f, 490f);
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

        calibrationSlider = CreateSlider(calRt, new Vector2(0f, -100f), new Vector2(540f, 48f), out targetBand);
        calibrationSlider.onValueChanged.AddListener(UpdateCalibrationVisual);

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
            b.targetGraphic = btnGo.GetComponent<Image>();
            b.onClick.AddListener(() => OnCycleSequence(idx));
            seqButtons[i] = b;

            seqValueTexts[i] = CreateText("Value", brt, font, 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(270f, 42f));
        }

        feedbackText = CreateText("Feedback", crt, font, 17f, FontStyles.Normal, new Color(0.80f, 0.88f, 0.90f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(600f, 36f));

        CreateActionButton(crt, font, "Tunda", -145f, new Color(.20f, .29f, .32f), Color.white, SuspendPuzzle);
        CreateActionButton(crt, font, "Kunci & Pasang", 145f, Good, new Color(.03f, .18f, .10f), OnConfirmClicked);
    }

    static void CreateActionButton(RectTransform parent, TMP_FontAsset font, string caption, float x, Color bg,
        Color fg, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, 0f);
        rt.anchoredPosition = new Vector2(x, 28f);
        rt.sizeDelta = new Vector2(260f, 52f);
        var image = go.GetComponent<Image>();
        image.color = bg;
        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        CreateText("Teks", rt, font, 20f, FontStyles.Bold, fg, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), Vector2.zero, new Vector2(250f, 48f)).text = caption;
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

    static Slider CreateSlider(RectTransform parent, Vector2 pos, Vector2 size, out RectTransform target)
    {
        GameObject root = new GameObject("CalibrationSlider", typeof(RectTransform), typeof(Image), typeof(Slider));
        root.GetComponent<Image>().color = Color.clear;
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

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        RectTransform hart = handleArea.GetComponent<RectTransform>();
        hart.SetParent(rt, false);
        hart.anchorMin = Vector2.zero;
        hart.anchorMax = Vector2.one;
        hart.offsetMin = new Vector2(10f, 0f);
        hart.offsetMax = new Vector2(-10f, 0f);

        var band = new GameObject("Zona optimal", typeof(RectTransform), typeof(Image));
        target = band.GetComponent<RectTransform>();
        target.SetParent(hart, false);
        target.sizeDelta = Vector2.zero;
        target.anchoredPosition = Vector2.zero;
        band.GetComponent<Image>().color = Good;
        band.GetComponent<Image>().raycastTarget = false;

        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        RectTransform hrt = handle.GetComponent<RectTransform>();
        hrt.SetParent(hart, false);
        hrt.sizeDelta = new Vector2(26f, 34f);
        Image handleImg = handle.GetComponent<Image>();
        handleImg.color = Color.white;

        Slider slider = root.GetComponent<Slider>();
        slider.wholeNumbers = true;
        slider.transition = Selectable.Transition.None;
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
