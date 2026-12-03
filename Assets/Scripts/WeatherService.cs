using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class OpenMeteoCurrent
{
    public string time;
    public float wind_speed_10m;
    public float shortwave_radiation;
    public float cloud_cover;
}

[System.Serializable]
public class OpenMeteoResponse
{
    public OpenMeteoCurrent current;
}

public class WeatherService : MonoBehaviour
{
    public static WeatherService Instance { get; private set; }

    [Header("Konfigurasi Open-Meteo (Gratis, Tanpa API Key)")]
    public string locationName = "Depok";
    public float latitude = -6.4025f;
    public float longitude = 106.7942f;
    public int timeoutSeconds = 3;

    [Header("Fallback Nilai Default (Saat Offline)")]
    public float defaultWindMs = 3.0f;
    public float defaultRadiationWm2 = 500f;
    public float defaultCloudCover = 40f;

    [Header("Data Aktif (Read-Only di Play Mode)")]
    public float currentWindMs;
    public float currentRadiationWm2;
    public float currentCloudCover;
    public float solarMultiplier = 1f;
    public float windMultiplier = 1f;
    public bool isOnlineData = false;

    private const string PrefHasCache = "Weather_HasCache";
    private const string PrefWind = "Weather_Wind";
    private const string PrefRadiation = "Weather_Radiation";
    private const string PrefCloud = "Weather_Cloud";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        ApplyFallbackValues();
        NotifySystems();
        StartCoroutine(FetchWeatherOnce());
    }

    IEnumerator FetchWeatherOnce()
    {
        string url = string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}&current=wind_speed_10m,shortwave_radiation,cloud_cover&wind_speed_unit=ms&timezone=Asia%2FJakarta",
            latitude, longitude);

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = timeoutSeconds;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    OpenMeteoResponse data = JsonUtility.FromJson<OpenMeteoResponse>(request.downloadHandler.text);
                    if (data != null && data.current != null)
                    {
                        currentWindMs = data.current.wind_speed_10m;
                        currentRadiationWm2 = data.current.shortwave_radiation;
                        currentCloudCover = data.current.cloud_cover;
                        isOnlineData = true;

                        SaveCache();
                        RecalculateMultipliers();
                        NotifySystems();
                        yield break;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("WeatherService parse error, pakai fallback: " + e.Message);
                }
            }
            else
            {
                Debug.LogWarning("WeatherService request gagal/timeout, pakai Mode Offline: " + request.error);
            }
        }

        isOnlineData = false;
        ApplyFallbackValues();
        NotifySystems();
    }

    void ApplyFallbackValues()
    {
        if (PlayerPrefs.GetInt(PrefHasCache, 0) == 1)
        {
            currentWindMs = PlayerPrefs.GetFloat(PrefWind, defaultWindMs);
            currentRadiationWm2 = PlayerPrefs.GetFloat(PrefRadiation, defaultRadiationWm2);
            currentCloudCover = PlayerPrefs.GetFloat(PrefCloud, defaultCloudCover);
        }
        else
        {
            currentWindMs = defaultWindMs;
            currentRadiationWm2 = defaultRadiationWm2;
            currentCloudCover = defaultCloudCover;
        }
        RecalculateMultipliers();
    }

    void SaveCache()
    {
        PlayerPrefs.SetInt(PrefHasCache, 1);
        PlayerPrefs.SetFloat(PrefWind, currentWindMs);
        PlayerPrefs.SetFloat(PrefRadiation, currentRadiationWm2);
        PlayerPrefs.SetFloat(PrefCloud, currentCloudCover);
        PlayerPrefs.Save();
    }

    void RecalculateMultipliers()
    {
        // Radiasi 0..1000 W/m2 & tutupan awan 0..100% -> dibatasi ketat di 0.8x - 1.2x
        float radScore = Mathf.Clamp01(currentRadiationWm2 / 900f);
        float clearSkyScore = 1f - Mathf.Clamp01(currentCloudCover / 100f);
        float solarScore = (radScore * 0.7f) + (clearSkyScore * 0.3f);
        solarMultiplier = Mathf.Lerp(0.8f, 1.2f, solarScore);

        // Kecepatan angin 0..8 m/s -> dibatasi ketat di 0.8x - 1.2x
        float windScore = Mathf.Clamp01(currentWindMs / 8f);
        windMultiplier = Mathf.Lerp(0.8f, 1.2f, windScore);
    }

    void NotifySystems()
    {
        if (TycoonManager.Instance != null)
        {
            TycoonManager.Instance.ApplyWeatherMultipliers(
                solarMultiplier, windMultiplier,
                locationName, currentWindMs, currentRadiationWm2, currentCloudCover, isOnlineData);
        }
    }
}
