using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Overlay kuis energi (tombol K). 10 soal pilihan ganda berbasis Codex.</summary>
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
        if (IsOpen && (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen || TechTreeUI.IsOpen || PrestigeUI.IsOpen || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen || Input.GetKeyDown(KeyCode.Escape)))
        { SetOpen(false); return; }
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen || TechTreeUI.IsOpen || PrestigeUI.IsOpen || PakKadesNPC.IsOpen || ExtendedDisasterManager.IsMitigationOpen) return;
        if (Input.GetKeyDown(KeyCode.K)) SetOpen(!IsOpen);
    }

    void SetOpen(bool open)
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
        progress.text = $"[KUIS] Soal {idx + 1}/{Bank.Length}   (K / Esc = tutup)";
        qText.text = q.q;
        feedback.text = "";
        nextBtn.gameObject.SetActive(false);
        for (int i = 0; i < 4; i++)
        {
            optBtns[i].interactable = true;
            optBtns[i].image.color = new Color(0.16f, 0.24f, 0.30f, 1f);
            optTexts[i].text = $"{(char)('A' + i)}. {q.opt[i]}";
        }
        // opsi diacak per-soal: jawaban benar selalu di index 0 pada bank, geser posisinya
        int shift = Random.Range(0, 4);
        for (int i = 0; i < 4; i++)
        {
            int src = (i + shift) % 4;
            optTexts[i].text = $"{(char)('A' + i)}. {q.opt[src]}";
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
        optBtns[correctSlot].image.color = new Color(0.15f, 0.55f, 0.28f);
        PlayerProgressionManager prog = PlayerProgressionManager.Instance;
        if (correct)
        {
            prog?.AddXP(20, "Kuis Energi");
            OnQuizResearchPointsAwarded?.Invoke(10);
            ImpactAndAchievementsManager.RegisterQuizCorrect();
            feedback.color = new Color(0.45f, 1f, 0.55f);
            feedback.text = $"[OK] Benar! +20 XP, +10 Poin Riset.\n{q.why}";
        }
        else
        {
            optBtns[slot].image.color = new Color(0.65f, 0.2f, 0.2f);
            prog?.AddXP(5, "Kuis Energi");
            feedback.color = new Color(1f, 0.8f, 0.45f);
            feedback.text = $"Belum tepat. +5 XP untuk usahamu.\n{q.why}";
        }
        nextBtn.gameObject.SetActive(true);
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

        root = new GameObject("QuizCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        Canvas c = root.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 80;
        CanvasScaler cs = root.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        RectTransform panel = Rect("Panel", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(900f, 620f));
        panel.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.11f, 0.15f, 0.96f);

        progress = Label("Progress", panel, new Vector2(0f, 280f), new Vector2(840f, 36f), 20f, TextAlignmentOptions.Left, new Color(0.6f, 0.9f, 1f));
        qText = Label("Question", panel, new Vector2(0f, 190f), new Vector2(840f, 120f), 28f, TextAlignmentOptions.TopLeft, Color.white);
        for (int i = 0; i < 4; i++)
        {
            RectTransform b = Rect("Opt" + i, panel, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f - i * 62f), new Vector2(840f, 54f));
            Image img = b.gameObject.AddComponent<Image>();
            optBtns[i] = b.gameObject.AddComponent<Button>();
            optBtns[i].targetGraphic = img;
            optTexts[i] = Label("T", b, Vector2.zero, new Vector2(800f, 50f), 24f, TextAlignmentOptions.Left, Color.white);
        }
        feedback = Label("Feedback", panel, new Vector2(0f, -190f), new Vector2(840f, 120f), 22f, TextAlignmentOptions.TopLeft, Color.white);
        RectTransform nb = Rect("Next", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, -275f), new Vector2(260f, 48f));
        Image nimg = nb.gameObject.AddComponent<Image>();
        nimg.color = new Color(0.12f, 0.45f, 0.65f);
        nextBtn = nb.gameObject.AddComponent<Button>();
        nextBtn.targetGraphic = nimg;
        nextBtn.onClick.AddListener(Next);
        Label("T", nb, Vector2.zero, new Vector2(240f, 44f), 22f, TextAlignmentOptions.Center, Color.white).text = "Soal Berikutnya";
    }

    static RectTransform Rect(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(n, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static TMP_Text Label(string n, Transform parent, Vector2 pos, Vector2 size, float fs, TextAlignmentOptions al, Color col)
    {
        RectTransform rt = Rect(n, parent, new Vector2(0.5f, 0.5f), pos, size);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = fs; t.alignment = al; t.color = col; t.raycastTarget = false;
        return t;
    }
}
