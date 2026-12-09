using UnityEngine;

public class Rotate : MonoBehaviour
{
    [Header("Pengaturan Rotasi (Adaptasi Pertemuan 9)")]
    public Vector3 rotationAxis = Vector3.forward; // Turbin angin: (0,0,1), Kincir air: (1,0,0), Orb: (0,1,0)
    public float rotationSpeed = 120f;
    public bool scaleWithWindSpeed = false;        // Centang pada bilah Turbin Angin agar mengikuti data angin Open-Meteo
    public bool isPaused = false;                  // Berhenti berputar saat pembangkit rusak

    void Update()
    {
        if (isPaused) return;

        float multiplier = (scaleWithWindSpeed && WeatherService.Instance != null)
            ? WeatherService.Instance.windMultiplier
            : 1f;

        transform.Rotate(rotationAxis, rotationSpeed * multiplier * Time.deltaTime, Space.Self);
    }
}
