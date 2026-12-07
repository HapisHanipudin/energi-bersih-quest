using UnityEditor;
using UnityEngine;

// Assigns the synthesized clips in Assets/Audio to every gameplay hook and
// creates looping ambient + music sources on the GameManager.
public static class AudioWiring
{
    const string Dir = "Assets/Audio/";

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + name + ".wav");

    [MenuItem("Tools/Energi Bersih Quest/Wire Audio")]
    public static void Wire()
    {
        var tm = Object.FindObjectOfType<TycoonManager>(true);
        if (tm == null) { Debug.LogError("TycoonManager not found."); return; }

        if (tm.sfxSource == null) tm.sfxSource = tm.gameObject.AddComponent<AudioSource>();
        tm.sfxSource.playOnAwake = false;
        tm.sfxSource.spatialBlend = 0f;
        tm.victoryClip = Clip("sfx_victory");
        tm.ambientSource = Loop(tm.transform, "Ambient_Audio", Clip("amb_island_loop"), 0.6f, false);
        tm.musicSource = Loop(tm.transform, "Music_Audio", Clip("music_island_loop"), 0.45f, true);
        EditorUtility.SetDirty(tm);

        foreach (var pad in Object.FindObjectsOfType<TycoonBuyPad>(true))
        {
            bool final = pad.smokeToDisable != null && pad.smokeToDisable.Length > 0;
            pad.purchaseClip = Clip(final ? "sfx_shutdown" : "sfx_purchase");
            pad.denyClip = Clip("sfx_deny");
            EditorUtility.SetDirty(pad);
        }
        foreach (var c in Object.FindObjectsOfType<EnergyCollectorPad>(true)) { c.collectClip = Clip("sfx_collect"); EditorUtility.SetDirty(c); }
        foreach (var o in Object.FindObjectsOfType<EnergyOrbPickup>(true)) { o.pickupClip = Clip("sfx_orb_pickup"); EditorUtility.SetDirty(o); }
        foreach (var p in Object.FindObjectsOfType<PlayerController>(true))
        {
            p.footstepClips = new[] { Clip("sfx_step_1"), Clip("sfx_step_2"), Clip("sfx_step_3"), Clip("sfx_step_4") };
            EditorUtility.SetDirty(p);
        }

        // Long loops stream from disk instead of sitting decompressed in memory.
        foreach (var n in new[] { "amb_island_loop", "music_island_loop" })
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(Dir + n + ".wav");
            var s = imp.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.Streaming)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(tm.gameObject.scene);
        Debug.Log("[Energi Bersih Quest] Audio wired.");
    }

    static AudioSource Loop(Transform parent, string name, AudioClip clip, float volume, bool keepPlayingWhenPaused)
    {
        var t = parent.Find(name);
        var go = t != null ? t.gameObject : new GameObject(name);
        go.transform.SetParent(parent, false);
        var src = go.GetComponent<AudioSource>();
        if (src == null) src = go.AddComponent<AudioSource>();
        src.clip = clip; src.loop = true; src.playOnAwake = true; src.volume = volume;
        src.spatialBlend = 0f; src.ignoreListenerPause = keepPlayingWhenPaused;
        return src;
    }
}
