using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class HUDManager : MonoBehaviour
{
    [Header("HUD Atas")]
    public TMP_Text coinsText;
    public TMP_Text incomeText;
    public TMP_Text energyPercentText;
    public Slider energySlider;
    public TMP_Text objectiveText;

    [Header("Panel Cuaca Realtime (Open-Meteo)")]
    public TMP_Text weatherText;

    [Header("Toast Edukasi SDG 7")]
    public GameObject toastPanel;
    public TMP_Text toastText;
    public float toastDuration = 4.5f;

    [Header("Layar Victory")]
    public GameObject victoryPanel;
    public TMP_Text victorySummaryText;

    private Coroutine toastRoutine;

    void Start()
    {
        if (toastPanel != null) toastPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
    }

    public void RefreshAll(int coins, int incomePerTick, float cleanPercent, int built, int total)
    {
        if (coinsText != null)
            coinsText.text = $"EcoCoin: {coins}";

        if (incomeText != null)
            incomeText.text = $"Pendapatan: +{incomePerTick} / 2 dtk";

        if (energyPercentText != null)
            energyPercentText.text = $"Energi Bersih: {Mathf.RoundToInt(cleanPercent)}% ({built}/{total})";

        if (energySlider != null)
            energySlider.value = cleanPercent / 100f;
    }

    public void SetObjectiveText(string text)
    {
        if (objectiveText != null)
            objectiveText.text = text;
    }

    public void UpdateWeatherDisplay(
        string location, float windMs, float radWm2, float cloudPercent,
        float solarMult, float windMult, bool isOnline)
    {
        if (weatherText == null) return;

        if (isOnline)
        {
            weatherText.text =
                $"Cuaca Realtime: {location} | Angin {windMs:F1} m/s | Radiasi {radWm2:F0} W/m² | Awan {cloudPercent:F0}%\n" +
                $"<size=80%>Efisiensi: Surya {solarMult:F2}x • Angin {windMult:F2}x</size>";
        }
        else
        {
            weatherText.text =
                $"Mode Offline ({location}) | Angin {windMs:F1} m/s | Radiasi {radWm2:F0} W/m²\n" +
                $"<size=80%>Efisiensi: Surya {solarMult:F2}x • Angin {windMult:F2}x</size>";
        }
    }

    public void ShowEducationToast(string message)
    {
        if (toastPanel == null || toastText == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastCoroutine(message));
    }

    IEnumerator ToastCoroutine(string message)
    {
        toastText.text = message;
        toastPanel.SetActive(true);
        yield return new WaitForSeconds(toastDuration);
        toastPanel.SetActive(false);
    }

    public void ShowVictoryPanel(int finalCoins, int finalIncome, float elapsedSeconds = 0f)
    {
        if (victoryPanel == null) return;
        victoryPanel.SetActive(true);

        if (victorySummaryText != null)
        {
            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            string durationLine = elapsedSeconds > 0f ? $"Durasi Transisi: {mins:00}:{secs:00}\n" : "";

            victorySummaryText.text =
                "DESA 100% ENERGI BERSIH (SDG 7 TERCAPAI!)\n\n" +
                durationLine +
                $"Total Pendapatan Hijau: +{finalIncome} EcoCoin / 2 dtk\n" +
                $"Sisa Saldo: {finalCoins} EcoCoin\n\n" +
                "Seluruh pembangkit fosil telah digantikan oleh energi surya, angin, dan mikrohidro.";
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(activeScene.name);
        }
    }
}
