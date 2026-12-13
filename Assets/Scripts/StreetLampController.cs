using System.Collections.Generic;
using UnityEngine;

public class StreetLampController : MonoBehaviour
{
    public static readonly List<StreetLampController> AllLamps = new List<StreetLampController>();

    [Header("Komponen Lampu Jalan")]
    public Light pointLight;
    public Renderer bulbRenderer;
    public Color warmLightColor = new Color(1f, 0.88f, 0.58f);
    public float nightIntensity = 2.6f;
    public float lightRange = 15f;
    public bool isPowered = true;
    public bool isIslandProgressiveLamp = false;
    [Range(0f, 1f)] public float brightnessRatio = 1f;

    private MaterialPropertyBlock propBlock;
    private bool currentLitState = false;
    private float currentAppliedRatio = -1f;
    private bool initialized = false;

    void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        if (pointLight == null)
            pointLight = GetComponentInChildren<Light>(true);

        if (bulbRenderer == null)
        {
            Transform bulb = transform.Find("LampBulbGlow");
            if (bulb == null) bulb = transform.Find("Bulb");
            if (bulb != null) bulbRenderer = bulb.GetComponent<Renderer>();
        }
    }

    void OnEnable()
    {
        if (!AllLamps.Contains(this))
            AllLamps.Add(this);
        RefreshLampState(IsCurrentlyNight());
    }

    void OnDisable()
    {
        AllLamps.Remove(this);
    }

    public void SetPowered(bool powered)
    {
        isPowered = powered;
        RefreshLampState(IsCurrentlyNight());
    }

    public void SetBrightnessRatio(float ratio, bool isNight)
    {
        brightnessRatio = Mathf.Clamp01(ratio);
        RefreshLampState(isNight);
    }

    public void RefreshLampState(bool isNight)
    {
        float ratio = isIslandProgressiveLamp ? Mathf.Clamp01(brightnessRatio) : (isPowered ? 1f : 0f);
        bool shouldLight = isPowered && isNight && ratio > 0.01f;
        if (initialized && shouldLight == currentLitState && Mathf.Abs(ratio - currentAppliedRatio) < 0.002f) return;
        initialized = true;
        currentLitState = shouldLight;
        currentAppliedRatio = ratio;

        if (pointLight != null)
        {
            pointLight.color = warmLightColor;
            pointLight.intensity = nightIntensity * ratio;
            pointLight.range = Mathf.Lerp(5f, lightRange, ratio);
            pointLight.enabled = shouldLight;
        }

        if (bulbRenderer != null)
        {
            if (propBlock == null) propBlock = new MaterialPropertyBlock(); // Awake does not run when called from editor tools
            bulbRenderer.GetPropertyBlock(propBlock);
            Color darkBulb = new Color(0.24f, 0.26f, 0.28f, 0.85f);
            float visualFactor = shouldLight ? ratio : (isIslandProgressiveLamp ? ratio * 0.45f : 0f);
            Color baseCol = Color.Lerp(darkBulb, warmLightColor, visualFactor);
            Color emisCol = visualFactor > 0.01f ? warmLightColor * (shouldLight ? 2.4f * ratio : 0.8f * ratio) : Color.black;
            propBlock.SetColor("_Color", baseCol);
            propBlock.SetColor("_EmissionColor", emisCol);
            bulbRenderer.SetPropertyBlock(propBlock);
        }
    }

    public static bool IsCurrentlyNight()
    {
        if (WeatherService.Instance != null)
            return WeatherService.Instance.IsNightTime;

        System.DateTime now = System.DateTime.Now;
        float hour = now.Hour + now.Minute / 60f;
        return hour >= 17.5f || hour < 5.75f;
    }

    public static void RefreshAllLamps(bool isNight)
    {
        for (int i = AllLamps.Count - 1; i >= 0; i--)
        {
            if (AllLamps[i] != null)
                AllLamps[i].RefreshLampState(isNight);
        }
    }
}
