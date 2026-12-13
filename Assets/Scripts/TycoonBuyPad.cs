using UnityEngine;
using TMPro;

public class TycoonBuyPad : MonoBehaviour
{
    [Header("Detail Bangunan")]
    public string buildTitle = "Panel Surya #1";
    public EnergyType energyType = EnergyType.Solar;
    public int cost = 100;
    public int incomeBonus = 20;
    public float cleanEnergyBonus = 20f;

    [Header("Pesan Edukasi & Misi Berikutnya")]
    [TextArea(2, 3)]
    public string educationFact = "Panel Surya mengubah cahaya matahari menjadi listrik bersih tanpa emisi karbon.";
    public string nextObjectiveHint = "Kumpulkan EcoCoin di Collector lalu bangun Turbin Angin di bukit!";

    [Header("Objek yang Diaktifkan / Dimatikan")]
    public GameObject objectToUnlock;
    public GameObject[] nextPadsToReveal;
    public Light[] villageLightsToTurnOn;
    public ParticleSystem[] smokeToDisable;

    [Header("Perakitan")]
    public GeneratorRecipe assemblyRecipe;
    public bool useAssemblyOutsideDemo = true;
    public Transform buildSiteAnchor;
    [Tooltip("ID node Skill Tree [T] yang wajib dibuka sebelum pad ini dapat dibeli di Mode Penuh.")]
    public string requiredTechNodeId = "";
    [Tooltip("Model komponen opsional sesuai urutan langkah resep.")]
    public GameObject[] componentPrefabOverrides;

    [Header("Visual Tombol Bulat & Cahaya Hijau")]
    public Renderer padRenderer;                  // Fallback renderer tunggal
    public Renderer[] buttonRenderers;            // Semua renderer dari Buttons_Cyrcle_1
    public Renderer buttonCapRenderer;            // Bagian tengah tombol yang menyala hijau
    public Transform buttonCapTransform;          // Untuk animasi tekan/denyut halus
    public Material affordableGreenMaterial;      // Material tekstur hijau (Button_Cyrcle_1_Base_Green)
    public Material lockedRedMaterial;            // Material tekstur merah (Button_Cyrcle_1_Base_Red)
    public Light padGlowLight;                    // Point Light hijau bercahaya saat bisa ditekan
    public TMP_Text padLabel;
    public Color affordableColor = new Color(0.18f, 0.92f, 0.45f);
    public Color lockedColor = new Color(0.9f, 0.28f, 0.24f);
    public AudioClip purchaseClip;
    public AudioClip denyClip;

    public bool IsPurchased => isPurchased;
    public int? CompletedOutput { get; private set; }

    public int EffectiveCost
    {
        get
        {
            if (GameSettings.DemoMode || GameProgressManager.Instance == null) return cost;
            float mult = GameProgressManager.Instance.GetCostMultiplierForRun();
            int scaled = Mathf.Max(10, Mathf.RoundToInt((cost * mult) / 5f) * 5);
            if (TechTreeManager.Instance != null)
            {
                string nodeId = !string.IsNullOrEmpty(requiredTechNodeId) ? requiredTechNodeId : GetTechNodeIdForType(energyType);
                if (!string.IsNullOrEmpty(nodeId))
                    scaled = Mathf.Max(10, TechTreeManager.Instance.GetDiscountedCoinCost(nodeId, scaled));
            }
            return scaled;
        }
    }

    bool IsLockedByTechTree()
    {
        if (GameSettings.DemoMode || string.IsNullOrEmpty(requiredTechNodeId)) return false;
        TechTreeManager ttm = TechTreeManager.EnsureExists();
        return ttm != null && !ttm.IsUnlocked(requiredTechNodeId);
    }

    static string GetTechNodeIdForType(EnergyType type)
    {
        switch (type)
        {
            case EnergyType.Solar: return "plts_silikon";
            case EnergyType.Wind: return "pltb_angin";
            case EnergyType.Hydro: return "pltmh_mikrohidro";
            case EnergyType.Geothermal: return "pltp_konvensional";
            case EnergyType.Airborne: return "awe_skykite";
            case EnergyType.Wave: return "gelombang_laut";
            case EnergyType.Osmotic: return "osmotik";
            case EnergyType.Ocean: return "otec";
            case EnergyType.Future: return "fusi_smr";
            default: return null;
        }
    }

    private bool isPurchased = false;
    private bool isSubscribed = false;
    private bool canCurrentlyAfford = false;
    private float lastDenyTime = -2f;
    private MaterialPropertyBlock propBlock;
    private Vector3 capBaseLocalPos;
    private bool capPosCached = false;
    private bool UsesAssembly => !GameSettings.DemoMode && useAssemblyOutsideDemo;

    void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        AutoBindButtonParts();
    }

    void AutoBindButtonParts()
    {
        if (buttonRenderers == null || buttonRenderers.Length == 0)
        {
            Transform modelRoot = transform.Find("RoundButtonModel");
            if (modelRoot != null)
            {
                buttonRenderers = modelRoot.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in buttonRenderers)
                {
                    if (r.name.Contains("Button_Cyrcle_1_Button") || r.name.EndsWith("_Button"))
                    {
                        buttonCapRenderer = r;
                        buttonCapTransform = r.transform;
                    }
                }
            }
        }

        if (buttonCapTransform != null && !capPosCached)
        {
            capBaseLocalPos = buttonCapTransform.localPosition;
            capPosCached = true;
        }

        if (padGlowLight == null)
        {
            Transform lt = transform.Find("PadGlowLight");
            if (lt != null)
            {
                padGlowLight = lt.GetComponent<Light>();
            }
            else
            {
                GameObject lgo = new GameObject("PadGlowLight");
                lgo.transform.SetParent(transform, false);
                lgo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                padGlowLight = lgo.AddComponent<Light>();
                padGlowLight.type = LightType.Point;
                padGlowLight.color = new Color(0.18f, 1f, 0.48f);
                padGlowLight.range = 5.5f;
                padGlowLight.intensity = 2.2f;
                padGlowLight.shadows = LightShadows.None;
                padGlowLight.enabled = false;
            }
        }
    }

    void OnEnable()
    {
        GameSettings.DemoModeChanged += UpdatePadVisual;
        GamepadInput.InputModeChanged += OnInputModeChanged;
        AutoBindButtonParts();
        SubscribeToManager();
        GameSettings.OnSettingsChanged += UpdatePadVisual;
        UpdatePadVisual();
    }

    void OnInputModeChanged(bool _) => UpdatePadVisual();

    void Start()
    {
        AutoBindButtonParts();
        SubscribeToManager();

        if (!isPurchased && objectToUnlock != null)
            objectToUnlock.SetActive(false);

        UpdatePadVisual();
    }

    void Update()
    {
        if (isPurchased) return;

        // Efek cahaya hijau berdenyut terang saat uang sudah mencukupi & tombol siap diinjak!
        if (canCurrentlyAfford)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.2f);
            Color glowEmission = new Color(0.16f, 1.0f, 0.46f) * Mathf.Lerp(1.05f, 2.35f, pulse);

            if (buttonRenderers != null && buttonRenderers.Length > 0)
            {
                for (int i = 0; i < buttonRenderers.Length; i++)
                {
                    Renderer r = buttonRenderers[i];
                    if (r == null) continue;
                    bool isCap = (buttonCapRenderer == null) || (r == buttonCapRenderer);
                    r.GetPropertyBlock(propBlock);
                    propBlock.SetColor("_Color", Color.white);
                    propBlock.SetColor("_EmissionColor", isCap ? glowEmission : glowEmission * 0.45f);
                    r.SetPropertyBlock(propBlock);
                }
            }
            else if (padRenderer != null)
            {
                padRenderer.GetPropertyBlock(propBlock);
                propBlock.SetColor("_Color", affordableColor);
                propBlock.SetColor("_EmissionColor", glowEmission);
                padRenderer.SetPropertyBlock(propBlock);
            }

            if (padGlowLight != null)
            {
                if (!padGlowLight.enabled) padGlowLight.enabled = true;
                padGlowLight.color = new Color(0.2f, 1f, 0.48f);
                padGlowLight.intensity = Mathf.Lerp(1.6f, 2.9f, pulse);
            }

            if (buttonCapTransform != null && capPosCached)
            {
                buttonCapTransform.localPosition = capBaseLocalPos + Vector3.up * (Mathf.Sin(Time.time * 4.2f) * 0.015f);
            }
        }
    }

    void OnDisable()
    {
        GameSettings.DemoModeChanged -= UpdatePadVisual;
        GamepadInput.InputModeChanged -= OnInputModeChanged;
        GameSettings.OnSettingsChanged -= UpdatePadVisual;
        if (TechTreeManager.Instance != null)
            TechTreeManager.Instance.OnTechTreeChanged -= UpdatePadVisual;
        if (isSubscribed && TycoonManager.Instance != null)
        {
            TycoonManager.Instance.OnStateChanged -= UpdatePadVisual;
        }
        isSubscribed = false;
    }

    void SubscribeToManager()
    {
        if (TechTreeManager.Instance != null)
        {
            TechTreeManager.Instance.OnTechTreeChanged -= UpdatePadVisual;
            TechTreeManager.Instance.OnTechTreeChanged += UpdatePadVisual;
        }
        if (isSubscribed || TycoonManager.Instance == null) return;
        TycoonManager.Instance.OnStateChanged += UpdatePadVisual;
        isSubscribed = true;
    }

    public void UpdatePadVisual()
    {
        if (isPurchased || TycoonManager.Instance == null) return;
        int effCost = EffectiveCost;
        bool techLocked = IsLockedByTechTree();
        canCurrentlyAfford = !techLocked && TycoonManager.Instance.ecoCoins >= effCost;

        if (buttonRenderers != null && buttonRenderers.Length > 0)
        {
            Material targetMat = canCurrentlyAfford ? affordableGreenMaterial : lockedRedMaterial;
            for (int i = 0; i < buttonRenderers.Length; i++)
            {
                Renderer r = buttonRenderers[i];
                if (r == null) continue;
                if (targetMat != null)
                {
                    targetMat.EnableKeyword("_EMISSION");
                    r.sharedMaterial = targetMat;
                }
                r.GetPropertyBlock(propBlock);
                if (canCurrentlyAfford)
                {
                    propBlock.SetColor("_Color", targetMat != null ? Color.white : affordableColor);
                    propBlock.SetColor("_EmissionColor", new Color(0.16f, 1.0f, 0.46f) * 1.6f);
                }
                else
                {
                    propBlock.SetColor("_Color", targetMat != null ? new Color(0.88f, 0.88f, 0.88f) : lockedColor);
                    propBlock.SetColor("_EmissionColor", Color.black);
                }
                r.SetPropertyBlock(propBlock);
            }
        }
        else if (padRenderer != null)
        {
            if (padRenderer.sharedMaterial != null)
                padRenderer.sharedMaterial.EnableKeyword("_EMISSION");
            padRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", canCurrentlyAfford ? affordableColor : lockedColor);
            propBlock.SetColor("_EmissionColor", canCurrentlyAfford ? affordableColor * 1.5f : Color.black);
            padRenderer.SetPropertyBlock(propBlock);
        }

        if (padGlowLight != null)
        {
            padGlowLight.enabled = canCurrentlyAfford;
        }

        if (!canCurrentlyAfford && buttonCapTransform != null && capPosCached)
        {
            buttonCapTransform.localPosition = capBaseLocalPos;
        }

        if (padLabel != null)
        {
            var idCulture = System.Globalization.CultureInfo.GetCultureInfo("id-ID");
            string costFmt = effCost.ToString("N0", idCulture);
            string incomeFmt = incomeBonus.ToString("N0", idCulture);
            if (techLocked)
            {
                padLabel.text =
                    $"<b>{buildTitle}</b>\n" +
                    $"<color=#FF9966>Buka di Skill Tree {GamepadInput.KeyTech}</color>\n" +
                    $"<size=68%>Biaya: {costFmt} EcoCoin</size>";
            }
            else
            {
                string statusHex = canCurrentlyAfford ? "#66FF99" : "#FF9999";
                string actionHint = canCurrentlyAfford ? "<color=#80FFAA>SIAP DITEKAN</color>\n" : "";
                string assemblyTag = UsesAssembly ? " <size=65%><color=#A9BCC4>· Rakit</color></size>" : "";
                string cbTag = GameSettings.ColorblindMode && !canCurrentlyAfford ? " · Kurang" : "";
                padLabel.text =
                    $"<b>{buildTitle}</b>{assemblyTag}\n" +
                    actionHint +
                    $"<color={statusHex}>{costFmt} EcoCoin{cbTag}</color>\n" +
                    $"<size=65%>+{incomeFmt} Coin/2dtk · +{Mathf.RoundToInt(cleanEnergyBonus)}% Bersih</size>";
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isPurchased || !other.CompareTag("Player")) return;
        if (HomeScreenManager.IsAtHome || FeatureUIManager.IsBlockingGameplay) return;
        if (TycoonManager.Instance == null) return;

        if (IsLockedByTechTree())
        {
            if (Time.time - lastDenyTime > 1.2f)
            {
                lastDenyTime = Time.time;
                TycoonManager.Instance.PlaySfx(denyClip);
                TycoonManager.Instance.hudManager?.ShowEducationToast(
                    $"Buka <b>{buildTitle}</b> di Skill Tree {GamepadInput.KeyTech} dahulu.");
            }
            return;
        }

        int effCost = EffectiveCost;
        if (TycoonManager.Instance.TrySpendCoins(effCost))
        {
            CompletePurchase();
        }
        else if (Time.time - lastDenyTime > 1.2f)
        {
            lastDenyTime = Time.time;
            TycoonManager.Instance.PlaySfx(denyClip);
            if (TycoonManager.Instance.hudManager != null)
            {
                int kurang = effCost - TycoonManager.Instance.ecoCoins;
                TycoonManager.Instance.hudManager.ShowEducationToast(
                    $"EcoCoin belum cukup! Kurang {kurang} EcoCoin. Injak Collector atau ambil Energy Orb.");
            }
        }
    }

    public void RestorePurchasedSilently(bool assemblyPending, int finalOutput)
    {
        if (isPurchased) return;
        isPurchased = true;
        if (assemblyPending)
        {
            StartAssembly(showToast: false);
            return;
        }

        CompletedOutput = finalOutput;
        ApplyWorldUnlocks(finalOutput, finalOutput != incomeBonus);
        gameObject.SetActive(false);
    }

    void CompletePurchase()
    {
        isPurchased = true;
        if (UsesAssembly)
        {
            StartAssembly();
            return;
        }

        CompleteBuild(incomeBonus, applyAssemblyOutput: false);
    }

    void StartAssembly(bool showToast = true)
    {
        GeneratorRecipe recipe = assemblyRecipe != null ? assemblyRecipe : CreateFallbackRecipeForPad();
        if (recipe.steps == null || recipe.steps.Count == 0)
            recipe = CreateFallbackRecipeForPad();

        Transform anchor = buildSiteAnchor;
        if (anchor == null)
            anchor = objectToUnlock != null ? objectToUnlock.transform : transform;

        GameObject siteObject = new GameObject($"BuildSite_{recipe.recipeId}");
        siteObject.transform.SetPositionAndRotation(anchor.position, Quaternion.Euler(0f, anchor.eulerAngles.y, 0f));
        BuildSiteController site = siteObject.AddComponent<BuildSiteController>();
        site.recipe = recipe;
        site.registerWithTycoonOnComplete = false;
        site.buyPadOwner = this;
        site.componentPrefabOverrides = componentPrefabOverrides;
        site.OnAssemblyCompleted += HandleAssemblyCompleted;
        site.InitializeBuildSite();

        gameObject.SetActive(false);
        if (showToast)
            TycoonManager.Instance.hudManager?.ShowEducationToast(
                $"Rakit {buildTitle}: {GamepadInput.KeyInteract} ambil/pasang · {GamepadInput.KeyCodex} panduan.");
    }

    GeneratorRecipe CreateFallbackRecipeForPad()
    {
        GeneratorRecipe commercial = CommercialRecipesFactory.GetRecipeForEnergyType(energyType);
        if (commercial != null)
            return commercial;

        GeneratorRecipe recipe = ScriptableObject.CreateInstance<GeneratorRecipe>();
        recipe.recipeId = name;
        recipe.displayName = buildTitle;
        recipe.energyType = energyType;
        recipe.coinCost = cost;
        recipe.baseOutput = incomeBonus;
        recipe.cleanEnergyPercent = cleanEnergyBonus;
        recipe.steps.Add(new AssemblyStepData
        {
            componentId = "modul_kontrol",
            componentName = "Modul Kontrol",
            instruction = "Ambil Modul Kontrol [E], pasang di platform, lalu tekan [E] untuk Uji Nyala.",
            localOffset = new Vector3(0f, 0.09f, 0f)
        });
        return recipe;
    }

    void HandleAssemblyCompleted(BuildSiteController site, int stars, int finalOutput)
    {
        site.OnAssemblyCompleted -= HandleAssemblyCompleted;
        CompleteBuild(finalOutput, applyAssemblyOutput: true);
        TycoonManager.Instance.hudManager?.ShowAssemblyResult(stars, finalOutput);
    }

    void CompleteBuild(int finalOutput, bool applyAssemblyOutput)
    {
        CompletedOutput = finalOutput;
        ApplyWorldUnlocks(finalOutput, applyAssemblyOutput);
        TycoonManager.Instance.PlaySfx(purchaseClip);
        TycoonManager.Instance.RegisterBuildCompleted(energyType, finalOutput, cleanEnergyBonus, nextObjectiveHint, educationFact);
        gameObject.SetActive(false);
    }

    void ApplyWorldUnlocks(int finalOutput, bool applyAssemblyOutput)
    {
        if (objectToUnlock != null)
        {
            objectToUnlock.SetActive(true);
            PowerPlantController plant = PowerPlantController.ConfigureStructure(objectToUnlock);
            if (applyAssemblyOutput)
            {
                plant.energyType = energyType;
                plant.incomeContribution = finalOutput;
                plant.RefreshNameLabel();
            }
        }

        if (nextPadsToReveal != null)
        {
            foreach (GameObject pad in nextPadsToReveal)
            {
                if (pad != null) pad.SetActive(true);
            }
        }

        // Lampu jalan desa diatur mengikuti siklus malam/pagi (menyala saat malam, mati saat pagi/siang)
        if (villageLightsToTurnOn != null)
        {
            bool nightNow = StreetLampController.IsCurrentlyNight();
            foreach (Light l in villageLightsToTurnOn)
            {
                if (l == null) continue;
                StreetLampController lampCtrl = l.GetComponentInParent<StreetLampController>();
                if (lampCtrl != null)
                    lampCtrl.SetPowered(true);
                else
                    l.enabled = nightNow;
            }
        }

        if (smokeToDisable != null)
        {
            foreach (ParticleSystem ps in smokeToDisable)
            {
                if (ps != null) ps.Stop();
            }
        }
    }
}
