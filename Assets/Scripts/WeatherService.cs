using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class OpenMeteoCurrent
{
    public string time;
    public int interval;
    public float temperature_2m = 28f;
    public int weather_code = 1;
    public int is_day = 1;
    public float precipitation = 0f;
    public float rain = 0f;
    public float wind_speed_10m = 3f;
    public float shortwave_radiation = 400f;
    public float cloud_cover = 35f;
}

[Serializable]
public class OpenMeteoResponse
{
    public OpenMeteoCurrent current;
}

[Serializable]
public class IpWhoResponse
{
    public bool success = true;
    public string city;
    public string region;
    public string country;
    public float latitude;
    public float longitude;
}

[Serializable]
public class IpApiCoResponse
{
    public string city;
    public string region;
    public string country_name;
    public float latitude;
    public float longitude;
}

[Serializable]
public class IpApiComResponse
{
    public string status;
    public string city;
    public string regionName;
    public string country;
    public float lat;
    public float lon;
}

public class WeatherService : MonoBehaviour
{
    public static WeatherService Instance { get; private set; }

    [Header("Lokasi & Cuaca Live (Jakarta + Open-Meteo)")]
    public bool autoDetectUserLocation = false;
    public string locationName = "Jakarta";
    public float latitude = -6.2088f;
    public float longitude = 106.8456f;
    public int timeoutSeconds = 5;
    public float refreshIntervalSeconds = 180f;

    [Header("Waktu Live (Realtime Clock)")]
    public bool useLiveSystemClock = true;
    [Range(0f, 24f)] public float debugHourOverride = 12f;

    [Header("Fallback Nilai Default (Saat Offline)")]
    public float defaultWindMs = 3.2f;
    public float defaultRadiationWm2 = 450f;
    public float defaultCloudCover = 38f;
    public float defaultTemperatureC = 28f;

    [Header("Data Aktif (Read-Only di Play Mode)")]
    public float currentWindMs;
    public float currentRadiationWm2;
    public float currentCloudCover;
    public float currentTemperatureC = 28f;
    public int currentWeatherCode = 1;
    public float currentPrecipitationMm = 0f;
    public string weatherConditionLabel = "Cerah Berawan";
    public float solarMultiplier = 1f;
    public float windMultiplier = 1f;
    [Range(0.8f, 1.2f)] public float rainMultiplier = 1f;
    public bool isOnlineData = false;
    public bool isLocationDetected = false;

    public float CurrentHourFloat
    {
        get
        {
            if (!useLiveSystemClock) return debugHourOverride;
            DateTime now = DateTime.Now;
            return now.Hour + (now.Minute / 60f) + (now.Second / 3600f);
        }
    }

    // Malam mulai pukul 17:30 hingga 05:45 pagi
    public bool IsNightTime
    {
        get
        {
            float h = CurrentHourFloat;
            return h >= 17.5f || h < 5.75f;
        }
    }

    public string TimePeriodLabel
    {
        get
        {
            float h = CurrentHourFloat;
            if (h >= 5.5f && h < 10.5f) return "Pagi";
            if (h >= 10.5f && h < 15.25f) return "Siang";
            if (h >= 15.25f && h < 17.75f) return "Sore";
            return "Malam";
        }
    }

    private const string PrefHasCache = "Weather_HasCache";
    private const string PrefWind = "Weather_Wind";
    private const string PrefRadiation = "Weather_Radiation";
    private const string PrefCloud = "Weather_Cloud";
    private const string PrefTemp = "Weather_Temp";
    private const string PrefCode = "Weather_Code";
    private const string PrefRainMultiplier = "Weather_RainMultiplier";
    private const string PrefCity = "Weather_City";
    private const string PrefLat = "Weather_Lat";
    private const string PrefLon = "Weather_Lon";

    private ParticleSystem rainParticles;
    private float hudClockTimer = 0f;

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
        // Kunci lokasi ke Jakarta agar tidak meleset ke Bekasi/Pamulang akibat gateway IP ISP
        autoDetectUserLocation = false;
        locationName = "Jakarta";
        latitude = -6.2088f;
        longitude = 106.8456f;
        isLocationDetected = true;
        ApplyFallbackValues();
        NotifySystems();
        StartCoroutine(LiveLocationAndWeatherLoop());
    }

    void Update()
    {
        // Update tampilan jam live setiap 1 detik & posisi efek hujan mengikuti kamera
        hudClockTimer += Time.unscaledDeltaTime;
        if (hudClockTimer >= 1f)
        {
            hudClockTimer = 0f;
            NotifySystems();
        }

        if (rainParticles != null && rainParticles.gameObject.activeSelf && Camera.main != null)
        {
            Vector3 camPos = Camera.main.transform.position;
            rainParticles.transform.position = new Vector3(camPos.x, camPos.y + 14f, camPos.z);
        }
    }

    void LoadCachedLocationIfAny()
    {
        if (PlayerPrefs.HasKey(PrefCity))
        {
            string cachedCity = PlayerPrefs.GetString(PrefCity, "");
            if (!string.IsNullOrEmpty(cachedCity))
            {
                locationName = cachedCity;
                latitude = PlayerPrefs.GetFloat(PrefLat, latitude);
                longitude = PlayerPrefs.GetFloat(PrefLon, longitude);
            }
        }
        else if (string.IsNullOrEmpty(locationName) || locationName == "Depok")
        {
            locationName = "Lokasi Pengguna";
        }
    }

    IEnumerator LiveLocationAndWeatherLoop()
    {
        if (autoDetectUserLocation)
        {
            yield return StartCoroutine(DetectUserLocationRoutine());
        }

        while (true)
        {
            yield return StartCoroutine(FetchWeatherOnce());
            yield return new WaitForSecondsRealtime(Mathf.Max(60f, refreshIntervalSeconds));
        }
    }

    IEnumerator DetectUserLocationRoutine()
    {
        // 1. Coba GPS / LocationService perangkat jika diizinkan & tersedia
        if (Input.location.isEnabledByUser)
        {
            Input.location.Start(500f, 500f);
            float wait = 0f;
            while (Input.location.status == LocationServiceStatus.Initializing && wait < 3f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            if (Input.location.status == LocationServiceStatus.Running)
            {
                latitude = Input.location.lastData.latitude;
                longitude = Input.location.lastData.longitude;
                isLocationDetected = true;
            }
            Input.location.Stop();
        }

        // 2. Deteksi Kota & Koordinat Pengguna via IP Geolocation API (tanpa API key, bekerja di PC/Laptop/Mobile)
        // Provider 1: ipwho.is (HTTPS)
        using (UnityWebRequest req = UnityWebRequest.Get("https://ipwho.is/"))
        {
            req.timeout = timeoutSeconds;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    IpWhoResponse d = JsonUtility.FromJson<IpWhoResponse>(req.downloadHandler.text);
                    if (d != null && d.success && !string.IsNullOrEmpty(d.city))
                    {
                        ApplyDetectedLocation(d.city, d.region, d.latitude, d.longitude);
                        yield break;
                    }
                }
                catch (Exception) { }
            }
        }

        // Provider 2: ipapi.co (HTTPS)
        using (UnityWebRequest req = UnityWebRequest.Get("https://ipapi.co/json/"))
        {
            req.timeout = timeoutSeconds;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    IpApiCoResponse d = JsonUtility.FromJson<IpApiCoResponse>(req.downloadHandler.text);
                    if (d != null && !string.IsNullOrEmpty(d.city))
                    {
                        ApplyDetectedLocation(d.city, d.region, d.latitude, d.longitude);
                        yield break;
                    }
                }
                catch (Exception) { }
            }
        }

        // Provider 3: ip-api.com
        using (UnityWebRequest req = UnityWebRequest.Get("http://ip-api.com/json/"))
        {
            req.timeout = timeoutSeconds;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    IpApiComResponse d = JsonUtility.FromJson<IpApiComResponse>(req.downloadHandler.text);
                    if (d != null && d.status == "success" && !string.IsNullOrEmpty(d.city))
                    {
                        ApplyDetectedLocation(d.city, d.regionName, d.lat, d.lon);
                        yield break;
                    }
                }
                catch (Exception) { }
            }
        }

        if (locationName == "Mendeteksi Lokasi...")
        {
            locationName = PlayerPrefs.GetString(PrefCity, "Indonesia");
        }
    }

    void ApplyDetectedLocation(string city, string region, float lat, float lon)
    {
        if (!isLocationDetected || (Mathf.Abs(lat) > 0.001f || Mathf.Abs(lon) > 0.001f))
        {
            latitude = lat;
            longitude = lon;
        }
        locationName = !string.IsNullOrEmpty(city) ? city : (!string.IsNullOrEmpty(region) ? region : "Lokasi Anda");
        isLocationDetected = true;

        PlayerPrefs.SetString(PrefCity, locationName);
        PlayerPrefs.SetFloat(PrefLat, latitude);
        PlayerPrefs.SetFloat(PrefLon, longitude);
        PlayerPrefs.Save();
    }

    IEnumerator FetchWeatherOnce()
    {
        string url = string.Format(
            CultureInfo.InvariantCulture,
            "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}&current=temperature_2m,weather_code,is_day,precipitation,rain,wind_speed_10m,shortwave_radiation,cloud_cover&wind_speed_unit=ms&precipitation_unit=mm&timezone=auto",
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
                        currentTemperatureC = data.current.temperature_2m;
                        currentWeatherCode = data.current.weather_code;
                        currentPrecipitationMm = Mathf.Max(data.current.precipitation, data.current.rain);
                        // Open-Meteo mengirim akumulasi presipitasi per interval.
                        int interval = data.current.interval > 0 ? data.current.interval : 900;
                        float precipitationMmPerHour = data.current.precipitation * (3600f / interval);
                        rainMultiplier = ClampRainMultiplier(0.8f + 0.08f * precipitationMmPerHour);
                        weatherConditionLabel = DescribeWeatherCode(currentWeatherCode, IsNightTime);
                        isOnlineData = true;

                        SaveCache();
                        RecalculateMultipliers();
                        UpdateLiveWeatherVfx();
                        NotifySystems();
                        yield break;
                    }
                }
                catch (Exception e)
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
        UpdateLiveWeatherVfx();
        NotifySystems();
    }

    void ApplyFallbackValues()
    {
        rainMultiplier = ClampRainMultiplier(PlayerPrefs.GetFloat(PrefRainMultiplier, 1f));
        if (PlayerPrefs.GetInt(PrefHasCache, 0) == 1)
        {
            currentWindMs = PlayerPrefs.GetFloat(PrefWind, defaultWindMs);
            currentRadiationWm2 = PlayerPrefs.GetFloat(PrefRadiation, defaultRadiationWm2);
            currentCloudCover = PlayerPrefs.GetFloat(PrefCloud, defaultCloudCover);
            currentTemperatureC = PlayerPrefs.GetFloat(PrefTemp, defaultTemperatureC);
            currentWeatherCode = PlayerPrefs.GetInt(PrefCode, 1);
        }
        else
        {
            currentWindMs = defaultWindMs;
            currentRadiationWm2 = IsNightTime ? 0f : defaultRadiationWm2;
            currentCloudCover = defaultCloudCover;
            currentTemperatureC = defaultTemperatureC;
            currentWeatherCode = 1;
        }
        if (IsNightTime && !isOnlineData) currentRadiationWm2 = 0f;
        weatherConditionLabel = DescribeWeatherCode(currentWeatherCode, IsNightTime);
        RecalculateMultipliers();
    }

    void SaveCache()
    {
        PlayerPrefs.SetInt(PrefHasCache, 1);
        PlayerPrefs.SetFloat(PrefWind, currentWindMs);
        PlayerPrefs.SetFloat(PrefRadiation, currentRadiationWm2);
        PlayerPrefs.SetFloat(PrefCloud, currentCloudCover);
        PlayerPrefs.SetFloat(PrefTemp, currentTemperatureC);
        PlayerPrefs.SetInt(PrefCode, currentWeatherCode);
        PlayerPrefs.SetFloat(PrefRainMultiplier, rainMultiplier);
        PlayerPrefs.Save();
    }

    internal static float ClampRainMultiplier(float multiplier) =>
        float.IsNaN(multiplier) ? 1f : Mathf.Clamp(multiplier, 0.8f, 1.2f);

    void RecalculateMultipliers()
    {
        float radScore = Mathf.Clamp01(currentRadiationWm2 / 850f);
        float clearSkyScore = 1f - Mathf.Clamp01(currentCloudCover / 100f);
        float solarScore = IsNightTime ? (clearSkyScore * 0.15f) : ((radScore * 0.7f) + (clearSkyScore * 0.3f));
        solarMultiplier = Mathf.Lerp(0.8f, 1.2f, solarScore);

        float windScore = Mathf.Clamp01(currentWindMs / 8f);
        windMultiplier = Mathf.Lerp(0.8f, 1.2f, windScore);
    }

    public static string DescribeWeatherCode(int code, bool isNight)
    {
        if (code == 0) return isNight ? "Malam Cerah" : "Cerah";
        if (code == 1) return isNight ? "Cerah Berawan" : "Cerah Berawan";
        if (code == 2) return "Berawan";
        if (code == 3) return "Mendung";
        if (code >= 45 && code <= 48) return "Berkabut";
        if (code >= 51 && code <= 57) return "Gerimis";
        if (code >= 61 && code <= 67) return "Hujan";
        if (code >= 71 && code <= 77) return "Bersalju";
        if (code >= 80 && code <= 82) return "Hujan Deras";
        if (code >= 95) return "Hujan Petir";
        return "Berawan";
    }

    void UpdateLiveWeatherVfx()
    {
        bool shouldRain = (currentWeatherCode >= 51 && currentWeatherCode <= 67)
                       || (currentWeatherCode >= 80 && currentWeatherCode <= 99)
                       || currentPrecipitationMm > 0.15f;

        if (shouldRain)
        {
            if (rainParticles == null)
                rainParticles = CreateRainParticleSystem();
            if (!rainParticles.gameObject.activeSelf)
            {
                rainParticles.gameObject.SetActive(true);
                rainParticles.Play();
            }
        }
        else if (rainParticles != null && rainParticles.gameObject.activeSelf)
        {
            rainParticles.Stop();
            rainParticles.gameObject.SetActive(false);
        }
    }

    ParticleSystem CreateRainParticleSystem()
    {
        GameObject go = new GameObject("LiveWeather_RainVFX");
        go.transform.SetParent(transform, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 1.1f;
        main.startSpeed = 22f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
        main.startColor = new Color(0.75f, 0.86f, 1f, 0.48f);
        main.maxParticles = 700;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 350f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(36f, 1f, 36f);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Stretch;
        psr.lengthScale = 6f;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh != null)
        {
            Material mat = new Material(sh);
            mat.color = new Color(0.75f, 0.88f, 1f, 0.55f);
            psr.sharedMaterial = mat;
        }
        return ps;
    }

    void NotifySystems()
    {
        StreetLampController.RefreshAllLamps(IsNightTime);

        if (TycoonManager.Instance != null)
        {
            string timeText = DateTime.Now.ToString("HH:mm") + " • " + TimePeriodLabel;
            TycoonManager.Instance.ApplyWeatherMultipliers(
                solarMultiplier, windMultiplier, rainMultiplier,
                locationName, currentWindMs, currentRadiationWm2, currentCloudCover, isOnlineData,
                currentTemperatureC, weatherConditionLabel, timeText, IsNightTime);
        }
    }
}
