using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Overlay kuis energi bertema kartun (tombol K). 10 soal pilihan ganda berbasis Codex.</summary>
public class EnergyQuizUI : MonoBehaviour
{
    public static EnergyQuizUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static event System.Action<int> OnQuizResearchPointsAwarded;

    struct Q { public string q; public string[] opt; public int ans; public string why; }

    static readonly Q[] Bank =
    {
        new Q { q = "Berapa efisiensi PLTS silikon komersial dibanding sel tandem perovskite rekor LONGi 2026?",
            opt = new[] { "22-24% vs 35,5%", "10-12% vs 20%", "35,5% vs 22-24%", "50% vs 35,5%" }, ans = 0,
            why = "Silikon komersial ~22-24%, sedangkan tandem perovskite-silikon LONGi mencapai 35,5% (2026)." },
        new Q { q = "Fervo Energy (Utah, Sept 2026) mengembangkan pembangkit apa?",
            opt = new[] { "Panas bumi EGS (Enhanced Geothermal)", "Tenaga surya terapung", "Fusi nuklir", "Turbin angin lepas pantai" }, ans = 0,
            why = "Fervo memakai teknologi EGS: mengebor sumur dalam & horizontal untuk panas bumi di mana saja." },
        new Q { q = "Pembangkit energi osmotik (gradien salinitas) beroperasi di Denmark (2023) dan di mana pada Agustus 2025?",
            opt = new[] { "Fukuoka, Jepang", "Bali, Indonesia", "Oslo, Norwegia", "Texas, AS" }, ans = 0,
            why = "Osmotik memanfaatkan beda salinitas air tawar dan laut: Denmark 2023, Fukuoka (Jepang) Agustus 2025." },
        new Q { q = "Perangkat gelombang MARMOK-A-5 dan lokasi uji PacWave (Agustus 2026) memanfaatkan energi apa?",
            opt = new[] { "Gelombang laut", "Arus sungai", "Panas matahari", "Biomassa" }, ans = 0,
            why = "MARMOK-A-5 adalah konverter energi gelombang; PacWave (AS) adalah fasilitas uji gelombang." },
        new Q { q = "AWE (Airborne Wind Energy) SkySails di Mauritius memakai apa untuk menangkap angin?",
            opt = new[] { "Layang-layang/kite berketinggian", "Menara beton 200 m", "Bendungan", "Cermin parabola" }, ans = 0,
            why = "AWE memakai kite atau drone di ketinggian untuk menangkap angin yang lebih kuat dan stabil." },
        new Q { q = "Potensi OTEC Indonesia sekitar 57 GW. Proyek percontohan di Bali Utara berkapasitas?",
            opt = new[] { "5 MW", "500 MW", "50 kW", "5 GW" }, ans = 0,
            why = "OTEC memakai beda suhu laut permukaan-dalam. Potensi Indonesia 57 GW; Bali Utara 5 MW." },
        new Q { q = "SBSP (tenaga surya dari luar angkasa) Caltech MAPLE mengirim daya ke Bumi dengan efisiensi sekitar?",
            opt = new[] { "20,8%", "2,0%", "80%", "100%" }, ans = 0,
            why = "Eksperimen MAPLE Caltech mentransmisikan daya nirkabel dengan efisiensi sekitar 20,8%." },
        new Q { q = "Fusi (target Helion 2028) dalam Codex dijuluki apa?",
            opt = new[] { "Bersih, bukan terbarukan", "Terbarukan, tapi kotor", "Bersih dan terbarukan", "Fosil generasi baru" }, ans = 0,
            why = "Fusi nyaris tanpa emisi karbon, tetapi bahan bakarnya terbatas sehingga bukan terbarukan." },
        new Q { q = "Apa tujuan SDG 7?",
            opt = new[] { "Energi bersih & terjangkau untuk semua", "Mengakhiri kemiskinan", "Kehidupan di bawah laut", "Pendidikan berkualitas" }, ans = 0,
            why = "SDG 7 = Affordable and Clean Energy: akses energi andal, modern, dan berkelanjutan untuk semua." },
        new Q { q = "Apa fungsi inverter pada PLTS?",
            opt = new[] { "Mengubah listrik DC menjadi AC", "Mengubah AC menjadi DC", "Menyimpan listrik", "Menaikkan sinar matahari" }, ans = 0,
            why = "Panel surya menghasilkan DC; inverter mengubahnya ke AC agar dipakai rumah dan jaringan PLN." },
    };

    GameObject root;
    TMP_Text qText, feedback, progress;
    Button[] optBtns = new Button[4];
    TMP_Text[] optTexts = new TMP_Text[4];
    Button nextBtn;
    int[] order;
    int idx;
    bool answered, wasLocked;
    PlayerController player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("EnergyQuizUI").AddComponent<EnergyQuizUI>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        IsOpen = false;
        DontDestroyOnLoad(gameObject);
        BuildUi();
        root.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        IsOpen = false;
    }

    void Update()
    {
        bool blocked = HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay ||
            EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen || TechTreeUI.IsOpen || PrestigeUI.IsOpen ||
            PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen;
        if (IsOpen && (blocked || Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetCancelDown()))
        { SetOpen(false); return; }
        if (blocked) return;
        if (Input.GetKeyDown(KeyCode.K)) SetOpen(!IsOpen);
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        root.SetActive(open);
        if (open)
        {
            player = FindObjectOfType<PlayerController>();
            wasLocked = Cursor.lockState == CursorLockMode.Locked;
            if (player != null) player.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            root.transform.SetAsLastSibling();
            Shuffle();
            ShowQuestion();
        }
        else if (!PauseMenu.IsPaused && !HomeScreenManager.IsAtHome)
        {
            if (player != null) { player.SetInputEnabled(true); player.SetCursorLocked(wasLocked); }
            else { Cursor.lockState = wasLocked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !wasLocked; }
        }
    }

    void Shuffle()
    {
        order = new int[Bank.Length];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        for (int i = order.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
        idx = 0;
    }

    void ShowQuestion()
    {
        Q q = Bank[order[idx]];
        answered = false;
        progress.text = $"Soal <b>{idx + 1}/{Bank.Length}</b>   •   Jawab benar untuk +20 XP & +10 RP   •   <b>[K / Esc]</b> Tutup";
        qText.text = q.q;
        feedback.text = "<color=#755E38>Pilih salah satu jawaban di atas.</color>";
        nextBtn.gameObject.SetActive(false);

        int shift = Random.Range(0, 4);
        for (int i = 0; i < 4; i++)
        {
            optBtns[i].interactable = true;
            ThemeUI.ApplyGlossyButtonRole(optBtns[i], ThemeUI.ButtonRole.Secondary, false);
            int src = (i + shift) % 4;
            optTexts[i].text = $"  {(char)('A' + i)}.  {q.opt[src]}";
            optTexts[i].alignment = TextAlignmentOptions.MidlineLeft;
            int chosen = src;
            optBtns[i].onClick.RemoveAllListeners();
            int slot = i;
            optBtns[i].onClick.AddListener(() => Answer(slot, chosen == q.ans, q, shift));
        }
    }

    void Answer(int slot, bool correct, Q q, int shift)
    {
        if (answered) return;
        answered = true;
        for (int i = 0; i < 4; i++) optBtns[i].interactable = false;

        int correctSlot = (q.ans - shift + 4) % 4;
        TintAnswerButton(optBtns[correctSlot], ThemeUI.Colors.BtnNormal, ThemeUI.Colors.TextWhite);

        PlayerProgressionManager prog = PlayerProgressionManager.Instance;
        if (correct)
        {
            prog?.AddXP(20, "Kuis Energi");
            OnQuizResearchPointsAwarded?.Invoke(10);
            ImpactAndAchievementsManager.RegisterQuizCorrect();
            feedback.color = ThemeUI.Colors.GreenDark;
            feedback.text = $"<b>Benar! +20 XP, +10 Poin Riset.</b>\n{q.why}";
        }
        else
        {
            TintAnswerButton(optBtns[slot], ThemeUI.Colors.BtnDangerNormal, ThemeUI.Colors.TextWhite);
            prog?.AddXP(5, "Kuis Energi");
            feedback.color = ThemeUI.Colors.ErrorRed;
            feedback.text = $"<b>Belum tepat (+5 XP untuk usahamu).</b>\n<color=#3D2E17>{q.why}</color>";
        }
        nextBtn.gameObject.SetActive(true);
    }

    static void TintAnswerButton(Button btn, Color bg, Color fg)
    {
        var cb = btn.colors;
        cb.disabledColor = bg;
        cb.normalColor = bg;
        btn.colors = cb;
        if (btn.image != null) btn.image.color = Color.white;
        var lbl = btn.GetComponentInChildren<TMP_Text>();
        if (lbl != null)
        {
            lbl.color = fg;
            ThemeUI.AddTextShadow(lbl);
        }
    }

    void Next()
    {
        idx++;
        if (idx >= Bank.Length) { Shuffle(); }
        ShowQuestion();
    }

    void BuildUi()
    {
        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        ThemeUI.EnsureAssets();

        root = new GameObject("QuizCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        Canvas c = root.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 80;
        CanvasScaler cs = root.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        RectTransform overlay = ThemeUI.CreateOverlay("QuizOverlay", root.transform, ThemeUI.Colors.OverlayDim, true);
        RectTransform card = ThemeUI.CreateRibbonCard("Panel", overlay, "KUIS ENERGI BERSIH",
            new Vector2(960f, 690f), 380f, () => SetOpen(false));

        progress = ThemeUI.CreateLabel("Progress", card, "", 15f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(880f, 28f));
        progress.rectTransform.pivot = new Vector2(0.5f, 1f);

        // Kotak pertanyaan inset krem
        RectTransform qBox = ThemeUI.CreateCard("QuestionBox", card, new Vector2(0.5f, 1f), new Vector2(0f, -90f),
            new Vector2(888f, 118f), true);
        qBox.pivot = new Vector2(0.5f, 1f);
        qText = ThemeUI.CreateLabel("Question", qBox, "", 22f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.MidlineLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(844f, 98f));

        // 4 tombol jawaban glossy bertema ThemeUI
        for (int i = 0; i < 4; i++)
        {
            Button btn = ThemeUI.CreateGlossyButton("Opt" + i, card, "", new Vector2(0.5f, 1f),
                new Vector2(0f, -224f - i * 62f), new Vector2(888f, 52f), ThemeUI.ButtonRole.Secondary, null, 19f);
            btn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            optBtns[i] = btn;
            optTexts[i] = btn.GetComponentInChildren<TMP_Text>();
            if (optTexts[i] != null) optTexts[i].alignment = TextAlignmentOptions.MidlineLeft;
        }

        // Kotak penjelasan inset krem
        RectTransform fbBox = ThemeUI.CreateCard("FeedbackBox", card, new Vector2(0.5f, 0f), new Vector2(0f, 88f),
            new Vector2(888f, 108f), true);
        fbBox.pivot = new Vector2(0.5f, 0f);
        feedback = ThemeUI.CreateLabel("Feedback", fbBox, "", 17f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.MidlineLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(844f, 90f));
        feedback.lineSpacing = 4f;

        nextBtn = ThemeUI.CreateGlossyButton("Next", card, "SOAL BERIKUTNYA →",
            new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(280f, 52f),
            ThemeUI.ButtonRole.Primary, Next, 18f);
        nextBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
    }
}
