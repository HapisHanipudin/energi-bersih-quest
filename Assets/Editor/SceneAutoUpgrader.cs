#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SceneAutoUpgrader
{
    private const string MarkerName = "__EBQ_SceneUpgrade_v2";

    static SceneAutoUpgrader()
    {
        EditorApplication.delayCall += TryAutoUpgradeOpenScene;
        EditorSceneManager.sceneOpened += (scene, mode) => TryAutoUpgradeOpenScene();
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += TryAutoUpgradeOpenScene;
        };
    }

    static void TryAutoUpgradeOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || !active.isLoaded) return;
        if (active.name != "VillageTycoon") return;

        // Jalankan otomatis satu kali jika marker v2 belum ada di scene
        if (GameObject.Find(MarkerName) != null) return;

        Debug.Log("[Energi Bersih Quest] Mendeteksi pembaruan aset & fitur baru — menerapkan otomatis ke scene VillageTycoon...");
        ApplyAllUpdatesToOpenScene(saveScene: true);
    }

    [MenuItem("Tools/Energi Bersih Quest/Apply All Updates (New Assets & Features)")]
    public static void ApplyAllUpdatesMenu()
    {
        ApplyAllUpdatesToOpenScene(saveScene: true);
    }

    public static void ApplyAllUpdatesToOpenScene(bool saveScene = true)
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || !active.isLoaded) return;

        // 1. Pastikan nama setiap pembangkit jelas pada struktur & BuyPad
        PowerPlantController.EnsureAllStructuresInitialized();
        UpdateBuyPadTitlesAndHints();

        // 2. Ganti lampu jalan dengan StreetLamp.fbx (rumah desa & plaza jalan utama)
        ModelIntegrator.RestoreStreetLamps();
        ModelIntegrator.ApplyPlazaStreetLamps();

        // 3. Ganti papan tombol kotak dengan Buttons_Cyrcle_1.fbx bulat + glow hijau
        ModelIntegrator.ApplyRoundButtonsToAllPads();

        // 4. Ganti pohon dengan oak 01.fbx baru
        ModelIntegrator.Decorate();

        // 5. Tambahkan model karakter 3D & kamera third-person dari belakang
        ModelIntegrator.UpgradePlayerCharacterAndCamera();

        // 6. Konfigurasi GameManager: Live Location, Live Day/Night, Disaster Event >=50%, & Confetti
        TycoonManager tm = Object.FindObjectOfType<TycoonManager>(true);
        if (tm != null)
        {
            if (tm.GetComponent<DisasterEventManager>() == null)
                tm.gameObject.AddComponent<DisasterEventManager>();
            if (tm.GetComponent<ConfettiCelebration>() == null)
                tm.gameObject.AddComponent<ConfettiCelebration>();

            WeatherService ws = tm.GetComponent<WeatherService>();
            if (ws == null) ws = Object.FindObjectOfType<WeatherService>(true);
            if (ws != null)
            {
                ws.autoDetectUserLocation = true;
                ws.useLiveSystemClock = true;
                ws.timeoutSeconds = 5;
                EditorUtility.SetDirty(ws);
            }
            EditorUtility.SetDirty(tm);
        }

        // 7. Restyle HUD (UI Finish, Live Location/Clock Card, Controls Hint [E], & World Labels)
        if (GameObject.Find("HUD_Canvas") != null)
        {
            HudStyler.Restyle();
        }

        // 8. Pastikan audio tetap terhubung
        AudioWiring.Wire();

        // 9. Tandai marker versi upgrade agar tidak berulang tanpa diminta
        GameObject marker = GameObject.Find(MarkerName);
        if (marker == null)
        {
            marker = new GameObject(MarkerName);
            marker.hideFlags = HideFlags.DontSaveInBuild;
        }

        EditorSceneManager.MarkSceneDirty(active);
        AssetDatabase.SaveAssets();
        if (saveScene && !string.IsNullOrEmpty(active.path))
        {
            EditorSceneManager.SaveScene(active);
        }

        Debug.Log("[Energi Bersih Quest] Semua pembaruan aset & 10 fitur berhasil diterapkan dan disimpan ke scene!");
    }

    static void UpdateBuyPadTitlesAndHints()
    {
        foreach (TycoonBuyPad pad in Object.FindObjectsOfType<TycoonBuyPad>(true))
        {
            if (!pad.gameObject.scene.IsValid()) continue;
            if (pad.name.Contains("Pad_1"))
            {
                pad.buildTitle = "PLTS Panel Surya";
                pad.nextObjectiveHint = "Langkah 2: Ambil EcoCoin di Collector atau Energy Orb, lalu bangun PLTB Turbin Angin di bukit timur!";
            }
            else if (pad.name.Contains("Pad_2"))
            {
                pad.buildTitle = "PLTB Turbin Angin";
                pad.educationFact = "PLTB Turbin Angin memanfaatkan energi kinetik angin di lokasimu secara realtime!";
                pad.nextObjectiveHint = "Langkah 3: Seberangi jembatan sungai barat dan bangun PLTMH Kincir Mikrohidro!";
            }
            else if (pad.name.Contains("Pad_3"))
            {
                pad.buildTitle = "PLTMH Kincir Mikrohidro";
                pad.nextObjectiveHint = "Langkah 4: Bangun Gardu Pintar & Baterai di tenggara! Waspada bencana alam yang dapat merusak pembangkit!";
            }
            else if (pad.name.Contains("Pad_4"))
            {
                pad.buildTitle = "Gardu Pintar & Baterai";
                pad.nextObjectiveHint = "Langkah Final: Kumpulkan 420 EcoCoin lalu nonaktifkan PLTU Batu Bara di barat daya untuk mencapai 100% Energi Bersih!";
            }
            else if (pad.name.Contains("Pad_5"))
            {
                pad.buildTitle = "Matikan PLTU Batu Bara (Final)";
            }

            pad.UpdatePadVisual();
            EditorUtility.SetDirty(pad);
        }
    }
}
#endif
