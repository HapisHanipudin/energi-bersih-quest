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
    private GameObject noticePill;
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
            SetNoticeVisible(false);
            return;
        }

        PuzzleRun retry = FindNearbyPuzzle();
        if (retry != null)
        {
            SetNoticeVisible(true);
            noticeText.text = $"[R] Lanjutkan kalibrasi: {retry.stepName}";
            if (Input.GetKeyDown(KeyCode.R))
            {
                suspended.Remove(retry);
                ShowPuzzle(retry);
            }
        }
        else SetNoticeVisible(Time.unscaledTime < noticeUntil);
    }

    void SetNoticeVisible(bool visible)
    {
        if (noticePill != null && noticePill.activeSelf != visible)
            noticePill.SetActive(visible);
        if (noticeText != null)
            noticeText.enabled = visible;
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
        SetNoticeVisible(false);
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
        string status = distance == 0 ? "[OK] Sesuai Target!" : value < cal.low ? "[!] Terlalu rendah" : "[!] Terlalu tinggi";
        Color tint = distance == 0 ? ThemeUI.Colors.BtnNormal : distance <= (cal.max - cal.min) * .15f ? ThemeUI.Colors.GoldBanner : ThemeUI.Colors.BtnDangerNormal;
        string textHex = distance == 0 ? "#1C4F12" : distance <= (cal.max - cal.min) * .15f ? "#945905" : "#B8281E";
        calibrationSlider.targetGraphic.color = tint;
        string range = cal.low == cal.high ? cal.low.ToString() : $"{cal.low} - {cal.high}";
        calibrationReadoutText.text = $"<b>{value:0}{cal.unit}</b>   |   Target <b>{range}{cal.unit}</b>\n" +
            $"<color={textHex}><b>{status}</b></color>";
    }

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
        ThemeUI.ApplyGlossyButtonRole(seqButtons[slot], match ? ThemeUI.ButtonRole.Primary : ThemeUI.ButtonRole.Danger, true);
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
            feedbackText.text = $"<color=#B8281E><b>[!] {message}</b></color>";
            active.error?.Invoke(message);
            return;
        }
        var success = active.success;
        noticeText.text = "[OK] " + (cal != null ? cal.lesson : active.sequence.lesson);
        noticeUntil = Time.unscaledTime + 5f;
        CloseAndRestoreCursor();
        SetNoticeVisible(true);
        success?.Invoke();
    }

    void BuildUi()
    {
        EnsureEventSystem();
        ThemeUI.EnsureAssets();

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

        RectTransform noticeCard = ThemeUI.CreateCard("PemberitahuanCard", canvasGo.transform, new Vector2(0.5f, 1f),
            new Vector2(0f, -142f), new Vector2(760f, 62f), false);
        noticeCard.pivot = new Vector2(0.5f, 1f);
        noticePill = noticeCard.gameObject;
        noticeText = ThemeUI.CreateLabel("Pemberitahuan", noticeCard, "", 16.5f, FontStyles.Bold,
            ThemeUI.Colors.GreenDark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(724f, 48f));
        SetNoticeVisible(false);

        RectTransform ort = ThemeUI.CreateOverlay("MiniPuzzleOverlay", canvasGo.transform, ThemeUI.Colors.OverlayDim, true);
        overlayRoot = ort.gameObject;

        RectTransform crt = ThemeUI.CreateRibbonCard("PuzzleCard", ort, "KALIBRASI PERAKITAN",
            new Vector2(740f, 540f), 380f, SuspendPuzzle);

        titleText = ThemeUI.CreateLabel("Title", crt, "", 24f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(676f, 36f));
        titleText.rectTransform.pivot = new Vector2(0.5f, 1f);

        subtitleText = ThemeUI.CreateLabel("Subtitle", crt, "", 15.5f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(676f, 48f));
        subtitleText.rectTransform.pivot = new Vector2(0.5f, 1f);

        // Kotak kerja inset krem di tengah kartu
        RectTransform workBox = ThemeUI.CreateCard("WorkBox", crt, new Vector2(0.5f, 0.5f), new Vector2(0f, -14f),
            new Vector2(676f, 232f), true);

        // Calibration group
        calibrationGroup = new GameObject("CalibrationGroup", typeof(RectTransform));
        RectTransform calRt = calibrationGroup.GetComponent<RectTransform>();
        calRt.SetParent(workBox, false);
        calRt.anchorMin = Vector2.zero;
        calRt.anchorMax = Vector2.one;
        calRt.offsetMin = Vector2.zero;
        calRt.offsetMax = Vector2.zero;

        calibrationReadoutText = ThemeUI.CreateLabel("Readout", calRt, "", 20f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(620f, 68f));
        calibrationReadoutText.rectTransform.pivot = new Vector2(0.5f, 1f);

        calibrationSlider = CreateSlider(calRt, new Vector2(0f, -122f), new Vector2(560f, 48f), out targetBand);
        calibrationSlider.onValueChanged.AddListener(UpdateCalibrationVisual);

        // Sequence / WireColor group
        sequenceGroup = new GameObject("SequenceGroup", typeof(RectTransform));
        RectTransform seqRt = sequenceGroup.GetComponent<RectTransform>();
        seqRt.SetParent(workBox, false);
        seqRt.anchorMin = Vector2.zero;
        seqRt.anchorMax = Vector2.one;
        seqRt.offsetMin = new Vector2(18f, 14f);
        seqRt.offsetMax = new Vector2(-18f, -14f);

        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            float y = -12f - i * 64f;
            seqLabelTexts[i] = ThemeUI.CreateLabel("SlotLabel_" + i, seqRt, "", 18f, FontStyles.Bold, ThemeUI.ActiveTextColor,
                TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(8f, y), new Vector2(300f, 48f));
            seqLabelTexts[i].rectTransform.pivot = new Vector2(0f, 1f);

            Button b = ThemeUI.CreateGlossyButton("SlotBtn_" + i, seqRt, "", new Vector2(1f, 1f), new Vector2(-8f, y),
                new Vector2(304f, 48f), ThemeUI.ButtonRole.Danger, () => OnCycleSequence(idx), 17f);
            b.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            seqButtons[i] = b;
            seqValueTexts[i] = b.GetComponentInChildren<TMP_Text>();
        }

        feedbackText = ThemeUI.CreateLabel("Feedback", crt, "", 15.5f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(660f, 34f));
        feedbackText.rectTransform.pivot = new Vector2(0.5f, 0f);

        var deferBtn = ThemeUI.CreateGlossyButton("Tunda", crt, "TUNDA [Esc]", new Vector2(0.5f, 0f),
            new Vector2(-152f, 26f), new Vector2(268f, 52f), ThemeUI.ButtonRole.Secondary, SuspendPuzzle, 18f);
        deferBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        var okBtn = ThemeUI.CreateGlossyButton("Kunci & Pasang", crt, "KUNCI & PASANG", new Vector2(0.5f, 0f),
            new Vector2(152f, 26f), new Vector2(268f, 52f), ThemeUI.ButtonRole.Primary, OnConfirmClicked, 18f);
        okBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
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

        RectTransform bg = ThemeUI.CreateSlicedBox("Background", rt, ThemeUI.InsetSprite, ThemeUI.Colors.CreamDeep,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        bg.anchorMin = new Vector2(0f, 0.28f);
        bg.anchorMax = new Vector2(1f, 0.72f);
        bg.offsetMin = Vector2.zero;
        bg.offsetMax = Vector2.zero;

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        RectTransform hart = handleArea.GetComponent<RectTransform>();
        hart.SetParent(rt, false);
        hart.anchorMin = Vector2.zero;
        hart.anchorMax = Vector2.one;
        hart.offsetMin = new Vector2(14f, 0f);
        hart.offsetMax = new Vector2(-14f, 0f);

        RectTransform band = ThemeUI.CreateSlicedBox("Zona optimal", hart, ThemeUI.RibbonSprite, ThemeUI.Colors.GreenRibbon,
            Vector2.zero, Vector2.zero, Vector2.zero);
        target = band;

        Image handleImg = ThemeUI.CreateCircleBadge("Handle", hart, ThemeUI.Colors.GoldBanner,
            new Vector2(0.5f, 0.5f), Vector2.zero, 36f);
        handleImg.raycastTarget = true;

        Slider slider = root.GetComponent<Slider>();
        slider.wholeNumbers = true;
        slider.transition = Selectable.Transition.None;
        slider.handleRect = handleImg.rectTransform;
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
