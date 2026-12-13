using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds and binds all themed modal panels using ThemeUI and ThemeIcons.
public static class FeatureModals
{
    static readonly string[] QualityNames = { "Rendah", "Sedang", "Tinggi" };
    static readonly string[] ScreenModeNames = { "Fullscreen", "Borderless", "Windowed" };
    static readonly int[] FpsOptions = { 30, 60, 120, 0 };

    // ==================== 1. SETTINGS MODAL (6 TABS + APPLY/DEFAULT/BACK) ====================

    public static GameObject BuildSettingsModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("SettingsModal", root);
        var card = ThemeUI.CreateRibbonCard("SettingsCard", overlay, GameSettings.Tr("PENGATURAN", "OPTIONS"),
            new Vector2(880f, 680f), 320f, () => ui.CloseAllModals());

        // Tab Bar
        string[] tabLabels = { "Audio", "Video", "Kontrol", "Gameplay", "Bahasa", "Akses" };
        var tabButtons = new UnityEngine.UI.Button[tabLabels.Length];
        var tabContents = new GameObject[tabLabels.Length];
        int activeTab = 0;

        float tabW = 124f;
        float startX = -((tabLabels.Length - 1) * 0.5f) * (tabW + 8f);

        // Scrollable Body Area
        var bodyCard = ThemeUI.CreateCard("SettingsBody", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f),
            new Vector2(800f, 444f), true);

        Action<int> selectTab = idx =>
        {
            activeTab = idx;
            for (int i = 0; i < tabLabels.Length; i++)
            {
                if (tabContents[i] != null) tabContents[i].SetActive(i == idx);
                if (tabButtons[i] != null)
                {
                    var colors = tabButtons[i].colors;
                    colors.normalColor = i == idx ? ThemeUI.Colors.BtnHover : ThemeUI.Colors.BtnSecondaryNormal;
                    colors.selectedColor = colors.normalColor;
                    tabButtons[i].colors = colors;
                }
            }
        };

        for (int i = 0; i < tabLabels.Length; i++)
        {
            int tabIdx = i;
            var btn = ThemeUI.CreateGlossyButton($"Tab_{tabLabels[i]}", card, tabLabels[i],
                new Vector2(0.5f, 1f), new Vector2(startX + i * (tabW + 8f), -68f), new Vector2(tabW, 44f),
                ThemeUI.ButtonRole.Secondary, () => { ui.PlayClick(); selectTab(tabIdx); }, 17f);
            btn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            tabButtons[i] = btn;
        }

        // --- Build each tab pane ---
        var refreshActions = new List<Action>();

        // TAB 0: AUDIO
        var tab0 = CreateTabContainer("TabAudio", bodyCard);
        tabContents[0] = tab0.gameObject;
        float y = -22f;
        var sMaster = AddSliderRow(tab0, "Master Volume", 0f, 1f, false, ref y, out var tMaster, v => { GameSettings.MasterVolume = v; });
        var sMusic = AddSliderRow(tab0, "Music Volume", 0f, 1f, false, ref y, out var tMusic, v => { GameSettings.MusicVolume = v; });
        var sAmbient = AddSliderRow(tab0, "Suasana Alam", 0f, 1f, false, ref y, out var tAmbient, v => { GameSettings.AmbientVolume = v; });
        var sSfx = AddSliderRow(tab0, "SFX Volume", 0f, 1f, false, ref y, out var tSfx, v => { GameSettings.SfxVolume = v; });
        var tgMuteAll = AddToggleRow(tab0, "Mute Semua Audio", ref y, v => { GameSettings.MuteAll = v; ui.PlayClick(); });
        var tgMuteBg = AddToggleRow(tab0, "Mute Saat Di Background", ref y, v => { GameSettings.MuteInBackground = v; ui.PlayClick(); });
        refreshActions.Add(() =>
        {
            sMaster.SetValueWithoutNotify(GameSettings.MasterVolume); tMaster.text = $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100)}%";
            sMusic.SetValueWithoutNotify(GameSettings.MusicVolume); tMusic.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100)}%";
            sAmbient.SetValueWithoutNotify(GameSettings.AmbientVolume); tAmbient.text = $"{Mathf.RoundToInt(GameSettings.AmbientVolume * 100)}%";
            sSfx.SetValueWithoutNotify(GameSettings.SfxVolume); tSfx.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100)}%";
            tgMuteAll.SetIsOnWithoutNotify(GameSettings.MuteAll);
            tgMuteBg.SetIsOnWithoutNotify(GameSettings.MuteInBackground);
        });

        // TAB 1: VIDEO
        var tab1 = CreateTabContainer("TabVideo", bodyCard);
        tabContents[1] = tab1.gameObject;
        y = -22f;
        var lRes = AddStepperRow(tab1, "Resolusi Layar", ref y,
            () => { int c = Mathf.Max(1, Screen.resolutions.Length); GameSettings.ResolutionIndex = (GameSettings.ResolutionIndex - 1 + c) % c; ui.refreshSettingsUI?.Invoke(); },
            () => { int c = Mathf.Max(1, Screen.resolutions.Length); GameSettings.ResolutionIndex = (GameSettings.ResolutionIndex + 1) % c; ui.refreshSettingsUI?.Invoke(); });
        var lScreen = AddStepperRow(tab1, "Mode Layar", ref y,
            () => { GameSettings.ScreenMode = (GameSettings.ScreenMode + 2) % 3; ui.refreshSettingsUI?.Invoke(); },
            () => { GameSettings.ScreenMode = (GameSettings.ScreenMode + 1) % 3; ui.refreshSettingsUI?.Invoke(); });
        var lQual = AddStepperRow(tab1, "Kualitas Grafis", ref y,
            () => { int p = Mathf.Max(0, GetCurrentQualityPreset() - 1); GameSettings.Quality = QualityPresetLevel(p); ui.refreshSettingsUI?.Invoke(); },
            () => { int p = Mathf.Min(2, GetCurrentQualityPreset() + 1); GameSettings.Quality = QualityPresetLevel(p); ui.refreshSettingsUI?.Invoke(); });
        var tgVsync = AddToggleRow(tab1, "VSync", ref y, v => { GameSettings.VSync = v; ui.PlayClick(); });
        var lFps = AddStepperRow(tab1, "Batas FPS", ref y,
            () => { CycleFps(-1); ui.refreshSettingsUI?.Invoke(); },
            () => { CycleFps(1); ui.refreshSettingsUI?.Invoke(); });
        var tgShowFps = AddToggleRow(tab1, "Tampilkan FPS", ref y, v => { GameSettings.ShowFps = v; ui.PlayClick(); });
        var sBright = AddSliderRow(tab1, "Brightness", 0.7f, 1.3f, false, ref y, out var tBright, v => { GameSettings.Brightness = v; });
        refreshActions.Add(() =>
        {
            var res = Screen.resolutions;
            lRes.text = (res != null && res.Length > 0) ? $"{res[GameSettings.ResolutionIndex].width}x{res[GameSettings.ResolutionIndex].height}" : $"{Screen.width}x{Screen.height}";
            lScreen.text = ScreenModeNames[GameSettings.ScreenMode];
            lQual.text = QualityNames[GetCurrentQualityPreset()];
            tgVsync.SetIsOnWithoutNotify(GameSettings.VSync);
            lFps.text = GameSettings.TargetFps <= 0 ? "Unlimited" : $"{GameSettings.TargetFps} FPS";
            tgShowFps.SetIsOnWithoutNotify(GameSettings.ShowFps);
            sBright.SetValueWithoutNotify(GameSettings.Brightness);
            tBright.text = $"{Mathf.RoundToInt(GameSettings.Brightness * 100)}%";
        });

        // TAB 2: KONTROL + KEYBINDING
        var tab2 = CreateTabContainer("TabControls", bodyCard);
        tabContents[2] = tab2.gameObject;
        y = -22f;
        var sSens = AddSliderRow(tab2, "Sensitivitas Mouse", 0.5f, 5f, false, ref y, out var tSens, v => { GameSettings.MouseSensitivity = v; });
        var sFov = AddSliderRow(tab2, "Field of View (FOV)", 60f, 100f, true, ref y, out var tFov, v => { GameSettings.FieldOfView = v; });
        var tgInvert = AddToggleRow(tab2, "Invert Y-Axis", ref y, v => { GameSettings.InvertY = v; ui.PlayClick(); });

        // Keybindings 2-column compact rows
        var keyBindLabels = new List<TMP_Text>();
        var keyBindGetters = new Func<KeyCode>[]
        {
            () => GameSettings.KeyForward, () => GameSettings.KeyBack,
            () => GameSettings.KeyLeft, () => GameSettings.KeyRight,
            () => GameSettings.KeySprint, () => GameSettings.KeyJump,
            () => GameSettings.KeyUpgrades, () => GameSettings.KeyMissionLog
        };
        var keyBindSetters = new Action<KeyCode>[]
        {
            k => GameSettings.KeyForward = k, k => GameSettings.KeyBack = k,
            k => GameSettings.KeyLeft = k, k => GameSettings.KeyRight = k,
            k => GameSettings.KeySprint = k, k => GameSettings.KeyJump = k,
            k => GameSettings.KeyUpgrades = k, k => GameSettings.KeyMissionLog = k
        };
        string[] keyBindNames = { "Maju", "Mundur", "Kiri", "Kanan", "Lari", "Lompat", "Upgrades", "Log Misi" };

        var keyRebindHandler = tab2.gameObject.AddComponent<KeyRebindCapture>();
        for (int i = 0; i < keyBindNames.Length; i++)
        {
            int idx = i;
            float colX = (i % 2 == 0) ? 24f : 400f;
            float rowY = y - (i / 2) * 46f;
            var lbl = ThemeUI.CreateLabel($"KeyName_{i}", tab2, keyBindNames[i], 17f, FontStyles.Bold, ThemeUI.ActiveTextColor,
                TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(colX, rowY), new Vector2(140f, 36f));
            lbl.rectTransform.pivot = new Vector2(0f, 0.5f);

            TMP_Text btnLabel = null;
            var btn = ThemeUI.CreateGlossyButton($"KeyBtn_{i}", tab2, keyBindGetters[i]().ToString(),
                new Vector2(0f, 1f), new Vector2(colX + 150f, rowY), new Vector2(180f, 36f),
                ThemeUI.ButtonRole.Secondary, () =>
                {
                    ui.PlayClick();
                    btnLabel.text = "...";
                    keyRebindHandler.BeginCapture(
                        code =>
                        {
                            keyBindSetters[idx](code);
                            ui.refreshSettingsUI?.Invoke();
                        },
                        () => ui.refreshSettingsUI?.Invoke());
                }, 15f);
            btn.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            btnLabel = btn.GetComponentInChildren<TMP_Text>();
            keyBindLabels.Add(btnLabel);
        }

        refreshActions.Add(() =>
        {
            sSens.SetValueWithoutNotify(GameSettings.MouseSensitivity); tSens.text = GameSettings.MouseSensitivity.ToString("0.0");
            sFov.SetValueWithoutNotify(GameSettings.FieldOfView); tFov.text = $"{Mathf.RoundToInt(GameSettings.FieldOfView)}°";
            tgInvert.SetIsOnWithoutNotify(GameSettings.InvertY);
            for (int i = 0; i < keyBindLabels.Count; i++)
                keyBindLabels[i].text = keyBindGetters[i]().ToString();
        });

        // TAB 3: GAMEPLAY
        var tab3 = CreateTabContainer("TabGameplay", bodyCard);
        tabContents[3] = tab3.gameObject;
        y = -22f;
        var lDiff = AddStepperRow(tab3, "Kesulitan Default", ref y,
            () => { GameSettings.Difficulty = (GameSettings.Difficulty + 2) % 3; ui.refreshSettingsUI?.Invoke(); },
            () => { GameSettings.Difficulty = (GameSettings.Difficulty + 1) % 3; ui.refreshSettingsUI?.Invoke(); });
        var tgAutoSave = AddToggleRow(tab3, "Auto-Save Otomatis", ref y, v => { GameSettings.AutoSave = v; ui.PlayClick(); });
        var tgHints = AddToggleRow(tab3, "Tampilkan Petunjuk Kontrol", ref y, v => { GameSettings.ShowHints = v; ui.PlayClick(); });
        var tgCamShake = AddToggleRow(tab3, "Efek Langkah Kamera", ref y, v => { GameSettings.CameraShake = v; ui.PlayClick(); });
        var tgFirstPerson = AddToggleRow(tab3, "Kamera First-Person (POV)", ref y, v => { GameSettings.FirstPersonView = v; ui.PlayClick(); });
        var tgDemo = AddToggleRow(tab3, "Mode Demo (2-3 Menit)", ref y, v => { GameSettings.DemoMode = v; ui.PlayClick(); });
        refreshActions.Add(() =>
        {
            lDiff.text = GameSettings.DifficultyName(GameSettings.Difficulty);
            tgAutoSave.SetIsOnWithoutNotify(GameSettings.AutoSave);
            tgHints.SetIsOnWithoutNotify(GameSettings.ShowHints);
            tgCamShake.SetIsOnWithoutNotify(GameSettings.CameraShake);
            tgFirstPerson.SetIsOnWithoutNotify(GameSettings.FirstPersonView);
            tgDemo.SetIsOnWithoutNotify(GameSettings.DemoMode);
        });

        // TAB 4: BAHASA & SUBTITLE
        var tab4 = CreateTabContainer("TabLanguage", bodyCard);
        tabContents[4] = tab4.gameObject;
        y = -22f;
        var lLang = AddStepperRow(tab4, "Bahasa / Language", ref y,
            () => { GameSettings.Language = (GameSettings.Language + 1) % 2; ui.refreshSettingsUI?.Invoke(); },
            () => { GameSettings.Language = (GameSettings.Language + 1) % 2; ui.refreshSettingsUI?.Invoke(); });
        var tgSub = AddToggleRow(tab4, "Toast Edukasi & Subtitle", ref y, v => { GameSettings.SubtitlesEnabled = v; ui.PlayClick(); });
        refreshActions.Add(() =>
        {
            lLang.text = GameSettings.Language == 1 ? "English" : "Indonesia";
            tgSub.SetIsOnWithoutNotify(GameSettings.SubtitlesEnabled);
        });

        // TAB 5: AKSESIBILITAS & DATA
        var tab5 = CreateTabContainer("TabAccessibility", bodyCard);
        tabContents[5] = tab5.gameObject;
        y = -22f;
        var tgColorblind = AddToggleRow(tab5, "Mode Buta Warna (Tag Teks Pad)", ref y, v => { GameSettings.ColorblindMode = v; ui.PlayClick(); });
        var tgLargeText = AddToggleRow(tab5, "Teks Ukuran Besar", ref y, v => { GameSettings.LargeText = v; ui.PlayClick(); });
        var tgContrast = AddToggleRow(tab5, "Kontras Tinggi", ref y, v => { GameSettings.HighContrast = v; ui.PlayClick(); });

        y -= 14f;
        var clearBtn = ThemeUI.CreateGlossyButton("ClearDataBtn", tab5, "Hapus Semua Data Save & Statistik",
            new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(460f, 48f), ThemeUI.ButtonRole.Danger, () =>
            {
                ui.ShowConfirm(
                    GameSettings.Tr("Hapus Semua Data?", "Delete All Data?"),
                    GameSettings.Tr("Seluruh slot save, statistik, bintang stage, dan achievement akan dihapus permanen!", "All save slots, stats, stage stars, and achievements will be permanently erased!"),
                    () =>
                    {
                        GameProgressManager.Instance?.ClearAllProgressData();
                        ui.refreshSettingsUI?.Invoke();
                    });
            }, 18f);
        clearBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

        refreshActions.Add(() =>
        {
            tgColorblind.SetIsOnWithoutNotify(GameSettings.ColorblindMode);
            tgLargeText.SetIsOnWithoutNotify(GameSettings.LargeText);
            tgContrast.SetIsOnWithoutNotify(GameSettings.HighContrast);
        });

        // Footer Buttons: DEFAULT, APPLY, BACK
        var defBtn = ThemeUI.CreateGlossyButton("DefaultButton", card, "DEFAULT", new Vector2(0.5f, 0f), new Vector2(-240f, 24f),
            new Vector2(200f, 52f), ThemeUI.ButtonRole.Secondary, () =>
            {
                ui.ShowConfirm("Reset Pengaturan?", "Kembalikan semua pengaturan audio, grafis, dan kontrol ke nilai awal?", () =>
                {
                    GameSettings.ResetToDefaults();
                    ui.refreshSettingsUI?.Invoke();
                });
            }, 19f);
        defBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        var applyBtn = ThemeUI.CreateGlossyButton("ApplyButton", card, "APPLY", new Vector2(0.5f, 0f), new Vector2(0f, 24f),
            new Vector2(220f, 52f), ThemeUI.ButtonRole.Primary, () =>
            {
                ui.PlayClick();
                PlayerPrefs.Save();
                GameSettings.ApplyDisplay();
                GameSettings.Apply();
                ui.refreshSettingsUI?.Invoke();
            }, 20f);
        applyBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        var backBtn = ThemeUI.CreateGlossyButton("BackButton", card, "BACK", new Vector2(0.5f, 0f), new Vector2(240f, 24f),
            new Vector2(200f, 52f), ThemeUI.ButtonRole.Secondary, () =>
            {
                PlayerPrefs.Save();
                ui.CloseAllModals();
            }, 19f);
        backBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        ui.refreshSettingsUI = () =>
        {
            foreach (var r in refreshActions) r?.Invoke();
        };

        selectTab(0);
        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== 2. LEVEL / STAGE SELECT MODAL ("LEVELS") ====================

    public static GameObject BuildLevelSelectModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("LevelSelectModal", root);
        var card = ThemeUI.CreateRibbonCard("LevelCard", overlay, "LEVELS", new Vector2(760f, 580f), 260f, () => ui.CloseAllModals());

        var descBox = ThemeUI.CreateCard("StagePreview", card, new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(680f, 92f), true);
        descBox.pivot = new Vector2(0.5f, 1f);
        var previewTitle = ThemeUI.CreateLabel("PreviewTitle", descBox, "", 21f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(640f, 30f));
        previewTitle.rectTransform.pivot = new Vector2(0f, 1f);
        var previewDesc = ThemeUI.CreateLabel("PreviewDesc", descBox, "", 16f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(20f, -44f), new Vector2(640f, 38f));
        previewDesc.rectTransform.pivot = new Vector2(0f, 1f);

        int selectedStage = 0;
        var stageTiles = new List<(UnityEngine.UI.Button btn, TMP_Text numTxt, UnityEngine.UI.Image lockImg, UnityEngine.UI.Image[] stars)>();

        float tileW = 118f;
        float gap = 18f;
        float startX = -((GameProgressManager.StageCount - 1) * 0.5f) * (tileW + gap);

        for (int i = 0; i < GameProgressManager.StageCount; i++)
        {
            int idx = i;
            var tileWrap = new GameObject($"StageTile_{i + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
            tileWrap.SetParent(card, false);
            tileWrap.anchorMin = tileWrap.anchorMax = tileWrap.pivot = new Vector2(0.5f, 0.5f);
            tileWrap.anchoredPosition = new Vector2(startX + i * (tileW + gap), 16f);
            tileWrap.sizeDelta = new Vector2(tileW, 170f);

            var btn = ThemeUI.CreateGlossyButton("Btn", tileWrap, $"{i + 1}", new Vector2(0.5f, 1f), new Vector2(0f, 0f),
                new Vector2(106f, 106f), ThemeUI.ButtonRole.Primary, () =>
                {
                    ui.PlayClick();
                    selectedStage = idx;
                    ui.refreshLevelSelectUI?.Invoke();
                }, 36f);
            btn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var numTxt = btn.GetComponentInChildren<TMP_Text>();
            var lockImg = ThemeUI.CreateIcon("Lock", btn.transform, ThemeIcons.IconKind.Lock, ThemeUI.Colors.TextWhite,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));

            var stars = new UnityEngine.UI.Image[3];
            for (int s = 0; s < 3; s++)
            {
                stars[s] = ThemeUI.CreateIcon($"Star_{s}", tileWrap, ThemeIcons.IconKind.Star, ThemeUI.Colors.GoldStar,
                    new Vector2(0.5f, 0f), new Vector2((s - 1) * 32f, 18f), new Vector2(28f, 28f));
            }
            stageTiles.Add((btn, numTxt, lockImg, stars));
        }

        // Play Selected Stage button
        var playStageBtn = ThemeUI.CreateGlossyButton("PlayStageButton", card, "MAINKAN TAHAP INI", new Vector2(0.5f, 0f),
            new Vector2(0f, 100f), new Vector2(340f, 54f), ThemeUI.ButtonRole.Primary, () =>
            {
                var pm = GameProgressManager.Instance;
                if (pm == null) return;
                if (!pm.Profile.stages[selectedStage].unlocked) return;
                pm.StartNewGame(selectedStage, GameSettings.Difficulty, pm.ActiveSaveSlot);
            }, 20f);
        playStageBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        // Bottom circular icon bar matching PNG
        float barY = 24f;
        ThemeUI.CreateIconButton("BarHome", card, ThemeIcons.IconKind.Home, new Vector2(0.5f, 0f), new Vector2(-144f, barY), 54f,
            ThemeUI.ButtonRole.Primary, () => ui.CloseAllModals()).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        ThemeUI.CreateIconButton("BarAch", card, ThemeIcons.IconKind.Trophy, new Vector2(0.5f, 0f), new Vector2(-72f, barY), 54f,
            ThemeUI.ButtonRole.Primary, () => ui.OpenAchievements(() => ui.OpenLevelSelect())).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        ThemeUI.CreateIconButton("BarSave", card, ThemeIcons.IconKind.Save, new Vector2(0.5f, 0f), new Vector2(0f, barY), 54f,
            ThemeUI.ButtonRole.Primary, () => ui.OpenSaveLoad(false, () => ui.OpenLevelSelect())).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        ThemeUI.CreateIconButton("BarProfile", card, ThemeIcons.IconKind.User, new Vector2(0.5f, 0f), new Vector2(72f, barY), 54f,
            ThemeUI.ButtonRole.Primary, () => ui.OpenProfile(() => ui.OpenLevelSelect())).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        ThemeUI.CreateIconButton("BarGear", card, ThemeIcons.IconKind.Gear, new Vector2(0.5f, 0f), new Vector2(144f, barY), 54f,
            ThemeUI.ButtonRole.Primary, () => ui.OpenSettings(() => ui.OpenLevelSelect())).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        ui.refreshLevelSelectUI = () =>
        {
            var pm = GameProgressManager.Instance;
            if (pm == null) return;
            for (int i = 0; i < stageTiles.Count; i++)
            {
                var sp = pm.Profile.stages[i];
                var (btn, numTxt, lockImg, stars) = stageTiles[i];
                btn.interactable = sp.unlocked;
                numTxt.gameObject.SetActive(sp.unlocked);
                lockImg.gameObject.SetActive(!sp.unlocked);

                var colors = btn.colors;
                colors.normalColor = !sp.unlocked
                    ? ThemeUI.Colors.BtnDisabled
                    : (i == selectedStage ? ThemeUI.Colors.BtnHover : ThemeUI.Colors.BtnNormal);
                colors.selectedColor = colors.normalColor;
                btn.colors = colors;

                for (int s = 0; s < 3; s++)
                    stars[s].color = (sp.unlocked && s < sp.bestStars) ? ThemeUI.Colors.GoldStar : ThemeUI.Colors.StarOff;
            }

            var def = GameProgressManager.Stages[selectedStage];
            var curSp = pm.Profile.stages[selectedStage];
            string bestStr = curSp.completed ? $"  |  Rekor {FormatTime(curSp.bestTimeSeconds)} ({curSp.bestStars}/3 bintang)" : "";
            previewTitle.text = $"{selectedStage + 1}. {def.Title}{bestStr}";
            previewDesc.text = curSp.unlocked
                ? $"{def.Subtitle} (Modal: {def.baseStartCoins} EcoCoin, Biaya x{def.costMultiplier:0.00})"
                : "Terkunci: Selesaikan tahap sebelumnya dengan minimal 2 bintang untuk membuka pulau & jembatannya.";
            playStageBtn.interactable = curSp.unlocked;
        };

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== 3. NEW GAME SETUP MODAL ====================

    public static GameObject BuildNewGameModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("NewGameModal", root);
        var card = ThemeUI.CreateRibbonCard("NewGameCard", overlay, "MULAI BARU", new Vector2(640f, 500f), 280f, () => ui.CloseAllModals());

        int chosenStage = 0;
        int chosenDiff = GameSettings.Difficulty;
        int chosenSlot = 1;

        var body = ThemeUI.CreateCard("NewGameBody", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(560f, 296f), true);
        float y = -32f;

        var stageText = AddStepperRow(body, "Pilih Tahap", ref y,
            () => { chosenStage = (chosenStage + GameProgressManager.StageCount - 1) % GameProgressManager.StageCount; ui.refreshNewGameUI?.Invoke(); },
            () => { chosenStage = (chosenStage + 1) % GameProgressManager.StageCount; ui.refreshNewGameUI?.Invoke(); });
        y -= 10f;
        var diffText = AddStepperRow(body, "Kesulitan", ref y,
            () => { chosenDiff = (chosenDiff + 2) % 3; ui.refreshNewGameUI?.Invoke(); },
            () => { chosenDiff = (chosenDiff + 1) % 3; ui.refreshNewGameUI?.Invoke(); });
        y -= 10f;
        var slotText = AddStepperRow(body, "Slot Simpan", ref y,
            () => { chosenSlot = chosenSlot <= 1 ? 3 : chosenSlot - 1; ui.refreshNewGameUI?.Invoke(); },
            () => { chosenSlot = chosenSlot >= 3 ? 1 : chosenSlot + 1; ui.refreshNewGameUI?.Invoke(); });

        var infoLbl = ThemeUI.CreateLabel("NewGameInfo", body, "", 16f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(510f, 64f));
        infoLbl.rectTransform.pivot = new Vector2(0.5f, 0f);

        var startBtn = ThemeUI.CreateGlossyButton("StartNewGameBtn", card, "MULAI PETUALANGAN", new Vector2(0.5f, 0f),
            new Vector2(0f, 28f), new Vector2(360f, 56f), ThemeUI.ButtonRole.Primary, () =>
            {
                var pm = GameProgressManager.Instance;
                if (pm == null) return;
                if (!pm.Profile.stages[chosenStage].unlocked) return;

                var existing = pm.ReadSaveSlot(chosenSlot);
                if (existing != null && existing.exists)
                {
                    ui.ShowConfirm("Timpa Slot Save?", $"Slot {chosenSlot} sudah berisi '{existing.slotName}'. Timpa dengan game baru?", () =>
                    {
                        pm.StartNewGame(chosenStage, chosenDiff, chosenSlot);
                    });
                }
                else
                {
                    pm.StartNewGame(chosenStage, chosenDiff, chosenSlot);
                }
            }, 20f);
        startBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        ui.refreshNewGameUI = () =>
        {
            var pm = GameProgressManager.Instance;
            if (pm == null) return;
            var st = GameProgressManager.Stages[chosenStage];
            bool unlocked = pm.Profile.stages[chosenStage].unlocked;
            stageText.text = unlocked ? $"{chosenStage + 1}. {st.Title}" : $"{chosenStage + 1}. Terkunci";
            diffText.text = GameSettings.DifficultyName(chosenDiff);
            var existing = pm.ReadSaveSlot(chosenSlot);
            slotText.text = existing.exists ? $"Slot {chosenSlot} (Terisi)" : $"Slot {chosenSlot} (Kosong)";
            infoLbl.text = unlocked
                ? $"{st.Subtitle}\nKesulitan {GameSettings.DifficultyName(chosenDiff)} • Tekan F5 untuk Quick-Save"
                : "Tahap ini masih terkunci. Selesaikan tahap sebelumnya dahulu.";
            startBtn.interactable = unlocked;
        };

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== 4. SAVE & LOAD MODAL ====================

    public static GameObject BuildSaveLoadModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("SaveLoadModal", root);
        var card = ThemeUI.CreateRibbonCard("SaveLoadCard", overlay, "SAVE & LOAD", new Vector2(780f, 580f), 300f, () => ui.CloseAllModals());
        var ribbonTitle = card.Find("RibbonHeader/RibbonTitle").GetComponent<TMP_Text>();

        var rows = new List<(TMP_Text title, TMP_Text meta, UnityEngine.UI.Button primaryBtn, TMP_Text primaryLbl, UnityEngine.UI.Button delBtn)>();
        float startY = -88f;
        for (int i = 0; i < GameProgressManager.TotalSlots; i++)
        {
            int slotIdx = i;
            var row = ThemeUI.CreateCard($"SaveSlot_{i}", card, new Vector2(0.5f, 1f), new Vector2(0f, startY - i * 106f), new Vector2(700f, 94f), true);
            row.pivot = new Vector2(0.5f, 1f);

            var badge = ThemeUI.CreateCircleBadge("IconBg", row, i == 0 ? ThemeUI.Colors.GoldBanner : ThemeUI.Colors.GreenRibbon,
                new Vector2(0f, 0.5f), new Vector2(18f, 0f), 54f);
            badge.rectTransform.pivot = new Vector2(0f, 0.5f);
            ThemeUI.CreateIcon("SaveIcon", badge.transform, ThemeIcons.IconKind.Save, ThemeUI.Colors.TextWhite,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));

            var titleLbl = ThemeUI.CreateLabel("SlotTitle", row, "", 19f, FontStyles.Bold, ThemeUI.ActiveTextColor,
                TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(88f, -14f), new Vector2(360f, 28f));
            titleLbl.rectTransform.pivot = new Vector2(0f, 1f);

            var metaLbl = ThemeUI.CreateLabel("SlotMeta", row, "", 15f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
                TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(88f, -46f), new Vector2(360f, 38f));
            metaLbl.rectTransform.pivot = new Vector2(0f, 1f);

            var primaryBtn = ThemeUI.CreateGlossyButton("PrimaryAction", row, "SIMPAN", new Vector2(1f, 0.5f), new Vector2(-82f, 0f),
                new Vector2(140f, 46f), ThemeUI.ButtonRole.Primary, null, 17f);
            primaryBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            var delBtn = ThemeUI.CreateIconButton("DeleteSlot", row, ThemeIcons.IconKind.Cross, new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), 46f, ThemeUI.ButtonRole.Danger, null, ThemeUI.Colors.TextWhite, 0.45f);
            delBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            rows.Add((titleLbl, metaLbl, primaryBtn, primaryBtn.GetComponentInChildren<TMP_Text>(), delBtn));
        }

        ui.refreshSaveLoadUI = isSaveMode =>
        {
            ribbonTitle.text = isSaveMode ? "SIMPAN GAME" : "MUAT GAME";
            var pm = GameProgressManager.Instance;
            if (pm == null) return;

            for (int i = 0; i < GameProgressManager.TotalSlots; i++)
            {
                int slotIdx = i;
                var data = pm.ReadSaveSlot(i);
                var (titleLbl, metaLbl, primaryBtn, primaryLbl, delBtn) = rows[i];

                string slotTag = i == 0 ? "AUTO-SAVE" : $"SLOT {i}";
                titleLbl.enableWordWrapping = false;
                titleLbl.overflowMode = TextOverflowModes.Ellipsis;
                if (data.exists)
                {
                    string displaySlotName = (data.slotName ?? "").Trim();
                    if (i == 0)
                    {
                        if (displaySlotName.StartsWith("Auto-Save · ", StringComparison.OrdinalIgnoreCase))
                            displaySlotName = displaySlotName.Substring("Auto-Save · ".Length).Trim();
                        else if (displaySlotName.StartsWith("Auto-Save", StringComparison.OrdinalIgnoreCase))
                            displaySlotName = displaySlotName.Substring("Auto-Save".Length).Trim(' ', '·', '-', ':');
                    }
                    titleLbl.text = string.IsNullOrEmpty(displaySlotName) ? slotTag : $"{slotTag} · {displaySlotName}";
                    metaLbl.text = $"Energi {Mathf.RoundToInt(data.cleanEnergyPercent)}%  ·  {data.ecoCoins} EcoCoin  ·  {FormatTime(data.playTimeSeconds)}  ·  {data.savedAt}";
                }
                else
                {
                    titleLbl.text = $"{slotTag} · Kosong";
                    metaLbl.text = i == 0 ? "Terisi otomatis saat membangun pembangkit." : "Belum ada data tersimpan.";
                }

                primaryBtn.onClick.RemoveAllListeners();
                delBtn.onClick.RemoveAllListeners();

                if (isSaveMode)
                {
                    primaryBtn.interactable = i != 0; // Auto-save is automatic
                    primaryLbl.text = i == 0 ? "AUTO" : (data.exists ? "TIMPA" : "SIMPAN");
                    primaryBtn.onClick.AddListener(() =>
                    {
                        if (data.exists)
                        {
                            ui.ShowConfirm("Yakin Timpa?", $"Timpa data tersimpan di Slot {slotIdx}?", () =>
                            {
                                pm.SaveToSlot(slotIdx);
                                ui.refreshSaveLoadUI?.Invoke(true);
                            });
                        }
                        else
                        {
                            pm.SaveToSlot(slotIdx);
                            ui.refreshSaveLoadUI?.Invoke(true);
                        }
                    });
                }
                else
                {
                    primaryBtn.interactable = data.exists;
                    primaryLbl.text = "MUAT";
                    primaryBtn.onClick.AddListener(() =>
                    {
                        if (!HomeScreenManager.IsAtHome)
                        {
                            ui.ShowConfirm("Muat Save?", "Progres saat ini yang belum disimpan akan diganti.", () => pm.LoadFromSlot(slotIdx));
                        }
                        else
                        {
                            pm.LoadFromSlot(slotIdx);
                        }
                    });
                }

                delBtn.interactable = data.exists;
                delBtn.onClick.AddListener(() =>
                {
                    ui.ShowConfirm("Hapus Save?", $"Yakin ingin menghapus data pada {slotTag}?", () =>
                    {
                        pm.DeleteSlot(slotIdx);
                        ui.refreshSaveLoadUI?.Invoke(isSaveMode);
                    });
                });
            }
        };

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== 5. ACHIEVEMENTS MODAL ====================

    public static GameObject BuildAchievementsModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("AchievementsModal", root);
        var card = ThemeUI.CreateRibbonCard("AchCard", overlay, "PENCAPAIAN", new Vector2(780f, 620f), 300f, () => ui.CloseAllModals());

        int filterMode = 0; // 0=Semua, 1=Selesai, 2=Belum
        var summaryLbl = ThemeUI.CreateLabel("AchSummary", card, "0/7 Terbuka", 18f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.MidlineRight, new Vector2(1f, 1f), new Vector2(-42f, -72f), new Vector2(220f, 36f));
        summaryLbl.rectTransform.pivot = new Vector2(1f, 1f);

        string[] filterNames = { "Semua", "Selesai", "Belum" };
        var filterBtns = new UnityEngine.UI.Button[3];
        for (int i = 0; i < 3; i++)
        {
            int f = i;
            filterBtns[i] = ThemeUI.CreateGlossyButton($"Filter_{i}", card, filterNames[i], new Vector2(0f, 1f),
                new Vector2(42f + i * 138f, -68f), new Vector2(128f, 40f), ThemeUI.ButtonRole.Secondary, () =>
                {
                    ui.PlayClick();
                    filterMode = f;
                    ui.refreshAchievementsUI?.Invoke();
                }, 16f);
            filterBtns[i].GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
        }

        ThemeUI.CreateScrollArea("AchScroll", card, new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(700f, 446f), out var content);

        ui.refreshAchievementsUI = () =>
        {
            var pm = GameProgressManager.Instance;
            if (pm == null) return;

            for (int i = 0; i < 3; i++)
            {
                var c = filterBtns[i].colors;
                c.normalColor = i == filterMode ? ThemeUI.Colors.BtnHover : ThemeUI.Colors.BtnSecondaryNormal;
                c.selectedColor = c.normalColor;
                filterBtns[i].colors = c;
            }

            summaryLbl.text = $"{pm.GetUnlockedAchievementCount()}/{GameProgressManager.Achievements.Length} Terbuka";

            for (int i = content.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(content.GetChild(i).gameObject);

            foreach (var def in GameProgressManager.Achievements)
            {
                var st = pm.GetAchievementState(def.id);
                bool unlocked = st != null && st.unlocked;
                if (filterMode == 1 && !unlocked) continue;
                if (filterMode == 2 && unlocked) continue;

                var row = ThemeUI.CreateSlicedBox($"Ach_{def.id}", content, ThemeUI.BannerSprite,
                    unlocked ? ThemeUI.Colors.GoldBanner : ThemeUI.Colors.CreamRow,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(664f, 88f));
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 88f;

                var iconWell = ThemeUI.CreateCard("IconWell", row, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(62f, 62f), false);
                iconWell.pivot = new Vector2(0f, 0.5f);
                var iconKind = (def.isSecret && !unlocked) ? ThemeIcons.IconKind.Lock : def.icon;
                var iconCol = unlocked ? ThemeUI.Colors.GoldBanner : ThemeUI.Colors.TextMuted;
                ThemeUI.CreateIcon("Icon", iconWell, iconKind, iconCol, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));

                string titleStr = (def.isSecret && !unlocked) ? "??? (Rahasia)" : def.Title;
                string descStr = (def.isSecret && !unlocked) ? "Selesaikan tantangan rahasia untuk membuka." : def.Desc;

                Color titleCol = unlocked ? ThemeUI.Colors.TextWhite : ThemeUI.ActiveTextColor;
                Color descCol = unlocked ? ThemeUI.Colors.TextWhite : ThemeUI.Colors.TextMuted;

                var tLbl = ThemeUI.CreateLabel("Title", row, titleStr, 18f, FontStyles.Bold, titleCol,
                    TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(92f, -10f), new Vector2(380f, 26f));
                tLbl.rectTransform.pivot = new Vector2(0f, 1f);

                var dLbl = ThemeUI.CreateLabel("Desc", row, descStr, 14f, FontStyles.Normal, descCol,
                    TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(92f, -38f), new Vector2(380f, 38f));
                dLbl.rectTransform.pivot = new Vector2(0f, 1f);

                int prog = st != null ? st.progress : 0;
                float norm = Mathf.Clamp01((float)prog / Mathf.Max(1, def.target));
                ThemeUI.CreateProgressBar("Prog", row, new Vector2(1f, 0.5f), new Vector2(-18f, -12f), new Vector2(160f, 20f),
                    norm, unlocked ? ThemeUI.Colors.GreenRibbon : ThemeUI.Colors.SolarGold, out _).rectTransform.parent.parent.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

                var pTxt = ThemeUI.CreateLabel("ProgTxt", row, unlocked ? "SELESAI" : $"{prog}/{def.target}", 14f, FontStyles.Bold, titleCol,
                    TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f), new Vector2(-18f, 16f), new Vector2(160f, 24f));
                pTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            }
        };

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== 6. PROFILE & STATS MODAL ====================

    public static GameObject BuildProfileModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("ProfileModal", root);
        var card = ThemeUI.CreateRibbonCard("ProfileCard", overlay, "PROFIL PEMAIN", new Vector2(780f, 600f), 300f, () => ui.CloseAllModals());

        Color[] avatarColors = { ThemeUI.Colors.GreenRibbon, ThemeUI.Colors.SolarGold, ThemeUI.Colors.HydroBlue, ThemeUI.Colors.BtnClicked };
        int chosenAvatar = 0;

        var avatarBadge = ThemeUI.CreateCircleBadge("AvatarBadge", card, avatarColors[0], new Vector2(0f, 1f), new Vector2(44f, -74f), 84f);
        avatarBadge.rectTransform.pivot = new Vector2(0f, 1f);
        ThemeUI.CreateIcon("AvatarIcon", avatarBadge.transform, ThemeIcons.IconKind.User, ThemeUI.Colors.TextWhite,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));

        var nameInput = ThemeUI.CreateInputField("NameInput", card, "Nama Pemain...", false,
            new Vector2(0f, 1f), new Vector2(146f, -76f), new Vector2(320f, 44f));
        nameInput.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

        var rankLbl = ThemeUI.CreateLabel("RankLbl", card, "", 16f, FontStyles.Bold, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(148f, -126f), new Vector2(360f, 28f));
        rankLbl.rectTransform.pivot = new Vector2(0f, 1f);

        for (int i = 0; i < avatarColors.Length; i++)
        {
            int idx = i;
            var ab = ThemeUI.CreateIconButton($"AvColor_{i}", card, ThemeIcons.IconKind.User, new Vector2(1f, 1f),
                new Vector2(-210f + i * 48f, -78f), 40f, ThemeUI.ButtonRole.Secondary, () =>
                {
                    ui.PlayClick();
                    chosenAvatar = idx;
                    GameProgressManager.Instance?.SetPlayerProfile(nameInput.text, chosenAvatar);
                    ui.refreshProfileUI?.Invoke();
                }, ThemeUI.Colors.TextWhite, 0.52f);
            ab.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            var cb = ab.colors;
            cb.normalColor = avatarColors[i];
            cb.selectedColor = avatarColors[i];
            ab.colors = cb;
        }

        nameInput.onEndEdit.AddListener(val =>
        {
            GameProgressManager.Instance?.SetPlayerProfile(val, chosenAvatar);
            ui.refreshProfileUI?.Invoke();
        });

        var statsBox = ThemeUI.CreateCard("StatsBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(692f, 180f), true);
        var statsText = ThemeUI.CreateLabel("StatsText", statsBox, "", 18f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(644f, 148f));
        statsText.lineSpacing = 12f;

        var recordsBox = ThemeUI.CreateCard("RecordsBox", card, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(692f, 174f), true);
        recordsBox.pivot = new Vector2(0.5f, 0f);
        var recordsText = ThemeUI.CreateLabel("RecordsText", recordsBox, "", 16f, FontStyles.Normal, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(644f, 144f));
        recordsText.lineSpacing = 8f;

        ui.refreshProfileUI = () =>
        {
            var pm = GameProgressManager.Instance;
            if (pm == null) return;
            var p = pm.Profile;
            chosenAvatar = Mathf.Clamp(p.avatarIndex, 0, avatarColors.Length - 1);
            avatarBadge.color = avatarColors[chosenAvatar];
            nameInput.SetTextWithoutNotify(p.playerName);
            rankLbl.text = $"Level {pm.GetPlayerLevel()} | {pm.GetPlayerRankTitle()} | {pm.GetTotalStars()}/15 bintang";

            string fastest = p.fastestClearSeconds > 0f ? FormatTime(p.fastestClearSeconds) : "-";
            statsText.text =
                $"<b>STATISTIK PEMAIN</b>\n" +
                $"Total Waktu Bermain: <b>{FormatTime(p.totalPlayTimeSeconds)}</b>     ·     " +
                $"Total EcoCoin: <b>{p.totalCoinsEarned:N0}</b>\n" +
                $"Pembangkit Dibangun: <b>{p.totalBuildsCompleted}</b>     ·     " +
                $"Energy Orb: <b>{p.totalOrbsCollected}</b>\n" +
                $"Transisi Selesai: <b>{p.totalTransitionsCompleted}</b>     ·     " +
                $"Rekor Tercepat: <b>{fastest}</b>";

            var lines = new List<string> { "<b>REKOR PER TAHAP</b>" };
            for (int i = 0; i < GameProgressManager.Stages.Length; i++)
            {
                var st = GameProgressManager.Stages[i];
                var sp = p.stages[i];
                string status = sp.completed
                    ? $"<color=#1C4F12><b>{sp.bestStars}/3 bintang</b> | {FormatTime(sp.bestTimeSeconds)}</color>"
                    : (sp.unlocked ? "Belum selesai" : "<color=#755E38>Terkunci</color>");
                lines.Add($"{i + 1}. {st.Title}  —  {status}");
            }
            recordsText.text = string.Join("\n", lines);
        };

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== 7. UPGRADES MODAL ("UPGRADES" LIKE PNG) ====================

    public static GameObject BuildUpgradesModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("UpgradesModal", root);
        var card = ThemeUI.CreateRibbonCard("UpgradesCard", overlay, "UPGRADES", new Vector2(720f, 560f), 280f, () => ui.CloseAllModals());

        var walletLbl = ThemeUI.CreateLabel("WalletLbl", card, "EcoCoin: 0", 19f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(380f, 32f));
        walletLbl.rectTransform.pivot = new Vector2(0.5f, 1f);

        var rows = new List<(UnityEngine.UI.Image[] segs, UnityEngine.UI.Button buyBtn, TMP_Text costTxt)>();
        float startY = -108f;
        for (int i = 0; i < GameProgressManager.Upgrades.Length; i++)
        {
            int upgId = i;
            var def = GameProgressManager.Upgrades[i];

            var row = ThemeUI.CreateCard($"UpgradeRow_{i}", card, new Vector2(0.5f, 1f), new Vector2(0f, startY - i * 86f),
                new Vector2(640f, 76f), true);
            row.pivot = new Vector2(0.5f, 1f);

            var badge = ThemeUI.CreateCircleBadge("IconBg", row, def.badgeColor, new Vector2(0f, 0.5f), new Vector2(14f, 0f), 50f);
            badge.rectTransform.pivot = new Vector2(0f, 0.5f);
            ThemeUI.CreateIcon("Icon", badge.transform, def.icon, ThemeUI.Colors.TextWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));

            var title = ThemeUI.CreateLabel("Title", row, def.Title, 18f, FontStyles.Bold, ThemeUI.ActiveTextColor,
                TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(78f, -10f), new Vector2(270f, 24f));
            title.rectTransform.pivot = new Vector2(0f, 1f);

            var desc = ThemeUI.CreateLabel("Desc", row, def.Desc, 13f, FontStyles.Normal, ThemeUI.Colors.TextMuted,
                TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(78f, -38f), new Vector2(270f, 28f));
            desc.rectTransform.pivot = new Vector2(0f, 1f);

            var segs = ThemeUI.CreateSegmentedBar("Segs", row, new Vector2(1f, 0.5f), new Vector2(-156f, 0f),
                new Vector2(138f, 24f), 3, 6f, 0, def.badgeColor, ThemeUI.Colors.CreamDeep);
            segs[0].transform.parent.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            var buyBtn = ThemeUI.CreateGlossyButton("BuyBtn", row, "+ 120", new Vector2(1f, 0.5f), new Vector2(-14f, 0f),
                new Vector2(124f, 44f), ThemeUI.ButtonRole.Primary, () =>
                {
                    if (GameProgressManager.Instance != null && GameProgressManager.Instance.TryBuyUpgrade(upgId))
                    {
                        ui.PlayClick();
                        ui.refreshUpgradesUI?.Invoke();
                    }
                }, 17f);
            buyBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            rows.Add((segs, buyBtn, buyBtn.GetComponentInChildren<TMP_Text>()));
        }

        // Bottom Check & Close buttons matching PNG
        ThemeUI.CreateIconButton("ConfirmBtn", card, ThemeIcons.IconKind.Check, new Vector2(0.5f, 0f),
            new Vector2(-46f, 24f), 58f, ThemeUI.ButtonRole.Primary, () => ui.CloseAllModals()).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        ThemeUI.CreateIconButton("CancelBtn", card, ThemeIcons.IconKind.Cross, new Vector2(0.5f, 0f),
            new Vector2(46f, 24f), 58f, ThemeUI.ButtonRole.Danger, () => ui.CloseAllModals()).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        ui.refreshUpgradesUI = () =>
        {
            var pm = GameProgressManager.Instance;
            var tm = TycoonManager.Instance;
            if (pm == null || tm == null) return;
            walletLbl.text = $"Saldo: <b>{tm.ecoCoins:N0} EcoCoin</b>";

            for (int i = 0; i < rows.Count; i++)
            {
                int lv = pm.GetUpgradeLevel(i);
                int nextCost = pm.GetUpgradeNextCost(i);
                var (segs, buyBtn, costTxt) = rows[i];
                var def = GameProgressManager.Upgrades[i];

                for (int s = 0; s < segs.Length; s++)
                    segs[s].color = s < lv ? def.badgeColor : ThemeUI.Colors.CreamDeep;

                if (nextCost < 0)
                {
                    buyBtn.interactable = false;
                    costTxt.text = "MAX";
                }
                else
                {
                    buyBtn.interactable = tm.ecoCoins >= nextCost;
                    costTxt.text = $"+ {nextCost}";
                }
            }
        };

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== 8. MISSION / QUEST LOG MODAL ====================

    public static GameObject BuildMissionLogModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("MissionLogModal", root);
        var card = ThemeUI.CreateRibbonCard("MissionCard", overlay, "MISI SDG 7", new Vector2(740f, 560f), 280f, () => ui.CloseAllModals());

        ThemeUI.CreateScrollArea("MissionScroll", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(660f, 380f), out var content);

        var closeBtn = ThemeUI.CreateGlossyButton("CloseMissionBtn", card, "TUTUP", new Vector2(0.5f, 0f),
            new Vector2(0f, 24f), new Vector2(240f, 50f), ThemeUI.ButtonRole.Primary, () => ui.CloseAllModals(), 19f);
        closeBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        ui.refreshMissionLogUI = () =>
        {
            for (int i = content.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(content.GetChild(i).gameObject);

            var pads = new List<TycoonBuyPad>();
            foreach (var p in Resources.FindObjectsOfTypeAll<TycoonBuyPad>())
            {
                if (p != null && p.gameObject.scene.IsValid()) pads.Add(p);
            }
            pads.Sort((a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));

            foreach (var pad in pads)
            {
                bool done = pad.IsPurchased;
                bool active = !done && pad.gameObject.activeSelf;

                var row = ThemeUI.CreateCard($"Quest_{pad.name}", content, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(624f, 84f), false);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;

                Color badgeCol = done ? ThemeUI.Colors.GreenRibbon : (active ? ThemeUI.Colors.GoldBanner : ThemeUI.Colors.BtnDisabled);
                var iconKind = done ? ThemeIcons.IconKind.Check : (active ? ThemeIcons.IconKind.Bolt : ThemeIcons.IconKind.Lock);
                var badge = ThemeUI.CreateCircleBadge("Badge", row, badgeCol, new Vector2(0f, 0.5f), new Vector2(14f, 0f), 48f);
                badge.rectTransform.pivot = new Vector2(0f, 0.5f);
                ThemeUI.CreateIcon("Icon", badge.transform, iconKind, ThemeUI.Colors.TextWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));

                string stateTag = done ? "<color=#1C4F12>SELESAI</color>" : (active ? "<color=#9A5800>AKTIF SEKARANG</color>" : "<color=#755E38>TERKUNCI</color>");
                var title = ThemeUI.CreateLabel("Title", row, $"{pad.buildTitle}  ·  {stateTag}", 17f, FontStyles.Bold, ThemeUI.ActiveTextColor,
                    TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(76f, -12f), new Vector2(530f, 26f));
                title.rectTransform.pivot = new Vector2(0f, 1f);

                var info = ThemeUI.CreateLabel("Info", row,
                    $"Biaya: {pad.EffectiveCost} EcoCoin   ·   +{pad.incomeBonus}/2dtk   ·   +{Mathf.RoundToInt(pad.cleanEnergyBonus)}% Energi Bersih",
                    15f, FontStyles.Normal, ThemeUI.Colors.TextMuted, TextAlignmentOptions.TopLeft,
                    new Vector2(0f, 1f), new Vector2(76f, -44f), new Vector2(530f, 26f));
                info.rectTransform.pivot = new Vector2(0f, 1f);
            }
        };

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== 9. CREDITS MODAL ====================

    public static GameObject BuildCreditsModal(FeatureUIManager ui, Transform root)
    {
        var overlay = ThemeUI.CreateOverlay("CreditsModal", root);
        var card = ThemeUI.CreateRibbonCard("CreditsCard", overlay, "KREDIT", new Vector2(680f, 480f), 260f, () => ui.CloseAllModals());

        var body = ThemeUI.CreateCard("CreditsBody", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(600f, 290f), true);
        ThemeUI.CreateLabel("CreditsText", body,
            "<b>ENERGI BERSIH QUEST</b>\n" +
            "Game Edukasi SDG 7: Energi Bersih dan Terjangkau\n\n" +
            "<b>Fitur & Teknologi:</b>\n" +
            "• Simulasi Tycoon & Eksplorasi Pulau 3D\n" +
            "• Data Cuaca Realtime via Open-Meteo API\n" +
            "• Sistem Save/Load JSON, Pencapaian & Upgrade Hijau\n" +
            "• Font: Plus Jakarta Sans",
            18f, FontStyles.Normal, ThemeUI.ActiveTextColor, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 250f)).lineSpacing = 8f;

        var okBtn = ThemeUI.CreateGlossyButton("CloseCreditsBtn", card, "TUTUP", new Vector2(0.5f, 0f),
            new Vector2(0f, 26f), new Vector2(240f, 52f), ThemeUI.ButtonRole.Primary, () => ui.CloseAllModals(), 19f);
        okBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    // ==================== SHARED FORM BUILDERS ====================

    static RectTransform CreateTabContainer(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    static UnityEngine.UI.Slider AddSliderRow(Transform parent, string label, float min, float max, bool whole,
        ref float y, out TMP_Text valueLbl, Action<float> onChanged)
    {
        var lbl = ThemeUI.CreateLabel("Lbl_" + label, parent, label, 18f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(28f, y), new Vector2(260f, 36f));
        lbl.rectTransform.pivot = new Vector2(0f, 0.5f);

        var slider = ThemeUI.CreateThemedSlider("Slider_" + label, parent, min, max, whole,
            new Vector2(0f, 1f), new Vector2(310f, y), new Vector2(340f, 20f), ThemeUI.Colors.GreenRibbon);
        slider.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);

        valueLbl = ThemeUI.CreateLabel("Val_" + label, parent, "", 17f, FontStyles.Bold, ThemeUI.Colors.TextMuted,
            TextAlignmentOptions.MidlineRight, new Vector2(1f, 1f), new Vector2(-28f, y), new Vector2(100f, 36f));
        valueLbl.rectTransform.pivot = new Vector2(1f, 0.5f);

        var capturedLbl = valueLbl;
        slider.onValueChanged.AddListener(v =>
        {
            onChanged?.Invoke(v);
            if (max <= 1.35f)
                capturedLbl.text = $"{Mathf.RoundToInt(v * 100)}%";
            else if (whole)
                capturedLbl.text = $"{Mathf.RoundToInt(v)}°";
            else
                capturedLbl.text = v.ToString("0.0");
        });

        y -= 54f;
        return slider;
    }

    static UnityEngine.UI.Toggle AddToggleRow(Transform parent, string label, ref float y, Action<bool> onChanged)
    {
        var lbl = ThemeUI.CreateLabel("Lbl_" + label, parent, label, 18f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(28f, y), new Vector2(480f, 36f));
        lbl.rectTransform.pivot = new Vector2(0f, 0.5f);

        var tg = ThemeUI.CreatePillToggle("Toggle_" + label, parent, new Vector2(1f, 1f), new Vector2(-28f, y), new Vector2(96f, 38f));
        tg.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
        tg.onValueChanged.AddListener(v => onChanged?.Invoke(v));

        y -= 54f;
        return tg;
    }

    static TMP_Text AddStepperRow(Transform parent, string label, ref float y, Action onPrev, Action onNext)
    {
        var lbl = ThemeUI.CreateLabel("Lbl_" + label, parent, label, 18f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(28f, y), new Vector2(260f, 38f));
        lbl.rectTransform.pivot = new Vector2(0f, 0.5f);

        var prev = ThemeUI.CreateGlossyButton("Prev_" + label, parent, "<", new Vector2(1f, 1f), new Vector2(-248f, y),
            new Vector2(44f, 38f), ThemeUI.ButtonRole.Secondary, () => onPrev?.Invoke(), 18f);
        prev.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

        var val = ThemeUI.CreateLabel("Val_" + label, parent, "-", 17f, FontStyles.Bold, ThemeUI.ActiveTextColor,
            TextAlignmentOptions.Center, new Vector2(1f, 1f), new Vector2(-78f, y), new Vector2(166f, 38f));
        val.rectTransform.pivot = new Vector2(1f, 0.5f);

        var next = ThemeUI.CreateGlossyButton("Next_" + label, parent, ">", new Vector2(1f, 1f), new Vector2(-28f, y),
            new Vector2(44f, 38f), ThemeUI.ButtonRole.Secondary, () => onNext?.Invoke(), 18f);
        next.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

        y -= 54f;
        return val;
    }

    static int QualityPresetLevel(int preset)
    {
        int last = Mathf.Max(0, QualitySettings.names.Length - 1);
        return preset == 0 ? Mathf.Min(1, last) : (preset == 1 ? (last + 1) / 2 : last);
    }

    static int GetCurrentQualityPreset()
    {
        int level = GameSettings.Quality;
        int best = 0;
        for (int i = 1; i < 3; i++)
            if (Mathf.Abs(QualityPresetLevel(i) - level) < Mathf.Abs(QualityPresetLevel(best) - level)) best = i;
        return best;
    }

    static void CycleFps(int dir)
    {
        int cur = Array.IndexOf(FpsOptions, GameSettings.TargetFps);
        if (cur < 0) cur = 1;
        cur = (cur + dir + FpsOptions.Length) % FpsOptions.Length;
        GameSettings.TargetFps = FpsOptions[cur];
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int mins = total / 60;
        int secs = total % 60;
        return $"{mins:00}:{secs:00}";
    }

    // Small helper component for listening to the next key press when rebinding controls
    private class KeyRebindCapture : MonoBehaviour
    {
        private Action<KeyCode> callback;
        private Action onCancel;

        public void BeginCapture(Action<KeyCode> onCaptured, Action onCancelled = null)
        {
            callback = onCaptured;
            onCancel = onCancelled;
        }

        void Update()
        {
            if (callback == null || !Input.anyKeyDown) return;
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
            {
                if (k == KeyCode.None || k >= KeyCode.Mouse0) continue;
                if (Input.GetKeyDown(k))
                {
                    var cb = callback;
                    var cancel = onCancel;
                    callback = null;
                    onCancel = null;
                    if (k != KeyCode.Escape) cb?.Invoke(k);
                    else cancel?.Invoke();
                    break;
                }
            }
        }
    }
}
