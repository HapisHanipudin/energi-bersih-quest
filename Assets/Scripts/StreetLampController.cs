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

    private MaterialPropertyBlock propBlock;
    private bool currentLitState = false;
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

    public void RefreshLampState(bool isNight)
    {
        bool shouldLight = isPowered && isNight;
        if (initialized && shouldLight == currentLitState) return;
        initialized = true;
        currentLitState = shouldLight;

        if (pointLight != null)
        {
            pointLight.color = warmLightColor;
            pointLight.intensity = nightIntensity;
            pointLight.range = lightRange;
            pointLight.enabled = shouldLight;
        }

        if (bulbRenderer != null)
        {
            if (propBlock == null) propBlock = new MaterialPropertyBlock(); // Awake does not run when called from editor tools
            bulbRenderer.GetPropertyBlock(propBlock);
            Color baseCol = shouldLight ? warmLightColor : new Color(0.32f, 0.34f, 0.36f, 0.85f);
            Color emisCol = shouldLight ? warmLightColor * 2.4f : Color.black;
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
