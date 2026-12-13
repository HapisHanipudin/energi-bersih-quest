using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public class Zone5GeothermalSite : MonoBehaviour
{
    private const int ZoneId = 5;

    public GameObject geothermalModel;
    public GeneratorRecipe recipe;

    private BoxCollider trigger;
    private GameObject content;
    private GameObject pad;
    private TMP_Text label;
    private BuildSiteController site;
    private GeneratorRecipe runtimeRecipe;
    private TycoonManager tycoon;
    private ZoneManager zones;

    void Awake()
    {
        trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.enabled = false;
        trigger.size = new Vector3(3f, 1.2f, 3f);
    }

    void Start()
    {
        tycoon = TycoonManager.Instance;
        zones = ZoneManager.Instance;
        if (tycoon != null) tycoon.OnStateChanged += RefreshLabel;
        if (zones != null) zones.OnZoneUnlocked += RefreshLabel;
        GameSettings.DemoModeChanged += RefreshMode;
        RefreshMode();
    }

    void OnDestroy()
    {
        GameSettings.DemoModeChanged -= RefreshMode;
        if (tycoon != null) tycoon.OnStateChanged -= RefreshLabel;
        if (zones != null) zones.OnZoneUnlocked -= RefreshLabel;
        if (site != null) site.OnAssemblyCompleted -= OnCommissioned;
        if (runtimeRecipe != null) Destroy(runtimeRecipe);
    }

    void RefreshMode()
    {
        if (StageZoneSpawnController.SuppressLegacyStandaloneSites)
        {
            if (content != null) content.SetActive(false);
            if (trigger != null) trigger.enabled = false;
            return;
        }
        bool fullMode = !GameSettings.DemoMode;
        if (fullMode && content == null) CreatePad();
        if (content != null) content.SetActive(fullMode);
        trigger.enabled = fullMode && site == null;
        RefreshLabel();
    }

    void CreatePad()
    {
        if (recipe == null)
        {
            runtimeRecipe = CommercialRecipesFactory.CreatePltpKonvensionalRecipe();
            recipe = runtimeRecipe;
        }

        content = new GameObject("Tapak Kawah Vulkanik");
        content.transform.SetParent(transform, false);
        Vector3 position = transform.position;
        if (Terrain.activeTerrains != null && Terrain.activeTerrains.Length > 0)
        {
            position.y = StageZoneSpawnController.SampleTerrainHeight(position, position.y);
            content.transform.position = position;
        }
        trigger.center = transform.InverseTransformPoint(position) + Vector3.up * .6f;

        pad = new GameObject("Pad PLTP");
        pad.transform.SetParent(content.transform, false);
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.transform.SetParent(pad.transform, false);
        disc.transform.localPosition = Vector3.up * .1f;
        disc.transform.localScale = new Vector3(3f, .1f, 3f);
        disc.GetComponent<Collider>().enabled = false;
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_Color", new Color(.83f, .43f, .15f));
        disc.GetComponent<Renderer>().SetPropertyBlock(tint);
        label = AssemblyVisualBuilder.CreateFloatingLabel(pad.transform, "Harga PLTP", Vector3.up * 2.1f);
    }

    void RefreshLabel()
    {
        if (label == null || site != null || GameSettings.DemoMode) return;
        string status;
        if (zones == null || !zones.IsUnlocked(ZoneId)) status = "[!] Zona 5 terkunci";
        else if (tycoon == null || tycoon.ecoCoins < recipe.coinCost) status = "[!] Kumpulkan EcoCoin";
        else status = "[OK] Injak untuk mulai merakit";
        label.text = $"<b>{recipe.displayName}</b>\n{recipe.coinCost} EcoCoin\n<size=75%>{status}</size>";
    }

    void OnTriggerEnter(Collider other)
    {
        if (GameSettings.DemoMode || site != null || !other.CompareTag("Player") || tycoon == null) return;
        if (HomeScreenManager.IsAtHome || PauseMenu.IsPaused) return;
        if (zones == null || !zones.IsUnlocked(ZoneId))
        {
            tycoon.hudManager?.ShowEducationToast("Buka Zona 5 (Kawah Vulkanik) sebelum merakit PLTP.");
            return;
        }
        if (geothermalModel == null)
        {
            Debug.LogError("Model GeothermalPlant belum dipasang pada tapak Zona 5.", this);
            return;
        }
        int effectiveCost = TechTreeManager.Instance != null
            ? TechTreeManager.Instance.GetDiscountedCoinCost("pltp_konvensional", recipe.coinCost)
            : recipe.coinCost;
        if (!tycoon.TrySpendCoins(effectiveCost))
        {
            tycoon.hudManager?.ShowEducationToast($"Kurang {effectiveCost - tycoon.ecoCoins} EcoCoin untuk merakit PLTP.");
            return;
        }

        trigger.enabled = false;
        pad.SetActive(false);

        var plant = new GameObject(recipe.displayName);
        plant.SetActive(false);
        plant.transform.SetParent(content.transform, false);
        var visuals = new GameObject("Visuals");
        visuals.transform.SetParent(plant.transform, false);
        Instantiate(geothermalModel, visuals.transform, false);
        var controller = plant.AddComponent<PowerPlantController>();
        controller.plantDisplayName = recipe.displayName;
        controller.energyType = EnergyType.Geothermal;

        var build = new GameObject("Perakitan PLTP");
        build.transform.SetParent(content.transform, false);
        site = build.AddComponent<BuildSiteController>();
        site.recipe = recipe;
        site.targetPowerPlant = controller;
        site.autoCreatePltsIfNoRecipe = false;
        site.registerWithTycoonOnComplete = true;
        site.OnAssemblyCompleted += OnCommissioned;
    }

    void OnCommissioned(BuildSiteController completed, int stars, int output)
    {
        // Biarkan efek komisioning selesai setelah model rakitan disembunyikan.
        foreach (Transform child in completed.transform)
            child.gameObject.SetActive(false);
    }
}
