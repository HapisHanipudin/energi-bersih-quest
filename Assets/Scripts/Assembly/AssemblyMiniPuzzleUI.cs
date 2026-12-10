using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Antarmuka mini-puzzle perakitan interaktif:
/// 1. WireColor: Tarik kabel berwarna (gaya Among Us, drag-and-drop 4 warna).
/// 2. Hit Bar: Timing bar otomatis bolak-balik, klik/Space saat indikator di zona cyan.
/// 3. Circle Hit: Timing lingkaran otomatis berputar, klik/Space saat indikator di busur cyan.
/// 4. LayerStack / MembraneOrder: Susun urutan lapisan/membran.
/// </summary>
[DefaultExecutionOrder(-50)]
public class AssemblyMiniPuzzleUI : MonoBehaviour
{
    public static AssemblyMiniPuzzleUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    enum PuzzleMode { HitBar, CircleHit, WireDrag, BlowWind, GyroBalance, Sequence }

    sealed class TimingSpec
    {
        public readonly PuzzleMode mode;
        public readonly string title, instruction, lesson;
        public readonly float speed;
        public readonly float targetStart; // 0..1 untuk HitBar, 0..360 derajat untuk CircleHit
        public readonly float targetSize;  // lebar 0..1 untuk HitBar, derajat untuk CircleHit

        public TimingSpec(PuzzleMode mode, string title, string instruction, float speed,
            float targetStart, float targetSize, string lesson)
        {
            this.mode = mode;
            this.title = title;
            this.instruction = instruction;
            this.speed = speed;
            this.targetStart = targetStart;
            this.targetSize = targetSize;
            this.lesson = lesson;
        }
    }

    sealed class SequenceSpec
    {
        public string title, instruction, lesson;
        public string[] labels, choices;
    }

    static TimingSpec TimingFor(MiniPuzzleType type, string step)
    {
        switch (type)
        {
            case MiniPuzzleType.TiltAngle when step == "Pondasi turbin":
                return new TimingSpec(PuzzleMode.HitBar, "Survei Titik Angin (Hit Bar)",
                    "Klik tombol atau tekan [Space] tepat saat bulatan putih berada di zona cyan.",
                    0.50f, 0.50f, 0.28f, "Titik terbuka menerima angin stabil tanpa turbulensi tebing.");
            case MiniPuzzleType.TiltAngle:
                return new TimingSpec(PuzzleMode.HitBar, "Kalibrasi Sudut Panel Surya (Hit Bar)",
                    "Klik tombol atau tekan [Space] tepat saat bulatan putih berada di zona cyan.",
                    0.48f, 0.52f, 0.30f, "Sudut pemasangan optimal membantu panel menangkap sinar matahari maksimal.");
            case MiniPuzzleType.PipeSlope when step == "Segmen menara 2":
                return new TimingSpec(PuzzleMode.HitBar, "Ketegakan Menara (Hit Bar)",
                    "Klik tombol atau tekan [Space] tepat saat indikator berada di zona tengah.",
                    0.52f, 0.36f, 0.28f, "Menara tegak menyalurkan beban rotor secara aman ke pondasi.");
            case MiniPuzzleType.PipeSlope:
                return new TimingSpec(PuzzleMode.HitBar, "Kemiringan Pipa Pesat (Hit Bar)",
                    "Klik tombol atau tekan [Space] tepat saat bulatan putih berada di zona cyan.",
                    0.52f, 0.48f, 0.28f, "Kemiringan pipa pesat menjaga tekanan air agar turbin berputar stabil.");
            case MiniPuzzleType.PressureControl when step == "Intake / bendungan kecil":
                return new TimingSpec(PuzzleMode.HitBar, "Bukaan Pintu Intake (Hit Bar)",
                    "Klik tombol atau tekan [Space] tepat saat indikator berada di zona debit optimal.",
                    0.50f, 0.40f, 0.28f, "Pintu intake mengatur debit air yang masuk ke bak penenang.");
            case MiniPuzzleType.PressureControl when step == "Separator uap":
                return new TimingSpec(PuzzleMode.CircleHit, "Katup Tekanan Separator (Circle Hit)",
                    "Klik tombol atau tekan [Space] saat penanda putih masuk ke busur cyan.",
                    105f, 190f, 82f, "Separator memasok uap ke turbin dan mengalirkan cairan ke jalur reinjeksi.");
            case MiniPuzzleType.PressureControl when step == "Menara pendingin":
                return new TimingSpec(PuzzleMode.CircleHit, "Pompa Air Pendingin (Circle Hit)",
                    "Klik tombol atau tekan [Space] saat penanda putih masuk ke busur cyan.",
                    100f, 180f, 84f, "Pompa mengalirkan air pendingin untuk membuang panas ke udara.");
            case MiniPuzzleType.PressureControl:
                return new TimingSpec(PuzzleMode.HitBar, "Kontrol Tekanan Sistem (Hit Bar)",
                    "Klik tombol atau tekan [Space] tepat saat bulatan putih berada di zona cyan.",
                    0.54f, 0.50f, 0.28f, "Menjaga tekanan dalam rentang rancangan membantu pembangkit bekerja stabil.");
            case MiniPuzzleType.BladeBalance:
                return new TimingSpec(PuzzleMode.CircleHit, "Keseimbangan Tiga Bilah Turbin (Circle Hit)",
                    "Klik tombol atau tekan [Space] saat penanda putih masuk ke busur cyan.",
                    98f, 185f, 86f, "Sudut pitch seragam menyeimbangkan gaya angkat ketiga bilah turbin.");
            case MiniPuzzleType.KitePath:
                return new TimingSpec(PuzzleMode.CircleHit, "Lintasan Layang-Layang AWE (Circle Hit)",
                    "Klik tombol atau tekan [Space] saat penanda putih masuk ke busur angin stabil.",
                    110f, 200f, 80f, "Angin pada ketinggian stabil menarik kabel penggerak generator AWE.");
            default:
                return null;
        }
    }

    static SequenceSpec SequenceFor(MiniPuzzleType type)
    {
        switch (type)
        {
            case MiniPuzzleType.LayerStack:
                return new SequenceSpec
                {
                    title = "Lapisan Sel Tandem",
                    instruction = "Klik tiap posisi untuk menyusun sel dari sisi cahaya masuk hingga bagian bawah.",
                    labels = new[] { "Lapisan atas", "Penghubung", "Lapisan bawah" },
                    choices = new[] { "Sel perovskit", "Lapisan rekombinasi", "Sel silikon" },
                    lesson = "Lapisan atas dan bawah menyerap spektrum cahaya matahari yang berbeda."
                };
            case MiniPuzzleType.MembraneOrder:
                return new SequenceSpec
                {
                    title = "Susunan Modul Osmotik",
                    instruction = "Klik tiap posisi untuk menyusun aliran dari air tawar ke air asin melalui membran.",
                    labels = new[] { "Umpan", "Pemisah", "Larutan penarik" },
                    choices = new[] { "Air tawar", "Membran semipermeabel", "Air laut" },
                    lesson = "Air bergerak menembus membran semipermeabel menuju larutan yang lebih pekat."
                };
            default:
                return null;
        }
    }

    // 4 warna kabel klasik gaya Among Us: Merah, Biru, Kuning, Magenta
    static readonly Color[] WirePalette =
    {
        new Color(0.95f, 0.16f, 0.16f), // Merah
        new Color(0.14f, 0.36f, 0.98f), // Biru
        new Color(0.98f, 0.88f, 0.14f), // Kuning
        new Color(0.92f, 0.16f, 0.90f), // Magenta
    };

    static readonly string[] WireNames = { "Merah", "Biru", "Kuning", "Magenta" };

    // UI Root & Header
    private GameObject overlayRoot;
    private RectTransform cardRect;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private TMP_Text feedbackText;
    private TMP_Text noticeText;

    // Group 1: Hit Bar
    private GameObject hitBarGroup;
    private RectTransform hitTrackRect;
    private RectTransform hitZoneRect;
    private RectTransform hitMarkerRect;
    private Button hitBarActionBtn;

    // Group 2: Circle Hit
    private GameObject circleHitGroup;
    private RectTransform circleContainer;
    private Image circleZoneArc;
    private RectTransform circleMarkerPivot;
    private Button circleActionBtn;

    // Group 3: Wire Drag (Among Us + Controller nav)
    private GameObject wireGroup;
    private RectTransform wireBoardRect;
    private readonly RectTransform[] leftTerminals = new RectTransform[4];
    private readonly RectTransform[] rightTerminals = new RectTransform[4];
    private readonly Image[] leftStubImages = new Image[4];
    private readonly Image[] rightStubImages = new Image[4];
    private readonly RectTransform[] wireLines = new RectTransform[4];
    private readonly Image[] wireLineImages = new Image[4];
    private readonly Image[] rightSparkImages = new Image[4];
    private readonly int[] rightColorMap = { 0, 1, 2, 3 };
    private readonly bool[] wireConnected = new bool[4];
    private int draggingWireIndex = -1;
    private int padWireLeftCursor = 0;
    private int padWireRightCursor = 0;
    private bool padWirePickingRight = false;
    private float nextPadWireNavTime = 0f;
    private RectTransform wirePadHighlight;

    // Group 4: BlowWind (Tiup Controller / Mic)
    private GameObject blowGroup;
    private Image blowFillBar;
    private TMP_Text blowStatusText;
    private float blowProgress = 0f;
    private AudioClip micClip;
    private string activeMicDevice;
    private readonly float[] micSamples = new float[256];

    // Group 5: GyroBalance (Gyro / Miringkan Controller)
    private GameObject gyroGroup;
    private RectTransform gyroBallRect;
    private Image gyroHoldFill;
    private TMP_Text gyroStatusText;
    private Vector2 gyroBallPos;
    private float gyroHoldProgress = 0f;

    // Group 4: Sequence (LayerStack / MembraneOrder)
    private GameObject sequenceGroup;
    private readonly Button[] seqButtons = new Button[3];
    private readonly TMP_Text[] seqLabelTexts = new TMP_Text[3];
    private readonly TMP_Text[] seqValueTexts = new TMP_Text[3];

    private Canvas rootCanvas;
    private Sprite ringSprite;
    private Sprite circleSprite;

    sealed class PuzzleRun
    {
        public PuzzleMode mode;
        public string stepName;
        public TimingSpec timing;
        public SequenceSpec sequence;
        public Action success;
        public Action<string> error;
        public BuildSiteController site;
        public int stepIndex;
        public float timer;
        public float currentNormalized; // 0..1 (HitBar) atau 0..360 (CircleHit)
        public readonly int[] choices = { 1, 2, 0 };
        public bool finishing;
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
        CreateProceduralSprites();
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
        if (IsOpen && active != null)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetCancelDown() || GamepadInput.GetPauseDown() || PauseMenu.IsPaused ||
                (active.site != null && !active.site.isActiveAndEnabled))
            {
                SuspendPuzzle();
                return;
            }

            if (active.finishing) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            if (active.mode == PuzzleMode.HitBar)
            {
                active.timer += dt * active.timing.speed;
                active.currentNormalized = Mathf.PingPong(active.timer, 1f);
                UpdateHitBarVisual(active.currentNormalized);

                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || GamepadInput.GetJumpDown() || GamepadInput.GetInteractDown())
                {
                    AttemptHitBar();
                }
            }
            else if (active.mode == PuzzleMode.CircleHit)
            {
                active.currentNormalized = (active.currentNormalized + dt * active.timing.speed) % 360f;
                UpdateCircleHitVisual(active.currentNormalized);

                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || GamepadInput.GetJumpDown() || GamepadInput.GetInteractDown())
                {
                    AttemptCircleHit();
                }
            }
            else if (active.mode == PuzzleMode.WireDrag)
            {
                UpdateWireGamepadControl();
            }
            else if (active.mode == PuzzleMode.BlowWind)
            {
                UpdateBlowWind(dt);
            }
            else if (active.mode == PuzzleMode.GyroBalance)
            {
                UpdateGyroBalance(dt);
            }

            return;
        }

        if (PauseMenu.IsPaused || HomeScreenManager.IsAtHome || FeatureUIManager.IsBlockingGameplay || EnergyCodexUI.IsOpen)
        {
            if (noticeText != null) noticeText.enabled = false;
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
        else if (noticeText != null)
        {
            noticeText.enabled = Time.unscaledTime < noticeUntil;
        }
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
            success = onSuccess,
            error = onError
        };

        if (GamepadInput.IsUsingController)
        {
            // Mode Controller: hanya masukkan GyroBalance bila DualShock HID/IMU terhubung & BlowWind bila mic DualSense tersedia
            bool allowGyro = DualShockHidReader.IsConnected;
            bool allowBlow = SupportsControllerBlow();
            var pool = new System.Collections.Generic.List<int> { 0, 1, 2 };
            if (allowGyro) pool.Add(3);
            if (allowBlow) pool.Add(4);
            int pick = pool[UnityEngine.Random.Range(0, pool.Count)];
            if (pick == 0)
            {
                run.mode = PuzzleMode.HitBar;
                TimingSpec candidate = TimingFor(type, stepName ?? "");
                run.timing = (candidate != null && candidate.mode == PuzzleMode.HitBar)
                    ? candidate
                    : new TimingSpec(
                        PuzzleMode.HitBar, "Kalibrasi Hit Bar",
                        "Tekan [X] tepat saat bulatan putih berada di zona cyan.",
                        0.50f, UnityEngine.Random.Range(0.28f, 0.52f), 0.28f,
                        "Kalibrasi tepat meningkatkan efisiensi pembangkit energi bersih.");
            }
            else if (pick == 1)
            {
                run.mode = PuzzleMode.CircleHit;
                TimingSpec candidate = TimingFor(type, stepName ?? "");
                run.timing = (candidate != null && candidate.mode == PuzzleMode.CircleHit)
                    ? candidate
                    : new TimingSpec(
                        PuzzleMode.CircleHit, "Kalibrasi Circle Hit",
                        "Tekan [X] tepat saat penanda putih berada di dalam busur cyan.",
                        102f, UnityEngine.Random.Range(120f, 240f), 84f,
                        "Keseimbangan putaran menjaga stabilitas pembangkit.");
            }
            else if (pick == 2)
            {
                run.mode = PuzzleMode.WireDrag;
            }
            else if (pick == 3)
            {
                run.mode = PuzzleMode.GyroBalance;
            }
            else
            {
                run.mode = PuzzleMode.BlowWind;
            }
        }
        else if (type == MiniPuzzleType.WireColor)
        {
            run.mode = PuzzleMode.WireDrag;
        }
        else
        {
            // Mode Keyboard/Mouse: 3 minigame default (Hit Bar, Circle Hit, Wire Match) + Sequence bila perlu
            TimingSpec timing = TimingFor(type, stepName ?? "");
            if (timing != null)
            {
                run.mode = timing.mode;
                run.timing = timing;
            }
            else
            {
                SequenceSpec seq = SequenceFor(type);
                if (seq != null)
                {
                    run.mode = PuzzleMode.Sequence;
                    run.sequence = seq;
                }
                else
                {
                    run.mode = PuzzleMode.HitBar;
                    run.timing = new TimingSpec(
                        PuzzleMode.HitBar, "Kalibrasi Hit Bar",
                        "Klik atau tekan [Space] tepat saat bulatan putih di zona cyan.",
                        0.82f, 0.54f, 0.24f, "Kalibrasi presisi menjaga performa pembangkit.");
                }
            }
        }

        ShowPuzzle(run);
    }

    void ShowPuzzle(PuzzleRun run)
    {
        active = run;
        active.finishing = false;
        if (cachedPlayer == null) cachedPlayer = FindObjectOfType<PlayerController>();
        wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
        if (cachedPlayer != null) cachedPlayer.SetInputEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        IsOpen = true;
        overlayRoot.SetActive(true);
        noticeText.enabled = false;
        feedbackText.color = new Color(0.28f, 0.24f, 0.18f);
        feedbackText.text = $"{run.stepName}   |   [Esc] Jeda, [R] lanjutkan di tapak";

        hitBarGroup.SetActive(run.mode == PuzzleMode.HitBar);
        circleHitGroup.SetActive(run.mode == PuzzleMode.CircleHit);
        wireGroup.SetActive(run.mode == PuzzleMode.WireDrag);
        blowGroup.SetActive(run.mode == PuzzleMode.BlowWind);
        gyroGroup.SetActive(run.mode == PuzzleMode.GyroBalance);
        sequenceGroup.SetActive(run.mode == PuzzleMode.Sequence);

        StopMicrophoneCapture();

        if (run.mode == PuzzleMode.HitBar)
        {
            titleText.text = run.timing.title;
            subtitleText.text = GamepadInput.IsUsingController
                ? "Tekan tombol [X] di controller tepat saat bulatan putih berada di zona cyan."
                : run.timing.instruction;
            float start = Mathf.Clamp01(run.timing.targetStart);
            float end = Mathf.Clamp01(start + run.timing.targetSize);
            hitZoneRect.anchorMin = new Vector2(start, 0.12f);
            hitZoneRect.anchorMax = new Vector2(end, 0.88f);
            hitZoneRect.offsetMin = Vector2.zero;
            hitZoneRect.offsetMax = Vector2.zero;
            TMP_Text btnLabel = hitBarActionBtn != null ? hitBarActionBtn.GetComponentInChildren<TMP_Text>() : null;
            if (btnLabel != null)
                btnLabel.text = GamepadInput.IsUsingController ? "TEKAN [X] SEKARANG!" : "KLIK / TEKAN [SPACE] SEKARANG!";
            run.timer = 0.08f;
            run.currentNormalized = 0.08f;
            UpdateHitBarVisual(run.currentNormalized);
        }
        else if (run.mode == PuzzleMode.CircleHit)
        {
            titleText.text = run.timing.title;
            subtitleText.text = GamepadInput.IsUsingController
                ? "Tekan tombol [X] di controller tepat saat penanda putih masuk ke busur cyan."
                : run.timing.instruction;
            circleZoneArc.fillAmount = Mathf.Clamp01(run.timing.targetSize / 360f);
            // Radial360 clockwise mulai dari atas (0 deg) = rotasi Z negatif
            circleZoneArc.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -run.timing.targetStart);
            TMP_Text cBtnLabel = circleActionBtn != null ? circleActionBtn.GetComponentInChildren<TMP_Text>() : null;
            if (cBtnLabel != null)
                cBtnLabel.text = GamepadInput.IsUsingController ? "TEKAN [X] SEKARANG!" : "KLIK / TEKAN [SPACE] SEKARANG!";
            run.currentNormalized = 0f;
            UpdateCircleHitVisual(0f);
        }
        else if (run.mode == PuzzleMode.WireDrag)
        {
            titleText.text = "Sambung Kabel Berwarna";
            subtitleText.text = GamepadInput.IsUsingController
                ? "Pilih kabel kiri dengan Analog Kiri/D-Pad + [X], lalu arahkan ke warna kanan yang cocok + [X]."
                : "Tarik setiap kabel dari terminal kiri ke terminal kanan dengan warna yang sama.";
            SetupWireBoard();
        }
        else if (run.mode == PuzzleMode.BlowWind)
        {
            titleText.text = "Uji Aliran Udara (Tiup Controller)";
            subtitleText.text = "Tiup mikrofon controller untuk memutar turbin hingga 100%! (Atau tahan [R2]/[X] jika tanpa mic)";
            blowProgress = 0f;
            StartMicrophoneCapture();
            UpdateBlowWindUi();
        }
        else if (run.mode == PuzzleMode.GyroBalance)
        {
            titleText.text = "Keseimbangan Level (Gyro Controller)";
            GamepadInput.RecalibrateGyro();
            Input.gyro.enabled = true;
            subtitleText.text = GamepadInput.HasHardwareGyro
                ? "Sensor Gyro terdeteksi! Miringkan controller kiri/kanan/depan/belakang (tanpa tekan tombol apa pun) untuk menahan bola di tengah."
                : "Miringkan controller (atau geser Analog Kanan/Kiri) untuk menahan bola di lingkaran tengah!";
            gyroBallPos = new Vector2(UnityEngine.Random.Range(-65f, 65f), UnityEngine.Random.Range(-50f, 50f));
            gyroHoldProgress = 0f;
            UpdateGyroBalanceUi();
        }
        else if (run.mode == PuzzleMode.Sequence)
        {
            titleText.text = run.sequence.title;
            subtitleText.text = run.sequence.instruction;
            for (int i = 0; i < seqButtons.Length; i++)
            {
                seqLabelTexts[i].text = run.sequence.labels[i];
                RefreshSequenceButtonText(i);
            }
        }
    }

    public void CancelForDisaster()
    {
        if (IsOpen) SuspendPuzzle();
    }

    void SuspendPuzzle()
    {
        draggingWireIndex = -1;
        if (active != null && !active.finishing)
            suspended.Add(active);
        noticeUntil = 0f;
        CloseAndRestoreCursor();
    }

    void CloseAndRestoreCursor()
    {
        StopMicrophoneCapture();
        draggingWireIndex = -1;
        active = null;
        IsOpen = false;
        if (overlayRoot != null) overlayRoot.SetActive(false);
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

    // ==================== HIT BAR ====================

    void UpdateHitBarVisual(float normalized)
    {
        if (hitMarkerRect == null || hitTrackRect == null) return;
        float halfW = hitTrackRect.rect.width * 0.5f;
        if (halfW <= 1f) halfW = 240f;
        float pad = 20f;
        float x = Mathf.Lerp(-halfW + pad, halfW - pad, normalized);
        hitMarkerRect.anchoredPosition = new Vector2(x, 0f);
    }

    void AttemptHitBar()
    {
        if (active == null || active.mode != PuzzleMode.HitBar || active.finishing) return;
        float pos = active.currentNormalized;
        float lo = active.timing.targetStart - 0.025f;
        float hi = active.timing.targetStart + active.timing.targetSize + 0.025f;

        if (pos >= lo && pos <= hi)
        {
            CompleteActivePuzzle(active.timing.lesson);
        }
        else
        {
            feedbackText.color = new Color(0.80f, 0.18f, 0.14f);
            feedbackText.text = "Meleset! Klik / tekan [Space] tepat saat bulatan putih masuk ke zona biru.";
            active.error?.Invoke("Timing Hit Bar belum tepat.");
        }
    }

    // ==================== CIRCLE HIT ====================

    void UpdateCircleHitVisual(float angleDeg)
    {
        if (circleMarkerPivot == null) return;
        circleMarkerPivot.localRotation = Quaternion.Euler(0f, 0f, -angleDeg);
    }

    void AttemptCircleHit()
    {
        if (active == null || active.mode != PuzzleMode.CircleHit || active.finishing) return;

        float angle = (active.currentNormalized % 360f + 360f) % 360f;
        float start = (active.timing.targetStart % 360f + 360f) % 360f;
        float delta = (angle - start + 360f) % 360f;
        float tolerance = 8f;

        bool hit = delta <= active.timing.targetSize + tolerance || delta >= 360f - tolerance;
        if (hit)
        {
            CompleteActivePuzzle(active.timing.lesson);
        }
        else
        {
            feedbackText.color = new Color(0.80f, 0.18f, 0.14f);
            feedbackText.text = "Meleset! Klik / tekan [Space] tepat saat penanda putih di dalam busur cyan.";
            active.error?.Invoke("Timing Circle Hit belum tepat.");
        }
    }

    // ==================== WIRE DRAG (AMONG US) ====================

    void SetupWireBoard()
    {
        draggingWireIndex = -1;
        // Acak urutan terminal kanan agar selalu menantang (pasti ada silang)
        int[] shuffled = { 0, 1, 2, 3 };
        for (int i = shuffled.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = shuffled[i];
            shuffled[i] = shuffled[j];
            shuffled[j] = tmp;
        }
        if (shuffled[0] == 0 && shuffled[1] == 1 && shuffled[2] == 2 && shuffled[3] == 3)
        {
            shuffled[0] = 3;
            shuffled[3] = 0;
        }

        for (int i = 0; i < 4; i++)
        {
            rightColorMap[i] = shuffled[i];
            wireConnected[i] = false;
            leftStubImages[i].color = WirePalette[i];
            rightStubImages[i].color = WirePalette[rightColorMap[i]];
            wireLineImages[i].color = WirePalette[i];
            wireLines[i].gameObject.SetActive(false);
            rightSparkImages[i].gameObject.SetActive(false);
        }

        padWireLeftCursor = 0;
        padWireRightCursor = 0;
        padWirePickingRight = false;
        RefreshWirePadHighlight();
    }

    void UpdateWireGamepadControl()
    {
        if (!GamepadInput.IsUsingController)
        {
            if (wirePadHighlight != null && wirePadHighlight.gameObject.activeSelf)
                wirePadHighlight.gameObject.SetActive(false);
            return;
        }

        Vector2 nav = GamepadInput.GetDPad();
        if (nav.sqrMagnitude < 0.09f) nav = GamepadInput.GetMoveStick();

        if (Mathf.Abs(nav.y) > 0.35f && Time.unscaledTime >= nextPadWireNavTime)
        {
            nextPadWireNavTime = Time.unscaledTime + 0.18f;
            int step = nav.y < 0f ? 1 : -1;
            if (!padWirePickingRight)
                padWireLeftCursor = (padWireLeftCursor + step + 4) % 4;
            else
                padWireRightCursor = (padWireRightCursor + step + 4) % 4;
        }

        RefreshWirePadHighlight();

        if (padWirePickingRight && padWireLeftCursor >= 0 && padWireLeftCursor < 4 && !wireConnected[padWireLeftCursor])
        {
            wireLines[padWireLeftCursor].gameObject.SetActive(true);
            Vector2 s = GetTerminalBoardPos(leftTerminals[padWireLeftCursor], true);
            Vector2 e = GetTerminalBoardPos(rightTerminals[padWireRightCursor], false);
            PositionWireSegment(wireLines[padWireLeftCursor], s, e);
        }

        if (GamepadInput.GetInteractDown())
        {
            if (!padWirePickingRight)
            {
                if (!wireConnected[padWireLeftCursor])
                {
                    padWirePickingRight = true;
                    feedbackText.color = new Color(0.20f, 0.45f, 0.72f);
                    feedbackText.text = $"Kabel {WireNames[padWireLeftCursor]} dipilih! Arahkan ke warna kanan lalu tekan [X].";
                }
            }
            else
            {
                if (rightColorMap[padWireRightCursor] == padWireLeftCursor)
                {
                    wireConnected[padWireLeftCursor] = true;
                    rightSparkImages[padWireRightCursor].gameObject.SetActive(true);
                    padWirePickingRight = false;
                    GamepadInput.TriggerRumble(0.25f, 0.4f, 0.15f);

                    int connectedCount = 0;
                    for (int i = 0; i < 4; i++) if (wireConnected[i]) connectedCount++;
                    feedbackText.color = new Color(0.12f, 0.52f, 0.24f);
                    feedbackText.text = $"Kabel {WireNames[padWireLeftCursor]} tersambung! ({connectedCount}/4)";

                    if (connectedCount >= 4)
                    {
                        CompleteActivePuzzle("Seluruh jalur kabel warna tersambung benar sesuai polaritas dan proteksi.");
                        return;
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        if (!wireConnected[i]) { padWireLeftCursor = i; break; }
                    }
                }
                else
                {
                    wireLines[padWireLeftCursor].gameObject.SetActive(false);
                    padWirePickingRight = false;
                    feedbackText.color = new Color(0.80f, 0.18f, 0.14f);
                    feedbackText.text = $"Warna tidak cocok! Sambungkan {WireNames[padWireLeftCursor]} ke terminal {WireNames[padWireLeftCursor]}.";
                    active?.error?.Invoke("Sambungan warna kabel belum cocok.");
                }
            }
        }
    }

    void RefreshWirePadHighlight()
    {
        if (wirePadHighlight == null) return;
        if (!GamepadInput.IsUsingController)
        {
            wirePadHighlight.gameObject.SetActive(false);
            return;
        }
        wirePadHighlight.gameObject.SetActive(true);
        RectTransform target = padWirePickingRight ? rightTerminals[padWireRightCursor] : leftTerminals[padWireLeftCursor];
        wirePadHighlight.anchoredPosition = target.anchoredPosition;
    }

    // ==================== BLOW WIND (TIUP CONTROLLER / MIC) ====================

    static bool SupportsControllerBlow()
    {
        if (Microphone.devices == null || Microphone.devices.Length == 0) return false;
        // Hanya aktifkan minigame tiup bila controller benar-benar punya mic bawaan (seperti DualSense PS5)
        if (DualShockHidReader.IsConnected && DualShockHidReader.IsDualSense) return true;
        for (int i = 0; i < Microphone.devices.Length; i++)
        {
            string d = Microphone.devices[i].ToLowerInvariant();
            if (d.Contains("dualsense")) return true;
        }
        return false;
    }

    void StartMicrophoneCapture()
    {
        StopMicrophoneCapture();
        if (Microphone.devices != null && Microphone.devices.Length > 0)
        {
            // PS4 (DualShock 4) tidak memiliki mikrofon built-in (port audio PS4 kosong bila tanpa headset 3.5mm),
            // jadi hindari memilih "Wireless Controller" pada PS4 dan pakai mikrofon default laptop/PC (atau DualSense PS5).
            activeMicDevice = Microphone.devices[0];
            for (int i = 0; i < Microphone.devices.Length; i++)
            {
                string d = Microphone.devices[i].ToLowerInvariant();
                if (d.Contains("dualsense"))
                {
                    activeMicDevice = Microphone.devices[i];
                    break;
                }
                if (!d.Contains("wireless controller") && !d.Contains("dualshock"))
                {
                    activeMicDevice = Microphone.devices[i];
                    break;
                }
            }
            try
            {
                micClip = Microphone.Start(activeMicDevice, true, 1, 22050);
            }
            catch
            {
                micClip = null;
                activeMicDevice = null;
            }
        }
    }

    void StopMicrophoneCapture()
    {
        if (!string.IsNullOrEmpty(activeMicDevice))
        {
            try
            {
                if (Microphone.IsRecording(activeMicDevice))
                    Microphone.End(activeMicDevice);
            }
            catch { }
        }
        micClip = null;
        activeMicDevice = null;
    }

    float ReadMicBlowLevel()
    {
        if (micClip == null || string.IsNullOrEmpty(activeMicDevice)) return 0f;
        int pos = Microphone.GetPosition(activeMicDevice) - micSamples.Length;
        if (pos < 0) return 0f;
        micClip.GetData(micSamples, pos);
        float sum = 0f;
        for (int i = 0; i < micSamples.Length; i++)
            sum += micSamples[i] * micSamples[i];
        return Mathf.Sqrt(sum / micSamples.Length);
    }

    void UpdateBlowWind(float dt)
    {
        float micLevel = ReadMicBlowLevel();
        bool blowing = micLevel > 0.015f;
        bool buttonFallback = GamepadInput.GetR2Held() || GamepadInput.GetInteractHeld() || Input.GetKey(KeyCode.Space);

        if (blowing || buttonFallback)
        {
            float gain = blowing ? Mathf.Clamp(micLevel * 7.5f, 0.45f, 1.0f) : 0.55f;
            blowProgress = Mathf.Clamp01(blowProgress + gain * dt);
            GamepadInput.TriggerRumble(0.25f * blowProgress, 0.35f * blowProgress, 0.12f);
        }
        else
        {
            blowProgress = Mathf.Max(0f, blowProgress - 0.16f * dt);
        }

        UpdateBlowWindUi();
        if (blowProgress >= 1f)
        {
            CompleteActivePuzzle("Aliran angin teruji optimal! Energi kinetik angin siap memutar turbin.");
        }
    }

    void UpdateBlowWindUi()
    {
        if (blowFillBar != null) blowFillBar.fillAmount = blowProgress;
        if (blowStatusText != null)
        {
            string micInfo = !string.IsNullOrEmpty(activeMicDevice) ? "Mic aktif: Tiup sekarang!" : "Mic tidak terdeteksi — tahan [Space] / [R2] / [X]";
            blowStatusText.text = $"{Mathf.RoundToInt(blowProgress * 100f)}%   |   {micInfo}";
        }
    }

    // ==================== GYRO BALANCE (MIRINGKAN CONTROLLER) ====================

    void UpdateGyroBalance(float dt)
    {
        // Baca kemiringan asli sensor Gyro/Accelerometer PS4/PS5 (DualShockHidReader) — tidak perlu tekan R2!
        Vector2 tilt = GamepadInput.GetGyroTilt(out bool hasHardwareGyro);

        // Opsional: tetap dukung geser Analog Kanan/Kiri sebagai bantuan halus
        Vector2 stick = GamepadInput.GetLookStick();
        if (stick.sqrMagnitude < 0.04f) stick = GamepadInput.GetMoveStick();
        tilt = Vector2.ClampMagnitude(tilt + stick, 1.25f);

        // Turbulensi ringan agar terasa hidup
        Vector2 drift = new Vector2(Mathf.Sin(Time.unscaledTime * 1.9f), Mathf.Cos(Time.unscaledTime * 1.5f)) * 22f;
        float speed = hasHardwareGyro ? 245f : 195f;
        gyroBallPos += (tilt * speed + drift) * dt;
        gyroBallPos = Vector2.ClampMagnitude(gyroBallPos, 82f);

        bool inCenter = gyroBallPos.magnitude <= 34f;
        if (inCenter)
        {
            gyroHoldProgress = Mathf.Clamp01(gyroHoldProgress + dt / 1.8f);
        }
        else
        {
            gyroHoldProgress = Mathf.Max(0f, gyroHoldProgress - dt * 0.35f);
        }

        UpdateGyroBalanceUi();
        if (gyroHoldProgress >= 1f)
        {
            GamepadInput.TriggerRumble(0.2f, 0.4f, 0.2f);
            CompleteActivePuzzle("Keseimbangan struktur terkalibrasi rata dengan sensor kemiringan.");
        }
    }

    void UpdateGyroBalanceUi()
    {
        if (gyroBallRect != null) gyroBallRect.anchoredPosition = gyroBallPos;
        if (gyroHoldFill != null) gyroHoldFill.fillAmount = gyroHoldProgress;
        if (gyroStatusText != null)
        {
            if (gyroBallPos.magnitude <= 34f)
            {
                gyroStatusText.text = $"SEIMBANG! Tahan... {Mathf.RoundToInt(gyroHoldProgress * 100f)}%";
            }
            else
            {
                gyroStatusText.text = GamepadInput.HasHardwareGyro
                    ? "Sensor Gyro Aktif: Miringkan controller ke lingkaran tengah!"
                    : "Geser Analog Kanan/Kiri ke lingkaran tengah!";
            }
        }
    }

    internal void BeginWireDrag(int leftIndex, PointerEventData eventData)
    {
        if (active == null || active.mode != PuzzleMode.WireDrag || active.finishing) return;
        if (leftIndex < 0 || leftIndex >= 4 || wireConnected[leftIndex]) return;

        draggingWireIndex = leftIndex;
        wireLines[leftIndex].gameObject.SetActive(true);
        UpdateWireDrag(leftIndex, eventData);
    }

    internal void UpdateWireDrag(int leftIndex, PointerEventData eventData)
    {
        if (draggingWireIndex != leftIndex) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                wireBoardRect, eventData.position, eventData.pressEventCamera, out Vector2 localEnd))
        {
            Vector2 start = GetTerminalBoardPos(leftTerminals[leftIndex], true);
            PositionWireSegment(wireLines[leftIndex], start, localEnd);
        }
    }

    internal void EndWireDrag(int leftIndex, PointerEventData eventData)
    {
        if (draggingWireIndex != leftIndex) return;
        draggingWireIndex = -1;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                wireBoardRect, eventData.position, eventData.pressEventCamera, out Vector2 dropPos))
        {
            wireLines[leftIndex].gameObject.SetActive(false);
            return;
        }

        int closestRight = -1;
        float closestDist = 62f; // radius snap nyaman
        for (int r = 0; r < 4; r++)
        {
            Vector2 rPos = GetTerminalBoardPos(rightTerminals[r], false);
            float d = Vector2.Distance(dropPos, rPos);
            if (d < closestDist)
            {
                closestDist = d;
                closestRight = r;
            }
        }

        if (closestRight >= 0 && rightColorMap[closestRight] == leftIndex)
        {
            wireConnected[leftIndex] = true;
            Vector2 start = GetTerminalBoardPos(leftTerminals[leftIndex], true);
            Vector2 end = GetTerminalBoardPos(rightTerminals[closestRight], false);
            PositionWireSegment(wireLines[leftIndex], start, end);
            rightSparkImages[closestRight].gameObject.SetActive(true);

            int connectedCount = 0;
            for (int i = 0; i < 4; i++) if (wireConnected[i]) connectedCount++;

            feedbackText.color = new Color(0.12f, 0.52f, 0.24f);
            feedbackText.text = $"Kabel {WireNames[leftIndex]} tersambung! ({connectedCount}/4)";

            if (connectedCount >= 4)
            {
                CompleteActivePuzzle("Seluruh jalur kabel warna tersambung benar sesuai polaritas dan proteksi.");
            }
        }
        else
        {
            wireLines[leftIndex].gameObject.SetActive(false);
            if (closestRight >= 0)
            {
                feedbackText.color = new Color(0.80f, 0.18f, 0.14f);
                feedbackText.text = $"Warna tidak cocok! Tarik kabel {WireNames[leftIndex]} ke terminal {WireNames[leftIndex]}.";
                active?.error?.Invoke("Sambungan warna kabel belum cocok.");
            }
        }
    }

    Vector2 GetTerminalBoardPos(RectTransform term, bool isLeft)
    {
        Vector2 pos = term.anchoredPosition;
        pos.x += isLeft ? (term.sizeDelta.x * 0.45f) : (-term.sizeDelta.x * 0.45f);
        return pos;
    }

    void PositionWireSegment(RectTransform lineRect, Vector2 start, Vector2 end)
    {
        Vector2 diff = end - start;
        float dist = Mathf.Max(8f, diff.magnitude);
        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
        lineRect.anchoredPosition = start;
        lineRect.sizeDelta = new Vector2(dist, 16f);
        lineRect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // ==================== SEQUENCE ====================

    void CycleSequenceChoice(int index)
    {
        if (active == null || active.sequence == null) return;
        active.choices[index] = (active.choices[index] + 1) % active.sequence.choices.Length;
        RefreshSequenceButtonText(index);
    }

    void RefreshSequenceButtonText(int index)
    {
        if (active == null || active.sequence == null) return;
        seqValueTexts[index].text = active.sequence.choices[active.choices[index]];
    }

    void ValidateSequence()
    {
        if (active == null || active.sequence == null) return;
        for (int i = 0; i < active.choices.Length; i++)
        {
            if (active.choices[i] != i)
            {
                feedbackText.color = new Color(0.80f, 0.18f, 0.14f);
                feedbackText.text = $"{active.sequence.labels[i]} belum cocok dengan diagram simulasi.";
                active.error?.Invoke(feedbackText.text);
                return;
            }
        }
        CompleteActivePuzzle(active.sequence.lesson);
    }

    void CompleteActivePuzzle(string lesson)
    {
        if (active == null) return;
        active.finishing = true;
        Action onSuccess = active.success;
        CloseAndRestoreCursor();
        ShowNotice($"Berhasil! {lesson}");
        onSuccess?.Invoke();
    }

    void ShowNotice(string text)
    {
        if (noticeText == null) return;
        noticeText.text = text;
        noticeText.enabled = true;
        noticeUntil = Time.unscaledTime + 4.5f;
    }

    // ==================== PROCEDURAL SPRITES & UI BUILD ====================

    void CreateProceduralSprites()
    {
        // Ring 192x192 untuk Circle Hit
        int size = 192;
        Texture2D ringTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = (size - 1) * 0.5f;
        float outerR = size * 0.48f;
        float innerR = size * 0.34f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float a = (d >= innerR && d <= outerR) ? 1f : 0f;
                if (Mathf.Abs(d - outerR) < 1.5f) a = Mathf.Clamp01((outerR + 1.5f - d) / 3f);
                if (Mathf.Abs(d - innerR) < 1.5f) a = Mathf.Clamp01((d - (innerR - 1.5f)) / 3f);
                ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        ringTex.Apply();
        ringSprite = Sprite.Create(ringTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));

        // Solid circle 64x64 untuk Hit Bar marker
        int cSize = 64;
        Texture2D cTex = new Texture2D(cSize, cSize, TextureFormat.RGBA32, false);
        float cCenter = (cSize - 1) * 0.5f;
        float cRad = cSize * 0.45f;
        for (int y = 0; y < cSize; y++)
        {
            for (int x = 0; x < cSize; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cCenter, cCenter));
                float a = Mathf.Clamp01(cRad - d + 1f);
                cTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        cTex.Apply();
        circleSprite = Sprite.Create(cTex, new Rect(0, 0, cSize, cSize), new Vector2(0.5f, 0.5f));
    }

    void BuildUi()
    {
        ThemeUI.EnsureAssets();
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 140;
        rootCanvas = canvas;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        noticeText = MakeText(transform, "PuzzleNotice", "", 22, FontStyles.Bold, new Color(0.95f, 0.98f, 0.85f),
            TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(1020f, 38f));
        noticeText.raycastTarget = false;
        noticeText.enabled = false;

        RectTransform overlayRt = ThemeUI.CreateOverlay("PuzzleOverlay", transform, ThemeUI.Colors.OverlayDim, true);
        overlayRoot = overlayRt.gameObject;

        cardRect = ThemeUI.CreateRibbonCard("PuzzleCard", overlayRt, "KALIBRASI RAKITAN", new Vector2(740f, 520f), 320f, SuspendPuzzle);

        titleText = MakeText(cardRect, "Title", "", 24, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -66f), new Vector2(-64f, 34f));
        subtitleText = MakeText(cardRect, "Subtitle", "", 16, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -104f), new Vector2(-64f, 44f));

        BuildHitBarUi(cardRect);
        BuildCircleHitUi(cardRect);
        BuildWireDragUi(cardRect);
        BuildBlowWindUi(cardRect);
        BuildGyroBalanceUi(cardRect);
        BuildSequenceUi(cardRect);

        feedbackText = MakeText(cardRect, "Feedback", "", 15, FontStyles.Bold, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.Center, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 30f), new Vector2(-56f, 32f));
    }

    void BuildHitBarUi(RectTransform parent)
    {
        hitBarGroup = new GameObject("HitBarGroup", typeof(RectTransform));
        RectTransform rt = hitBarGroup.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(36f, 70f);
        rt.offsetMax = new Vector2(-36f, -150f);

        // Outer dark gray rounded bar track (gaya referensi Hit Bar)
        GameObject trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image), typeof(Button));
        hitTrackRect = trackGo.GetComponent<RectTransform>();
        hitTrackRect.SetParent(rt, false);
        hitTrackRect.anchorMin = new Vector2(0.5f, 0.65f);
        hitTrackRect.anchorMax = new Vector2(0.5f, 0.65f);
        hitTrackRect.sizeDelta = new Vector2(560f, 54f);
        Image trackImg = trackGo.GetComponent<Image>();
        trackImg.color = new Color(0.32f, 0.34f, 0.38f);
        Outline trackOut = trackGo.AddComponent<Outline>();
        trackOut.effectColor = new Color(0.14f, 0.15f, 0.18f);
        trackOut.effectDistance = new Vector2(3f, -3f);
        trackGo.GetComponent<Button>().onClick.AddListener(AttemptHitBar);

        // Cyan target sweet-spot zone
        GameObject zoneGo = new GameObject("TargetZone", typeof(RectTransform), typeof(Image));
        hitZoneRect = zoneGo.GetComponent<RectTransform>();
        hitZoneRect.SetParent(hitTrackRect, false);
        Image zoneImg = zoneGo.GetComponent<Image>();
        zoneImg.color = new Color(0.15f, 0.85f, 0.85f);
        zoneImg.raycastTarget = false;

        // Moving white circular indicator
        GameObject markerGo = new GameObject("MovingMarker", typeof(RectTransform), typeof(Image));
        hitMarkerRect = markerGo.GetComponent<RectTransform>();
        hitMarkerRect.SetParent(hitTrackRect, false);
        hitMarkerRect.anchorMin = hitMarkerRect.anchorMax = new Vector2(0.5f, 0.5f);
        hitMarkerRect.sizeDelta = new Vector2(40f, 40f);
        Image markerImg = markerGo.GetComponent<Image>();
        markerImg.sprite = circleSprite;
        markerImg.color = Color.white;
        markerImg.raycastTarget = false;
        Outline markerOut = markerGo.AddComponent<Outline>();
        markerOut.effectColor = new Color(0.12f, 0.14f, 0.18f);
        markerOut.effectDistance = new Vector2(2f, -2f);

        hitBarActionBtn = ThemeUI.CreateGlossyButton("HitBarClickBtn", rt, "KLIK / TEKAN [SPACE] SEKARANG!",
            new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(360f, 54f),
            ThemeUI.ButtonRole.Primary, AttemptHitBar, 18f);
    }

    void BuildCircleHitUi(RectTransform parent)
    {
        circleHitGroup = new GameObject("CircleHitGroup", typeof(RectTransform));
        RectTransform rt = circleHitGroup.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(36f, 70f);
        rt.offsetMax = new Vector2(-36f, -145f);

        GameObject ringHost = new GameObject("CircleContainer", typeof(RectTransform), typeof(Button));
        circleContainer = ringHost.GetComponent<RectTransform>();
        circleContainer.SetParent(rt, false);
        circleContainer.anchorMin = circleContainer.anchorMax = new Vector2(0.5f, 0.62f);
        circleContainer.sizeDelta = new Vector2(196f, 196f);
        ringHost.GetComponent<Button>().onClick.AddListener(AttemptCircleHit);

        // Background light-gray ring
        GameObject bgRing = new GameObject("BgRing", typeof(RectTransform), typeof(Image));
        RectTransform bgRt = bgRing.GetComponent<RectTransform>();
        bgRt.SetParent(circleContainer, false);
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bgRing.GetComponent<Image>();
        bgImg.sprite = ringSprite;
        bgImg.color = new Color(0.76f, 0.78f, 0.80f);

        // Cyan target arc (Radial360)
        GameObject arcGo = new GameObject("TargetArc", typeof(RectTransform), typeof(Image));
        RectTransform arcRt = arcGo.GetComponent<RectTransform>();
        arcRt.SetParent(circleContainer, false);
        arcRt.anchorMin = Vector2.zero;
        arcRt.anchorMax = Vector2.one;
        arcRt.offsetMin = Vector2.zero;
        arcRt.offsetMax = Vector2.zero;
        circleZoneArc = arcGo.GetComponent<Image>();
        circleZoneArc.sprite = ringSprite;
        circleZoneArc.type = Image.Type.Filled;
        circleZoneArc.fillMethod = Image.FillMethod.Radial360;
        circleZoneArc.fillOrigin = (int)Image.Origin360.Top;
        circleZoneArc.fillClockwise = true;
        circleZoneArc.color = new Color(0.15f, 0.85f, 0.85f);
        circleZoneArc.raycastTarget = false;

        // Orbiting white marker
        GameObject pivotGo = new GameObject("MarkerPivot", typeof(RectTransform));
        circleMarkerPivot = pivotGo.GetComponent<RectTransform>();
        circleMarkerPivot.SetParent(circleContainer, false);
        circleMarkerPivot.anchorMin = circleMarkerPivot.anchorMax = new Vector2(0.5f, 0.5f);
        circleMarkerPivot.sizeDelta = Vector2.zero;

        GameObject dotGo = new GameObject("MarkerBox", typeof(RectTransform), typeof(Image));
        RectTransform dotRt = dotGo.GetComponent<RectTransform>();
        dotRt.SetParent(circleMarkerPivot, false);
        dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
        dotRt.anchoredPosition = new Vector2(0f, 80f);
        dotRt.sizeDelta = new Vector2(22f, 30f);
        Image dotImg = dotGo.GetComponent<Image>();
        dotImg.color = Color.white;
        dotImg.raycastTarget = false;
        Outline dotOut = dotGo.AddComponent<Outline>();
        dotOut.effectColor = new Color(0.12f, 0.14f, 0.18f);
        dotOut.effectDistance = new Vector2(2f, -2f);

        circleActionBtn = ThemeUI.CreateGlossyButton("CircleHitBtn", rt, "KLIK / TEKAN [SPACE] SEKARANG!",
            new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(360f, 52f),
            ThemeUI.ButtonRole.Primary, AttemptCircleHit, 18f);
    }

    void BuildWireDragUi(RectTransform parent)
    {
        wireGroup = new GameObject("WireDragGroup", typeof(RectTransform));
        RectTransform rt = wireGroup.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(36f, 68f);
        rt.offsetMax = new Vector2(-36f, -148f);

        // Panel gelap industrial gaya Among Us Fix Wiring
        GameObject board = new GameObject("WireBoard", typeof(RectTransform), typeof(Image));
        wireBoardRect = board.GetComponent<RectTransform>();
        wireBoardRect.SetParent(rt, false);
        wireBoardRect.anchorMin = Vector2.zero;
        wireBoardRect.anchorMax = Vector2.one;
        wireBoardRect.offsetMin = Vector2.zero;
        wireBoardRect.offsetMax = Vector2.zero;
        board.GetComponent<Image>().color = new Color(0.11f, 0.13f, 0.16f, 0.98f);
        Outline boardOut = board.AddComponent<Outline>();
        boardOut.effectColor = new Color(0.32f, 0.35f, 0.40f);
        boardOut.effectDistance = new Vector2(3f, -3f);

        // Rel samping kiri & kanan
        CreatePanelBar(wireBoardRect, "LeftRail", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(34f, 0f), new Vector2(68f, 0f), new Color(0.24f, 0.26f, 0.30f));
        CreatePanelBar(wireBoardRect, "RightRail", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-34f, 0f), new Vector2(68f, 0f), new Color(0.24f, 0.26f, 0.30f));

        float[] rowY = { 104f, 35f, -35f, -104f };

        for (int i = 0; i < 4; i++)
        {
            // Left terminal (draggable)
            GameObject lt = new GameObject("LeftTerm_" + i, typeof(RectTransform), typeof(Image));
            RectTransform lrt = lt.GetComponent<RectTransform>();
            lrt.SetParent(wireBoardRect, false);
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.anchoredPosition = new Vector2(-286f, rowY[i]);
            lrt.sizeDelta = new Vector2(82f, 32f);
            leftStubImages[i] = lt.GetComponent<Image>();
            leftStubImages[i].color = WirePalette[i];
            leftTerminals[i] = lrt;

            // Klip kuning atas-bawah gaya Among Us
            CreateClip(lrt, true);
            WireTerminalDragger dragger = lt.AddComponent<WireTerminalDragger>();
            dragger.Setup(this, i);

            // Right terminal (drop target)
            GameObject rtObj = new GameObject("RightTerm_" + i, typeof(RectTransform), typeof(Image));
            RectTransform rrt = rtObj.GetComponent<RectTransform>();
            rrt.SetParent(wireBoardRect, false);
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(286f, rowY[i]);
            rrt.sizeDelta = new Vector2(82f, 32f);
            rightStubImages[i] = rtObj.GetComponent<Image>();
            rightStubImages[i].color = WirePalette[i];
            rightTerminals[i] = rrt;
            CreateClip(rrt, false);

            // Indikator sambungan tembaga/percikan saat tersambung
            GameObject spark = new GameObject("ConnectedSpark_" + i, typeof(RectTransform), typeof(Image));
            RectTransform srt = spark.GetComponent<RectTransform>();
            srt.SetParent(rrt, false);
            srt.anchorMin = srt.anchorMax = new Vector2(0f, 0.5f);
            srt.anchoredPosition = new Vector2(2f, 0f);
            srt.sizeDelta = new Vector2(22f, 22f);
            rightSparkImages[i] = spark.GetComponent<Image>();
            rightSparkImages[i].sprite = circleSprite;
            rightSparkImages[i].color = new Color(0.95f, 0.55f, 0.16f);
            rightSparkImages[i].raycastTarget = false;
            spark.SetActive(false);

            // Garis kabel dinamis yang ditarik
            GameObject line = new GameObject("WireLine_" + i, typeof(RectTransform), typeof(Image));
            RectTransform lineRt = line.GetComponent<RectTransform>();
            lineRt.SetParent(wireBoardRect, false);
            lineRt.anchorMin = lineRt.anchorMax = new Vector2(0.5f, 0.5f);
            lineRt.pivot = new Vector2(0f, 0.5f);
            lineRt.sizeDelta = new Vector2(40f, 16f);
            wireLineImages[i] = line.GetComponent<Image>();
            wireLineImages[i].color = WirePalette[i];
            wireLineImages[i].raycastTarget = false;
            Outline lineOut = line.AddComponent<Outline>();
            lineOut.effectColor = new Color(0.05f, 0.05f, 0.07f, 0.85f);
            lineOut.effectDistance = new Vector2(0f, -2f);
            wireLines[i] = lineRt;
            line.SetActive(false);
        }

        // Kotak highlight kuning untuk navigasi kabel pakai controller
        GameObject hi = new GameObject("WirePadHighlight", typeof(RectTransform), typeof(Image));
        wirePadHighlight = hi.GetComponent<RectTransform>();
        wirePadHighlight.SetParent(wireBoardRect, false);
        wirePadHighlight.anchorMin = wirePadHighlight.anchorMax = new Vector2(0.5f, 0.5f);
        wirePadHighlight.sizeDelta = new Vector2(96f, 44f);
        Image hiImg = hi.GetComponent<Image>();
        hiImg.color = new Color(1f, 0.92f, 0.20f, 0.28f);
        hiImg.raycastTarget = false;
        Outline hiOut = hi.AddComponent<Outline>();
        hiOut.effectColor = new Color(1f, 0.90f, 0.15f, 1f);
        hiOut.effectDistance = new Vector2(3f, -3f);
        hi.SetActive(false);
    }

    void BuildBlowWindUi(RectTransform parent)
    {
        blowGroup = new GameObject("BlowWindGroup", typeof(RectTransform));
        RectTransform rt = blowGroup.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(40f, 70f);
        rt.offsetMax = new Vector2(-40f, -155f);

        GameObject barBg = new GameObject("BlowBarBg", typeof(RectTransform), typeof(Image));
        RectTransform bgRt = barBg.GetComponent<RectTransform>();
        bgRt.SetParent(rt, false);
        bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.58f);
        bgRt.sizeDelta = new Vector2(540f, 52f);
        barBg.GetComponent<Image>().color = new Color(0.24f, 0.27f, 0.32f);

        GameObject fill = new GameObject("BlowFill", typeof(RectTransform), typeof(Image));
        RectTransform fillRt = fill.GetComponent<RectTransform>();
        fillRt.SetParent(bgRt, false);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(5f, 5f);
        fillRt.offsetMax = new Vector2(-5f, -5f);
        blowFillBar = fill.GetComponent<Image>();
        Texture2D solidTex = Texture2D.whiteTexture;
        blowFillBar.sprite = Sprite.Create(solidTex, new Rect(0, 0, solidTex.width, solidTex.height), new Vector2(0.5f, 0.5f));
        blowFillBar.color = new Color(0.16f, 0.86f, 0.88f);
        blowFillBar.type = Image.Type.Filled;
        blowFillBar.fillMethod = Image.FillMethod.Horizontal;
        blowFillBar.fillOrigin = (int)Image.OriginHorizontal.Left;
        blowFillBar.fillAmount = 0f;

        blowStatusText = MakeText(rt, "BlowStatus", "0%", 20, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.Center, new Vector2(0f, 0.22f), new Vector2(1f, 0.22f), Vector2.zero, new Vector2(0f, 40f));
    }

    void BuildGyroBalanceUi(RectTransform parent)
    {
        gyroGroup = new GameObject("GyroBalanceGroup", typeof(RectTransform));
        RectTransform rt = gyroGroup.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(40f, 70f);
        rt.offsetMax = new Vector2(-40f, -148f);

        // Lingkaran luar sensor level
        GameObject dish = new GameObject("GyroDish", typeof(RectTransform), typeof(Image));
        RectTransform dishRt = dish.GetComponent<RectTransform>();
        dishRt.SetParent(rt, false);
        dishRt.anchorMin = dishRt.anchorMax = new Vector2(0.5f, 0.60f);
        dishRt.sizeDelta = new Vector2(196f, 196f);
        Image dishImg = dish.GetComponent<Image>();
        dishImg.sprite = circleSprite;
        dishImg.color = new Color(0.22f, 0.25f, 0.30f);

        // Zona target tengah (cyan)
        GameObject zone = new GameObject("CenterZone", typeof(RectTransform), typeof(Image));
        RectTransform zoneRt = zone.GetComponent<RectTransform>();
        zoneRt.SetParent(dishRt, false);
        zoneRt.anchorMin = zoneRt.anchorMax = new Vector2(0.5f, 0.5f);
        zoneRt.sizeDelta = new Vector2(74f, 74f);
        Image zoneImg = zone.GetComponent<Image>();
        zoneImg.sprite = circleSprite;
        zoneImg.color = new Color(0.15f, 0.85f, 0.85f, 0.55f);

        // Progress ring pengisian saat seimbang
        GameObject prog = new GameObject("HoldFill", typeof(RectTransform), typeof(Image));
        RectTransform progRt = prog.GetComponent<RectTransform>();
        progRt.SetParent(dishRt, false);
        progRt.anchorMin = Vector2.zero;
        progRt.anchorMax = Vector2.one;
        progRt.offsetMin = Vector2.zero;
        progRt.offsetMax = Vector2.zero;
        gyroHoldFill = prog.GetComponent<Image>();
        gyroHoldFill.sprite = ringSprite;
        gyroHoldFill.type = Image.Type.Filled;
        gyroHoldFill.fillMethod = Image.FillMethod.Radial360;
        gyroHoldFill.fillOrigin = (int)Image.Origin360.Top;
        gyroHoldFill.color = new Color(0.24f, 0.94f, 0.48f);
        gyroHoldFill.fillAmount = 0f;

        // Bola keseimbangan putih
        GameObject ball = new GameObject("GyroBall", typeof(RectTransform), typeof(Image));
        gyroBallRect = ball.GetComponent<RectTransform>();
        gyroBallRect.SetParent(dishRt, false);
        gyroBallRect.anchorMin = gyroBallRect.anchorMax = new Vector2(0.5f, 0.5f);
        gyroBallRect.sizeDelta = new Vector2(30f, 30f);
        Image ballImg = ball.GetComponent<Image>();
        ballImg.sprite = circleSprite;
        ballImg.color = Color.white;

        gyroStatusText = MakeText(rt, "GyroStatus", "", 18, FontStyles.Bold, ThemeUI.Colors.TextDark,
            TextAlignmentOptions.Center, new Vector2(0f, 0.10f), new Vector2(1f, 0.10f), Vector2.zero, new Vector2(0f, 36f));
    }

    void CreatePanelBar(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    void CreateClip(RectTransform parent, bool isLeft)
    {
        GameObject clip = new GameObject("YellowClip", typeof(RectTransform), typeof(Image));
        RectTransform rt = clip.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(isLeft ? 1f : 0f, 0.5f);
        rt.anchoredPosition = new Vector2(isLeft ? -8f : 8f, 0f);
        rt.sizeDelta = new Vector2(18f, 40f);
        Image img = clip.GetComponent<Image>();
        img.color = new Color(0.95f, 0.82f, 0.14f);
        img.raycastTarget = false;
    }

    void BuildSequenceUi(RectTransform parent)
    {
        sequenceGroup = new GameObject("SequenceGroup", typeof(RectTransform));
        RectTransform rt = sequenceGroup.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(36f, 70f);
        rt.offsetMax = new Vector2(-36f, -150f);

        for (int i = 0; i < seqButtons.Length; i++)
        {
            int idx = i;
            float y = 78f - i * 68f;
            seqLabelTexts[i] = MakeText(rt, "Label_" + i, "", 18, FontStyles.Bold, ThemeUI.Colors.TextDark,
                TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(0.45f, 0.5f), new Vector2(0f, y), new Vector2(0f, 42f));

            Button btn = ThemeUI.CreateGlossyButton("SeqBtn_" + i, rt, "",
                new Vector2(0.73f, 0.5f), new Vector2(0f, y), new Vector2(320f, 48f),
                ThemeUI.ButtonRole.Secondary, () => CycleSequenceChoice(idx), 16f);
            seqButtons[i] = btn;
            seqValueTexts[i] = btn.GetComponentInChildren<TMP_Text>();
        }

        ThemeUI.CreateGlossyButton("VerifySeqBtn", rt, "KONFIRMASI SUSUNAN",
            new Vector2(0.5f, 0.10f), Vector2.zero, new Vector2(300f, 48f),
            ThemeUI.ButtonRole.Primary, ValidateSequence, 17f);
    }

    static TMP_Text MakeText(Transform parent, string name, string content, float size, FontStyles style, Color color,
        TextAlignmentOptions align, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = true;
        return tmp;
    }

    sealed class WireTerminalDragger : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private AssemblyMiniPuzzleUI owner;
        private int wireIndex;

        public void Setup(AssemblyMiniPuzzleUI ui, int index)
        {
            owner = ui;
            wireIndex = index;
        }

        public void OnPointerDown(PointerEventData eventData) => owner?.BeginWireDrag(wireIndex, eventData);
        public void OnDrag(PointerEventData eventData) => owner?.UpdateWireDrag(wireIndex, eventData);
        public void OnPointerUp(PointerEventData eventData) => owner?.EndWireDrag(wireIndex, eventData);
    }
}
