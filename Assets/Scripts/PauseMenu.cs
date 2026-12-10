using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Esc opens the themed Pause Menu (Resume / Upgrades / Mission Log / Save / Load /
// Options / Replay / Main Menu / Quit). Delegates Options & Save/Load to FeatureUIManager.
[DefaultExecutionOrder(-100)]
public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject settingsPanel;

    [Header("Audio")]
    public AudioClip clickClip;

    public static bool IsPaused { get; private set; }

    PlayerController player;
    bool cursorWasLocked;

    void Start()
    {
        player = FindObjectOfType<PlayerController>();
        IsPaused = false;

        // Always build/ensure the themed tall pause panel matching the reference PNG
        BuildThemedPausePanel();

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    void Update()
    {
        bool pausePressed = Input.GetKeyDown(KeyCode.Escape) || GamepadInput.GetPauseDown();
        bool cancelPressed = IsPaused && GamepadInput.GetCancelDown();
        if (!pausePressed && !cancelPressed) return;

        if (FeatureUIManager.IsBlockingGameplay || FeatureUIManager.IsPhaseOverlayOpen) return;
        if (GetComponent<HUDManager>()?.IsVictoryOpen == true) return;
        if (settingsPanel != null && settingsPanel.activeSelf) { CloseSettings(); return; }
        if (HomeScreenManager.IsAtHome) return;

        if (IsPaused) Resume(); else Pause();
    }

    public void Pause()
    {
        if (IsPaused || FeatureUIManager.IsBlockingGameplay || FeatureUIManager.IsPhaseOverlayOpen) return;
        IsPaused = true;
        cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (pausePanel != null)
        {
            pausePanel.transform.SetAsLastSibling();
            pausePanel.SetActive(true);
        }
        if (player != null) player.SetCursorLocked(false);
    }

    public void Resume()
    {
        Click();
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (player != null && cursorWasLocked) player.SetCursorLocked(true);
    }

    public void OpenUpgradesFromPause() => OpenPausedModal((ui, onClose) => ui.OpenUpgrades(onClose));

    public void OpenMissionFromPause() => OpenPausedModal((ui, onClose) => ui.OpenMissionLog(onClose));

    public void OpenSaveFromPause() => OpenPausedModal((ui, onClose) => ui.OpenSaveLoad(true, onClose));

    public void OpenLoadFromPause() => OpenPausedModal((ui, onClose) => ui.OpenSaveLoad(false, onClose));

    public void OpenAchievementsFromPause() => OpenPausedModal((ui, onClose) => ui.OpenAchievements(onClose));

    public void OpenProfileFromPause() => OpenPausedModal((ui, onClose) => ui.OpenProfile(onClose));

    void OpenPausedModal(System.Action<FeatureUIManager, System.Action> openModal)
    {
        var ui = FeatureUIManager.Instance;
        if (ui == null) return;
        if (pausePanel != null) pausePanel.SetActive(false);
        openModal(ui, () =>
        {
            if (IsPaused && pausePanel != null) pausePanel.SetActive(true);
        });
    }

    public void OpenSettings()
    {
        if (FeatureUIManager.Instance != null)
        {
            OpenPausedModal((ui, onClose) => ui.OpenSettings(onClose));
            return;
        }
        Click();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        Click();
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (!HomeScreenManager.IsAtHome && pausePanel != null) pausePanel.SetActive(true);
        PlayerPrefs.Save();
    }

    public void UnstuckPlayer()
    {
        Click();
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            player.RespawnAtStart();
        }
        Resume();
        if (TycoonManager.Instance != null && TycoonManager.Instance.hudManager != null)
        {
            TycoonManager.Instance.hudManager.ShowEducationToast(
                GameSettings.Tr("Karakter dikembalikan ke posisi awal (Unstuck).", "Character returned to starting position (Unstuck)."));
        }
    }

    public void RestartFromPause()
    {
        if (FeatureUIManager.Instance != null)
        {
            FeatureUIManager.Instance.ShowConfirm(
                GameSettings.Tr("Ulangi Tahap?", "Restart Level?"),
                GameSettings.Tr("Progres yang belum disimpan akan hilang. Yakin mulai ulang tahap ini?", "Unsaved progress will be lost. Restart this level?"),
                ExecuteRestart);
            return;
        }
        ExecuteRestart();
    }

    void ExecuteRestart()
    {
        Click();
        IsPaused = false;
        AudioListener.pause = false;
        var hud = FindObjectOfType<HUDManager>();
        if (hud != null) hud.RestartGame();
    }

    public void Quit() => BackToMainMenu();

    public void BackToMainMenu()
    {
        if (FeatureUIManager.Instance != null)
        {
            FeatureUIManager.Instance.ShowConfirm(
                GameSettings.Tr("Ke Menu Utama?", "Return to Main Menu?"),
                GameSettings.Tr("Pastikan progresmu sudah disimpan. Kembali ke Menu Utama sekarang?", "Make sure your progress is saved. Return to Main Menu now?"),
                ExecuteBackToMainMenu);
            return;
        }
        ExecuteBackToMainMenu();
    }

    void ExecuteBackToMainMenu()
    {
        Click();
        PlayerPrefs.Save();
        IsPaused = false;
        AudioListener.pause = false;
        HomeScreenManager.ExitToHomeScreen();
    }

    public void QuitGameFromPause()
    {
        if (FeatureUIManager.Instance != null)
        {
            FeatureUIManager.Instance.ShowConfirm(
                GameSettings.Tr("Keluar Game?", "Quit Game?"),
                GameSettings.Tr("Progres yang belum disimpan akan hilang. Yakin ingin keluar?", "Unsaved progress will be lost. Quit the game?"),
                ExecuteQuit);
            return;
        }
        ExecuteQuit();
    }

    void ExecuteQuit()
    {
        Click();
        PlayerPrefs.Save();
        GameProgressManager.Instance?.SaveProfile();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void BuildThemedPausePanel()
    {
        Transform existing = transform.Find("PausePanel");
        if (existing != null)
        {
            existing.gameObject.SetActive(false);
            Destroy(existing.gameObject);
        }

        ThemeUI.EnsureAssets();
        var overlay = ThemeUI.CreateOverlay("PausePanel", transform, ThemeUI.Colors.OverlayDim, true);
        pausePanel = overlay.gameObject;

        // Tall narrow cream card matching the reference PNG's Pause / Options menu
        var card = ThemeUI.CreateRibbonCard("PauseCard", overlay, "JEDA / PAUSE", new Vector2(390f, 760f), 250f, Resume);

        var items = new (string label, ThemeUI.ButtonRole role, UnityEngine.Events.UnityAction action)[]
        {
            ("LANJUTKAN", ThemeUI.ButtonRole.Primary, Resume),
            ("UNSTUCK (KE AWAL)", ThemeUI.ButtonRole.Secondary, UnstuckPlayer),
            ("UPGRADES", ThemeUI.ButtonRole.Secondary, OpenUpgradesFromPause),
            ("LOG MISI", ThemeUI.ButtonRole.Secondary, OpenMissionFromPause),
            ("SIMPAN GAME", ThemeUI.ButtonRole.Secondary, OpenSaveFromPause),
            ("MUAT GAME", ThemeUI.ButtonRole.Secondary, OpenLoadFromPause),
            ("PENGATURAN", ThemeUI.ButtonRole.Secondary, OpenSettings),
            ("PENCAPAIAN", ThemeUI.ButtonRole.Secondary, OpenAchievementsFromPause),
            ("PROFIL", ThemeUI.ButtonRole.Secondary, OpenProfileFromPause),
            ("ULANGI TAHAP", ThemeUI.ButtonRole.Secondary, RestartFromPause),
            ("MENU UTAMA", ThemeUI.ButtonRole.Secondary, BackToMainMenu),
            ("KELUAR", ThemeUI.ButtonRole.Danger, QuitGameFromPause)
        };

        float y = -68f;
        for (int i = 0; i < items.Length; i++)
        {
            var btn = ThemeUI.CreateGlossyButton("PauseBtn_" + i, card, items[i].label,
                new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(316f, 44f),
                items[i].role, items[i].action, 16f);
            btn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            y -= 54f;
        }
    }

    void Click()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        if (clickClip == null) return;
        var src = TycoonManager.Instance != null ? TycoonManager.Instance.sfxSource : null;
        if (src == null) return;
        src.ignoreListenerPause = true;
        src.PlayOneShot(clickClip);
    }

    void OnDestroy()
    {
        IsPaused = false;
        AudioListener.pause = false;
    }
}
