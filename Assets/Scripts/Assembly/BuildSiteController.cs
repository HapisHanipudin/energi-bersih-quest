using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Pengontrol area perakitan interaktif (Build Site) dari sebuah GeneratorRecipe.
/// Mengatur spawn komponen & hologram socket, mini-puzzle, jeda aman saat bencana,
/// uji nyala akhir [E], dan perhitungan skor 1-3 bintang.
/// </summary>
public class BuildSiteController : MonoBehaviour
{
    public static BuildSiteController ActiveSite { get; private set; }
    public static readonly List<BuildSiteController> AllSites = new List<BuildSiteController>();

    [Header("Resep & Target Pembangkit")]
    public GeneratorRecipe recipe;
    public PowerPlantController targetPowerPlant;
    public bool autoCreatePltsIfNoRecipe = true;
    public bool buildSiteOnStart = true;

    [Header("Integrasi Tycoon (Opsional untuk Wiring Koordinator)")]
    public bool registerWithTycoonOnComplete = false;
    public string nextObjectiveOnComplete = "";

    [Header("Jarak Interaksi & Layout")]
    public float componentSpawnRadius = 4.6f;
    public float commissionTestRange = 5.0f;
    [Tooltip("Model komponen opsional sesuai urutan langkah resep.")]
    public GameObject[] componentPrefabOverrides;

    internal TycoonBuyPad buyPadOwner;

    public event Action<BuildSiteController, int, int> OnAssemblyCompleted;

    public int CurrentStepIndex { get; private set; }
    public int ErrorCount { get; private set; }
    public float ElapsedAssemblySeconds { get; private set; }
    public bool IsReadyForCommissionTest { get; private set; }
    public bool IsCompleted { get; private set; }
    public bool IsPausedByDisaster { get; private set; }
    public int LastEarnedStars { get; private set; }
    public int LastFinalOutput { get; private set; }
    internal bool HasPendingPuzzle => pendingPuzzleSocket != null;

    private readonly List<AssemblySocket> sockets = new List<AssemblySocket>();
    private readonly List<AssemblyComponentItem> spawnedItems = new List<AssemblyComponentItem>();
    private TMP_Text siteBannerLabel;
    private GameObject testBeaconLightGo;
    private bool siteBuilt = false;
    private bool assemblyTimerActive = false;
    private bool manualDisasterPause = false;
    private AssemblySocket pendingPuzzleSocket;
    private AudioClip snapClip;
    private AudioClip errorClip;

    void OnEnable()
    {
        if (!AllSites.Contains(this)) AllSites.Add(this);
        if (ActiveSite == null || !ActiveSite.gameObject.activeInHierarchy) ActiveSite = this;
    }

    void OnDisable()
    {
        AllSites.Remove(this);
        if (ActiveSite == this)
        {
            ActiveSite = AllSites.Count > 0 ? AllSites[0] : null;
        }
    }

    void Start()
    {
        ResolveAudioClips();
        if (buildSiteOnStart && !siteBuilt)
        {
            InitializeBuildSite();
        }
    }

    void ResolveAudioClips()
    {
        TycoonBuyPad anyPad = buyPadOwner != null ? buyPadOwner : FindObjectOfType<TycoonBuyPad>(true);
        if (anyPad != null)
        {
            snapClip = anyPad.purchaseClip;
            errorClip = anyPad.denyClip;
        }
    }

    /// <summary>
    /// Membangun seluruh socket hologram dan komponen 3D di sekitar Build Site berdasarkan recipe.
    /// </summary>
    public void InitializeBuildSite()
    {
        if (recipe == null && autoCreatePltsIfNoRecipe)
        {
            recipe = CreatePltsSilikonRecipe();
        }
        if (recipe == null || recipe.steps == null || recipe.steps.Count == 0)
        {
            Debug.LogWarning("[BuildSiteController] GeneratorRecipe kosong, Build Site tidak dapat dibuat.", this);
            return;
        }

        ClearExistingChildren();

        CurrentStepIndex = 0;
        ErrorCount = 0;
        ElapsedAssemblySeconds = 0f;
        IsReadyForCommissionTest = false;
        IsCompleted = false;
        assemblyTimerActive = false;
        pendingPuzzleSocket = null;
        ActiveSite = this;

        // Buat alas landasan Build Site
        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pad.name = "BuildSitePlatform";
        pad.transform.SetParent(transform, false);
        pad.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        pad.transform.localScale = new Vector3(4.2f, 0.05f, 4.2f);
        Renderer padR = pad.GetComponent<Renderer>();
        if (padR != null)
        {
            padR.sharedMaterial = AssemblyVisualBuilder.CreateLitMaterial(new Color(0.16f, 0.22f, 0.28f), 0.2f, 0.4f);
        }

        siteBannerLabel = AssemblyVisualBuilder.CreateFloatingLabel(transform, "BuildSiteBanner", new Vector3(0f, 3.6f, 0f), 3.4f);

        int count = recipe.steps.Count;
        for (int i = 0; i < count; i++)
        {
            AssemblyStepData step = recipe.steps[i];
            GameObject prefabOverride = componentPrefabOverrides != null && i < componentPrefabOverrides.Length
                ? componentPrefabOverrides[i]
                : null;
            if (prefabOverride == null)
                prefabOverride = step.componentPrefab;

            // Socket pada localOffset resep
            GameObject socketGo = new GameObject($"Socket_{i + 1}_{step.componentId}");
            socketGo.transform.SetParent(transform, false);
            socketGo.transform.localPosition = step.localOffset;
            AssemblySocket socket = socketGo.AddComponent<AssemblySocket>();
            socket.Initialize(this, step, prefabOverride);
            sockets.Add(socket);

            // Sebar komponen pickable di sekeliling platform agar mudah diambil pemain
            float angle = count == 1 ? 0f : (i / (count - 1f) - 0.5f) * Mathf.PI * 1.4f;
            Vector3 localSpawn = new Vector3(Mathf.Sin(angle) * componentSpawnRadius, 0.08f, -Mathf.Cos(angle) * componentSpawnRadius);
            Vector3 worldSpawn = transform.TransformPoint(localSpawn);

            GameObject itemGo = new GameObject($"Part_{i + 1}_{step.componentId}");
            itemGo.transform.SetParent(transform, true);
            AssemblyComponentItem item = itemGo.AddComponent<AssemblyComponentItem>();
            item.Initialize(this, step, worldSpawn, prefabOverride);
            spawnedItems.Add(item);
        }

        if (targetPowerPlant != null && targetPowerPlant.gameObject.activeSelf)
        {
            targetPowerPlant.gameObject.SetActive(false);
        }

        siteBuilt = true;
        if (Application.isPlaying) UpdateDisasterPauseState();
        RefreshSiteBanner();
    }

    void ClearExistingChildren()
    {
        sockets.Clear();
        spawnedItems.Clear();
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (targetPowerPlant != null && child == targetPowerPlant.gameObject) continue;
            if (Application.isPlaying)
            {
                child.SetActive(false);
                Destroy(child);
            }
            else DestroyImmediate(child);
        }
    }

    void Update()
    {
        if (!siteBuilt || IsCompleted) return;
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused || FeatureUIManager.IsBlockingGameplay) return;

        UpdateDisasterPauseState();
        if (IsPausedByDisaster) return;

        if (assemblyTimerActive && !EnergyCodexUI.IsOpen && !AssemblyMiniPuzzleUI.IsOpen)
        {
            ElapsedAssemblySeconds += Time.deltaTime;
        }

        // Jadikan BuildSite terdekat sebagai ActiveSite untuk Panduan Rakit Codex
        Transform player = FindPlayerTransform();
        if (player != null && Vector3.Distance(player.position, transform.position) <= 14f)
        {
            ActiveSite = this;
        }

        if (EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen) return;

        if (HasPendingPuzzle)
        {
            if (pendingPuzzleSocket.IsPlayerWithinRange(player) && Input.GetKeyDown(KeyCode.E))
                OpenPendingPuzzle();
            return;
        }

        if (IsReadyForCommissionTest)
        {
            bool nearSite = player != null && Vector3.Distance(player.position, transform.position) <= commissionTestRange;
            RefreshSiteBanner(nearSite);
            if (nearSite && Input.GetKeyDown(KeyCode.E))
            {
                CompleteCommissionTest();
            }
        }
    }

    void UpdateDisasterPauseState()
    {
        bool brokenPlantExists = PowerPlantController.HasAnyBrokenPlant();
        bool eventInProgress = DisasterEventManager.Instance != null
            && DisasterEventManager.Instance.IsDisasterInProgress;

        bool shouldPause = manualDisasterPause || eventInProgress || brokenPlantExists;
        if (shouldPause == IsPausedByDisaster) return;

        IsPausedByDisaster = shouldPause;
        if (IsPausedByDisaster)
        {
            if (HasPendingPuzzle)
                AssemblyMiniPuzzleUI.Instance?.CancelForDisaster();
            RefreshSiteBanner();
            if (TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null)
            {
                TycoonManager.Instance.hudManager.ShowEducationToast(
                    "[!] Perakitan dijeda sementara karena bencana. Progres kamu aman! Perbaiki pembangkit rusak terlebih dahulu.");
            }
        }
        else
        {
            RefreshSiteBanner();
        }
    }

    /// <summary>
    /// Hook publik agar koordinator atau DisasterEventManager dapat menjeda perakitan secara eksplisit.
    /// </summary>
    public void PauseForDisaster()
    {
        if (IsCompleted) return;
        manualDisasterPause = true;
        UpdateDisasterPauseState();
    }

    /// <summary>
    /// Hook publik untuk melanjutkan perakitan setelah bencana berakhir.
    /// </summary>
    public void ResumeFromDisaster()
    {
        manualDisasterPause = false;
        UpdateDisasterPauseState();
    }

    /// <summary>
    /// Dipanggil oleh komponen yang sedang dibawa saat pemain menekan [E].
    /// </summary>
    public void TryInteractWithCarried(AssemblyComponentItem carried)
    {
        if (carried == null || !carried.IsCarried || carried.ownerSite != this
            || IsPausedByDisaster || IsCompleted || HasPendingPuzzle) return;
        Transform player = FindPlayerTransform();
        if (player == null) return;

        // Utamakan socket yang cocok atau langkah aktif, lalu socket terdekat.
        AssemblySocket bestMatch = null;
        AssemblySocket current = null;
        AssemblySocket nearest = null;
        float nearestDist = float.MaxValue;

        for (int i = 0; i < sockets.Count; i++)
        {
            AssemblySocket s = sockets[i];
            if (s == null || s.IsCompleted) continue;
            if (!s.IsPlayerWithinRange(player)) continue;

            float d = Vector3.Distance(player.position, s.transform.position);
            if (s.IsMatch(carried))
            {
                bestMatch = s;
                break;
            }
            if (s.stepIndex == CurrentStepIndex) current = s;
            if (d < nearestDist)
            {
                nearestDist = d;
                nearest = s;
            }
        }

        AssemblySocket target = bestMatch != null ? bestMatch : current;
        if (target == null) target = nearest;
        if (target != null)
        {
            target.TrySnapItem(carried);
        }
    }

    internal AssemblyComponentItem FindNearestPickup(Vector3 playerPosition)
    {
        AssemblyComponentItem nearest = null;
        float nearestDistanceSquared = float.PositiveInfinity;
        foreach (AssemblyComponentItem item in spawnedItems)
        {
            if (item == null || !item.isActiveAndEnabled || item.IsInstalled || item.IsCarried) continue;
            float distanceSquared = (item.transform.position - playerPosition).sqrMagnitude;
            if (distanceSquared <= item.pickupRange * item.pickupRange && distanceSquared < nearestDistanceSquared)
            {
                nearest = item;
                nearestDistanceSquared = distanceSquared;
            }
        }
        return nearest;
    }

    public void HandleSocketSnapped(AssemblySocket socket, AssemblyStepData stepData)
    {
        if (!assemblyTimerActive) assemblyTimerActive = true;
        PlayAssemblyClip(true);

        if (stepData != null && stepData.miniPuzzle != MiniPuzzleType.None)
        {
            pendingPuzzleSocket = socket;
            RefreshSiteBanner();
            OpenPendingPuzzle();
        }
        else
        {
            AdvanceStepAfterPuzzle();
        }
    }

    void OpenPendingPuzzle()
    {
        if (!HasPendingPuzzle || IsPausedByDisaster || HomeScreenManager.IsAtHome || PauseMenu.IsPaused
            || EnergyCodexUI.IsOpen || AssemblyMiniPuzzleUI.IsOpen) return;

        AssemblyStepData step = pendingPuzzleSocket.stepData;
        AssemblyMiniPuzzleUI.EnsureExists().OpenPuzzle(
            step.miniPuzzle,
            step.componentName,
            onSuccess: AdvanceStepAfterPuzzle,
            onError: ReportAssemblyError);
    }

    void AdvanceStepAfterPuzzle()
    {
        pendingPuzzleSocket = null;
        CurrentStepIndex++;
        if (recipe != null && CurrentStepIndex >= recipe.steps.Count)
        {
            IsReadyForCommissionTest = true;
            SpawnCommissionBeacon();
            if (TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null)
            {
                TycoonManager.Instance.hudManager.ShowEducationToast(
                    $"Semua komponen <b>{recipe.displayName}</b> terpasang! Dekati site & tekan <b>[E]</b> untuk <b>Uji Nyala</b>.");
            }
        }
        RefreshSiteBanner();
    }

    void SpawnCommissionBeacon()
    {
        if (testBeaconLightGo != null) return;
        testBeaconLightGo = new GameObject("CommissionReadyLight");
        testBeaconLightGo.transform.SetParent(transform, false);
        testBeaconLightGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        Light l = testBeaconLightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.22f, 1f, 0.55f);
        l.range = 7f;
        l.intensity = 2.6f;
    }

    void CompleteCommissionTest()
    {
        if (IsCompleted || recipe == null) return;

        IsCompleted = true;
        IsReadyForCommissionTest = false;
        assemblyTimerActive = false;

        int stars = CalculateStarRating(ErrorCount, ElapsedAssemblySeconds);
        float factor = recipe.GetStarFactor(stars);
        int finalOutput = Mathf.RoundToInt(recipe.baseOutput * factor);

        LastEarnedStars = stars;
        LastFinalOutput = finalOutput;

        if (testBeaconLightGo != null) Destroy(testBeaconLightGo);

        bool hasUnlockObject = buyPadOwner != null && buyPadOwner.objectToUnlock != null;
        if (!hasUnlockObject)
            ActivateOrSpawnPowerPlant(finalOutput);
        if (buyPadOwner == null)
            PlayAssemblyClip(true);

        if (buyPadOwner == null && registerWithTycoonOnComplete && TycoonManager.Instance != null)
        {
            TycoonManager.Instance.RegisterBuildCompleted(
                recipe.energyType,
                finalOutput,
                recipe.cleanEnergyPercent,
                nextObjectiveOnComplete,
                BuildSummaryMessage(stars, finalOutput));
        }
        else if (buyPadOwner == null && TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null)
        {
            TycoonManager.Instance.hudManager.ShowEducationToast(BuildSummaryMessage(stars, finalOutput));
        }

        ConfettiCelebration confetti = FindObjectOfType<ConfettiCelebration>();
        if (confetti != null)
        {
            confetti.PlayCelebration();
            StartCoroutine(HideTemporaryUiConfettiRoutine(confetti));
        }

        if (PlayerProgressionManager.Instance != null)
        {
            int earnedXP = stars >= 3 ? Mathf.RoundToInt(recipe.assemblyXP * 1.25f) : recipe.assemblyXP;
            PlayerProgressionManager.Instance.AddXP(earnedXP, $"Merakit {recipe.displayName}");
        }

        if (hasUnlockObject)
            ClearExistingChildren();
        else
            RefreshSiteBanner();
        OnAssemblyCompleted?.Invoke(this, stars, finalOutput);
    }

    IEnumerator HideTemporaryUiConfettiRoutine(ConfettiCelebration confetti)
    {
        yield return new WaitForSecondsRealtime(3.5f);
        if (confetti != null && (TycoonManager.Instance == null || !TycoonManager.Instance.IsCompleted))
        {
            confetti.SetUiConfettiVisible(false);
        }
    }

    void ActivateOrSpawnPowerPlant(int finalOutput)
    {
        EnergyType plantEnergyType = buyPadOwner != null ? buyPadOwner.energyType : recipe.energyType;
        if (targetPowerPlant != null)
        {
            targetPowerPlant.gameObject.SetActive(true);
            targetPowerPlant.incomeContribution = finalOutput;
            targetPowerPlant.energyType = plantEnergyType;
            targetPowerPlant.plantDisplayName = recipe.displayName;
            targetPowerPlant.SetupVisualReferences();
            targetPowerPlant.RefreshNameLabel();
            return;
        }

        // Bungkus hasil rakitan menjadi PowerPlantController lengkap dengan child "Visuals"
        GameObject plantRoot = new GameObject($"BuiltPlant_{recipe.recipeId}");
        plantRoot.transform.SetParent(transform, false);
        plantRoot.transform.localPosition = Vector3.zero;

        GameObject visuals = new GameObject("Visuals");
        visuals.transform.SetParent(plantRoot.transform, false);
        for (int i = 0; i < sockets.Count; i++)
        {
            if (sockets[i] != null)
            {
                sockets[i].transform.SetParent(visuals.transform, true);
            }
        }

        PowerPlantController ctrl = plantRoot.AddComponent<PowerPlantController>();
        ctrl.plantDisplayName = recipe.displayName;
        ctrl.energyType = plantEnergyType;
        ctrl.incomeContribution = finalOutput;
        ctrl.canBeDamaged = true;
        ctrl.isCoalPlant = false;
        ctrl.SetupVisualReferences();
        ctrl.RefreshNameLabel();
        targetPowerPlant = ctrl;
    }

    public int CalculateStarRating(int errors, float seconds)
    {
        if (errors == 0 && seconds <= 150f) return 3;
        if (errors <= 1 && seconds <= 110f) return 3;
        if (errors <= 3 && seconds <= 220f) return 2;
        return 1;
    }

    string BuildSummaryMessage(int stars, int finalOutput)
    {
        string starGlyphs = $"{stars}/3 Bintang";
        string statusBadge = recipe.isNonRenewableClean
            ? $"{recipe.GetMaturityLabel()} | Bersih, bukan terbarukan"
            : recipe.GetMaturityLabel();
        return
            $"<b>{recipe.displayName}</b> aktif! <color=#FFD24D>{starGlyphs}</color>\n" +
            $"Output: <b>+{finalOutput} EcoCoin/2dtk</b> ({recipe.GetStarFactor(stars):0.00}x) | {statusBadge} | {ErrorCount} kesalahan | {ElapsedAssemblySeconds:F0} dtk.";
    }

    public void ReportAssemblyError(string reason)
    {
        ErrorCount++;
        PlayAssemblyClip(false);
        if (TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null)
        {
            TycoonManager.Instance.hudManager.ShowEducationToast($"<color=#FF8080>[X] {reason}</color>");
        }
    }

    public void PlayAssemblyClip(bool positive)
    {
        if (TycoonManager.Instance == null) return;
        AudioClip clip = positive ? snapClip : errorClip;
        if (clip != null) TycoonManager.Instance.PlaySfx(clip, 0.85f);
    }

    public string GetCurrentExpectedName()
    {
        if (recipe == null || recipe.steps == null) return "";
        if (CurrentStepIndex < 0 || CurrentStepIndex >= recipe.steps.Count) return "";
        return recipe.steps[CurrentStepIndex].componentName;
    }

    void RefreshSiteBanner(bool playerNearCommission = false)
    {
        if (siteBannerLabel == null || recipe == null) return;

        if (IsCompleted)
        {
            string starsText = $"{LastEarnedStars}/3 Bintang";
            siteBannerLabel.text =
                $"<b><color=#80FFAA>{recipe.displayName} AKTIF</color></b>\n" +
                $"<size=74%><color=#FFD24D>{starsText}</color> | +{LastFinalOutput} EcoCoin/2dtk</size>";
            return;
        }

        if (IsPausedByDisaster)
        {
            siteBannerLabel.text =
                $"<b><color=#FF6B6B>[!] PERAKITAN DIJEDA (BENCANA)</color></b>\n" +
                $"<size=72%>Perbaiki pembangkit rusak untuk lanjut (Langkah {CurrentStepIndex}/{recipe.steps.Count})</size>";
            return;
        }

        if (IsReadyForCommissionTest)
        {
            string prompt = playerNearCommission
                ? "<color=#80FFAA>Tekan [E] UJI NYALA SEKARANG!</color>"
                : "<color=#FFE066>Dekati & Tekan [E] untuk Uji Nyala!</color>";
            siteBannerLabel.text = $"<b>{recipe.displayName} | Siap Komisioning</b>\n<size=75%>{prompt}</size>";
            return;
        }

        if (HasPendingPuzzle)
        {
            siteBannerLabel.text =
                $"<b>{pendingPuzzleSocket.expectedComponentName}</b>\n<size=72%>Dekati komponen dan tekan [E] untuk kalibrasi.</size>";
            return;
        }

        string nextName = GetCurrentExpectedName();
        siteBannerLabel.text =
            $"<b>Rakit: {recipe.displayName}</b> <size=72%><color=#A9BCC4>({CurrentStepIndex}/{recipe.steps.Count})</color></size>\n" +
            $"<size=72%><color=#7CE8FF>Langkah {CurrentStepIndex + 1}: {nextName}</color>  |  <color=#A9BCC4>[Tab/B] Panduan</color></size>";
    }

    static Transform FindPlayerTransform()
    {
        if (TycoonManager.Instance != null && TycoonManager.Instance.playerController != null)
            return TycoonManager.Instance.playerController.transform;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }

    /// <summary>
    /// Factory method bawaan untuk resep PLTS Silikon (7 langkah perakitan interaktif).
    /// </summary>
    public static GeneratorRecipe CreatePltsSilikonRecipe()
    {
        GeneratorRecipe r = ScriptableObject.CreateInstance<GeneratorRecipe>();
        r.name = "Recipe_PLTS_Silikon";
        r.recipeId = "plts_silikon";
        r.displayName = "PLTS Silikon";
        r.zoneIndex = 0;
        r.energyType = EnergyType.Solar;
        r.maturityTier = MaturityTier.Komersial;
        r.isNonRenewableClean = false;
        r.requiredLevel = 1;
        r.coinCost = 100;
        r.researchPointCost = 0;
        r.baseOutput = 20;
        r.cleanEnergyPercent = 15f;
        r.assemblyXP = 75;
        r.star1Factor = 0.8f;
        r.star2Factor = 1.0f;
        r.star3Factor = 1.15f;

        r.steps = new List<AssemblyStepData>
        {
            new AssemblyStepData
            {
                stepIndex = 0,
                componentId = "pondasi",
                componentName = "Pondasi Beton",
                instruction = "Ambil Pondasi Beton [E] dan pasang di titik tengah platform agar struktur PLTS kokoh.",
                educationText = "Pondasi beton bertulang menjaga struktur panel surya tetap stabil terhadap terpaan angin.",
                miniPuzzle = MiniPuzzleType.None,
                localOffset = new Vector3(0f, 0.05f, 0f)
            },
            new AssemblyStepData
            {
                stepIndex = 1,
                componentId = "rangka",
                componentName = "Rangka Penyangga",
                instruction = "Pasang Rangka Penyangga aluminium/baja galvanis di atas pondasi.",
                educationText = "Rangka penyangga anti-korosi menopang modul surya dengan sudut miring ideal selama 25+ tahun.",
                miniPuzzle = MiniPuzzleType.None,
                localOffset = new Vector3(0f, 0.28f, 0f)
            },
            new AssemblyStepData
            {
                stepIndex = 2,
                componentId = "panel_surya",
                componentName = "Panel Surya Silikon",
                instruction = "Pasang Panel Surya Silikon ke rangka lalu atur sudut kemiringan (TiltAngle).",
                educationText = "Sel surya silikon monokristalin komersial menghasilkan efisiensi 22-24% saat diarahkan optimal ke matahari.",
                miniPuzzle = MiniPuzzleType.TiltAngle,
                localOffset = new Vector3(0f, 0.95f, 0f)
            },
            new AssemblyStepData
            {
                stepIndex = 3,
                componentId = "inverter",
                componentName = "Inverter DC-AC",
                instruction = "Pasang Inverter di sisi kiri platform dan sambungkan warna kabel dengan benar (WireColor).",
                educationText = "Inverter mengubah arus searah (DC) dari panel surya menjadi arus bolak-balik (AC) untuk jaringan desa.",
                miniPuzzle = MiniPuzzleType.WireColor,
                localOffset = new Vector3(-1.35f, 0.08f, -0.3f)
            },
            new AssemblyStepData
            {
                stepIndex = 4,
                componentId = "kabel",
                componentName = "Kabel Distribusi",
                instruction = "Pasang Kabel Distribusi tahan UV penghubung panel, inverter, dan baterai.",
                educationText = "Kabel surya berisolasi ganda tahan UV meminimalkan rugi daya (losses) serta mencegah korsleting.",
                miniPuzzle = MiniPuzzleType.None,
                localOffset = new Vector3(-0.65f, 0.08f, -0.75f)
            },
            new AssemblyStepData
            {
                stepIndex = 5,
                componentId = "baterai",
                componentName = "Baterai LFP",
                instruction = "Pasang unit Baterai LFP di sisi kanan untuk menyimpan energi cadangan malam hari.",
                educationText = "Baterai Lithium Iron Phosphate (LFP) menyimpan kelebihan listrik siang hari agar desa tetap terang saat malam.",
                miniPuzzle = MiniPuzzleType.None,
                localOffset = new Vector3(1.35f, 0.08f, -0.3f)
            },
            new AssemblyStepData
            {
                stepIndex = 6,
                componentId = "saklar_uji",
                componentName = "Saklar Uji Nyala",
                instruction = "Pasang Saklar Uji di depan gardu lalu tekan [E] untuk melakukan Uji Nyala!",
                educationText = "Uji komisioning memastikan tegangan, sinkronisasi inverter, dan proteksi aman sebelum menyalurkan daya.",
                miniPuzzle = MiniPuzzleType.None,
                localOffset = new Vector3(0f, 0.08f, -1.45f)
            }
        };

        return r;
    }
}
