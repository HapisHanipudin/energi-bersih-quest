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
    public Slider energySlider;           // legacy single bar (optional)
    public Image[] energySegments;        // one pill per build stage
    public Color segmentOnColor = new Color(0.24f, 0.86f, 0.52f);
    public Color segmentOffColor = new Color(1f, 1f, 1f, 0.12f);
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
        if (completedBadge != null) completedBadge.SetActive(false);
    }

    private int lastCoins = int.MinValue;
    private Coroutine coinPunch;

    public void RefreshAll(int coins, int incomePerTick, float cleanPercent, int built, int total)
    {
        if (coinsText != null)
        {
            coinsText.text = coins.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));
            if (lastCoins != int.MinValue && coins != lastCoins && isActiveAndEnabled)
            {
                if (coinPunch != null) StopCoroutine(coinPunch);
                coinPunch = StartCoroutine(Punch(coinsText.rectTransform, coins > lastCoins));
            }
            lastCoins = coins;
        }

        if (incomeText != null)
            incomeText.text = incomePerTick > 0
                ? $"<color=#3DDC84>+{incomePerTick}</color> EcoCoin / 2 dtk"
                : "<color=#A9BCC4>Belum ada pendapatan</color>";

        if (energyPercentText != null)
            energyPercentText.text = $"{Mathf.RoundToInt(cleanPercent)}%  <size=60%><color=#A9BCC4>{built}/{total} pembangkit</color></size>";

        if (energySlider != null)
            energySlider.value = cleanPercent / 100f;

        if (energySegments != null)
            for (int i = 0; i < energySegments.Length; i++)
                if (energySegments[i] != null)
                    energySegments[i].color = i < built ? segmentOnColor : segmentOffColor;
    }

    IEnumerator Punch(RectTransform target, bool gain)
    {
        var baseColor = Color.white;
        var flash = gain ? new Color(0.24f, 0.86f, 0.52f) : new Color(1f, 0.42f, 0.36f);
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / 0.25f;
            target.localScale = Vector3.one * (1f + 0.18f * k);
            coinsText.color = Color.Lerp(baseColor, flash, k);
            yield return null;
        }
        target.localScale = Vector3.one;
        coinsText.color = baseColor;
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

        string status = isOnline
            ? "<color=#3DDC84>● LIVE</color>"
            : "<color=#FFC93C>● OFFLINE</color>";
        weatherText.text =
            $"<size=70%><color=#A9BCC4>CUACA {location.ToUpperInvariant()}</color>   {status}</size>\n" +
            $"Radiasi <b>{radWm2:F0}</b> W/m²   Angin <b>{windMs:F1}</b> m/s   Awan <b>{cloudPercent:F0}</b>%\n" +
            $"<size=80%><color=#A9BCC4>Efisiensi</color>  Surya <color={MultColor(solarMult)}>{solarMult:F2}x</color>   Angin <color={MultColor(windMult)}>{windMult:F2}x</color></size>";
    }

    static string MultColor(float m) => m >= 1.0f ? "#3DDC84" : (m >= 0.9f ? "#FFC93C" : "#FF6B5B");

    private Vector2? toastHome; // resting position, cached once so interrupted fades can't drift it

    public void ShowEducationToast(string message)
    {
        if (toastPanel == null || toastText == null || !isActiveAndEnabled) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastCoroutine(message));
    }

    void OnDisable()
    {
        toastRoutine = null;
        if (toastPanel == null) return;
        if (toastHome.HasValue) ((RectTransform)toastPanel.transform).anchoredPosition = toastHome.Value;
        toastPanel.SetActive(false);
    }

    IEnumerator ToastCoroutine(string message)
    {
        var rt = (RectTransform)toastPanel.transform;
        if (!toastHome.HasValue) toastHome = rt.anchoredPosition;
        Vector2 home = toastHome.Value;
        toastText.text = message;
        toastPanel.SetActive(true);
        var group = toastPanel.GetComponent<CanvasGroup>();
        yield return Fade(group, rt, home, 0f, 1f);
        yield return new WaitForSecondsRealtime(toastDuration);
        yield return Fade(group, rt, home, 1f, 0f);
        rt.anchoredPosition = home;
        toastPanel.SetActive(false);
        toastRoutine = null;
    }

    // Slide up 24px while fading; works without a CanvasGroup (just pops).
    IEnumerator Fade(CanvasGroup group, RectTransform rt, Vector2 home, float from, float to)
    {
        if (group == null) yield break;
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(from, to, t / 0.3f);
            group.alpha = k;
            rt.anchoredPosition = home + Vector2.down * 24f * (1f - k);
            yield return null;
        }
        group.alpha = to;
        rt.anchoredPosition = home;
    }

    [Header("Victory")]
    public float victoryDelay = 3f;          // let the player watch the smoke stop first
    public GameObject completedBadge;        // small "SDG 7 tercapai" chip shown while exploring

    public void ShowVictoryPanel(int finalCoins, int finalIncome, float elapsedSeconds = 0f)
    {
        if (victoryPanel == null) return;
        StartCoroutine(ShowVictoryAfterDelay(finalCoins, finalIncome, elapsedSeconds));
    }

    IEnumerator ShowVictoryAfterDelay(int finalCoins, int finalIncome, float elapsedSeconds)
    {
        yield return new WaitForSecondsRealtime(victoryDelay);
        while (PauseMenu.IsPaused) yield return null;
        var player = FindObjectOfType<PlayerController>();
        if (player != null) player.SetInputEnabled(false);
        victoryPanel.SetActive(true);

        if (victorySummaryText != null)
        {
            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            string duration = elapsedSeconds > 0f ? $"{mins:00}:{secs:00}" : "-";

            victorySummaryText.text =
                $"<color=#A9BCC4>Durasi transisi</color><pos=55%><b>{duration}</b>\n" +
                $"<color=#A9BCC4>Pendapatan hijau</color><pos=55%><b><color=#3DDC84>+{finalIncome}</color></b> / 2 dtk\n" +
                $"<color=#A9BCC4>Sisa saldo</color><pos=55%><b>{finalCoins}</b> EcoCoin\n\n" +
                "<size=85%>PLTU batu bara sudah padam. Listrik desa kini dari surya, angin, dan mikrohidro.</size>";
        }
    }

    // "Jelajahi Desa": close the summary and keep walking around the clean village.
    public void ContinueExploring()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (completedBadge != null) completedBadge.SetActive(true);
        var player = FindObjectOfType<PlayerController>();
        if (player != null) player.SetInputEnabled(true);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        HomeScreenManager.SkipHomeOnNextLoad();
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
