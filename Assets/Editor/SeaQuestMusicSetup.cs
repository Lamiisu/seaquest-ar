using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Musik latar (Pixabay, lihat Tools/sumber_suara/SUMBER.md):
/// - impor hemat memori: diputar langsung dari file (streaming), dikompresi Vorbis
/// - dipasang ke AppConfig.backgroundMusic (AppState yang memutarnya, ikut pengaturan Musik dan Volume)
/// Menu: SeaQuest → Pasang Musik Latar. Tidak mengubah scene.
/// </summary>
public class SeaQuestMusicSetup : AssetPostprocessor
{
    public const string MusicPath = "Assets/_Project/Audio/musik_giggly_bubbles.mp3";
    private const string ConfigPath = "Assets/_Project/Resources/AppConfig.asset";

    private void OnPreprocessAudio()
    {
        if (assetPath != MusicPath) return;
        var ai = (AudioImporter)assetImporter;
        AudioImporterSampleSettings s = ai.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.5f;
        s.preloadAudioData = false;
        ai.defaultSampleSettings = s;
        ai.loadInBackground = true;
    }

    [MenuItem("SeaQuest/Pasang Musik Latar")]
    public static void Assign()
    {
        AssetDatabase.ImportAsset(MusicPath, ImportAssetOptions.ForceUpdate);
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        var config = AssetDatabase.LoadAssetAtPath<AppConfig>(ConfigPath);
        if (clip == null || config == null)
        {
            Debug.LogError($"[SeaQuest] Musik atau AppConfig tidak ditemukan (musik={clip != null}, config={config != null})");
            return;
        }
        config.backgroundMusic = clip;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SeaQuest] Musik latar dipasang: {clip.name} ({clip.length:0} dtk)");
    }

    // ------------------------------------------------------------------ uji Play mode (batch, tanpa -quit)

    private const string TestFlag = "SeaQuest.UjiMusik";
    private static double _start;
    private static int _phase;
    private static int _telkomFrames, _playedDuringTelkom;

    [InitializeOnLoadMethod]
    private static void Resume()
    {
        if (SessionState.GetBool(TestFlag, false)) EditorApplication.update += Tick;
    }

    public static void BatchPlayTest()
    {
        Assign();
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
        SessionState.SetBool(TestFlag, true);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;
        if (_phase == 0) { _start = now; _phase = 1; }
        double t = now - _start;
        AppState app = AppState.Instance;
        AudioSource music = app != null ? app.GetComponent<AudioSource>() : null;
        if (TelkomSplash.Showing)
        {
            _telkomFrames++;
            if (music != null && music.isPlaying) _playedDuringTelkom++;
        }

        if (_phase == 1 && t > 2)
        {
            Log($"Selama logo Telkom: {_telkomFrames} frame dicek, musik sudah main di {_playedDuringTelkom} frame");
            Log($"Musik: klip={music?.clip?.name}, main={music?.isPlaying}, volume={music?.volume:0.00}, bisu={music?.mute}");
            // buang layar pembuka supaya menu bisa disentuh
            var intro = Object.FindFirstObjectByType<SeaQuestIntro>();
            if (intro != null) Object.Destroy(intro.gameObject);
            Press("Btn_Setting");
            _phase = 2;
        }
        else if (_phase == 2 && t > 3)
        {
            Slider slider = Find<Slider>("Slider_Volume");
            Toggle toggle = Find<Toggle>("Toggle_Music");
            Log($"Setting terbuka: slider aktif={slider != null && slider.isActiveAndEnabled}, toggle aktif={toggle != null && toggle.isActiveAndEnabled}");
            Log("Slider bisa disentuh: " + Reachable(slider != null ? slider.handleRect : null));
            Log("Toggle bisa disentuh: " + Reachable(toggle != null ? (RectTransform)toggle.transform : null));
            if (slider != null) slider.value = 0.25f;
            Log($"Geser volume ke 0.25 → AudioSource.volume={music?.volume:0.00}, tersimpan={PlayerPrefs.GetFloat("music_volume"):0.00}");
            if (toggle != null) toggle.isOn = false;
            Log($"Musik dimatikan → bisu={music?.mute}");
            if (toggle != null) toggle.isOn = true;
            if (slider != null) slider.value = 0.6f;
            Log($"Musik dinyalakan lagi, volume 0.6 → bisu={music?.mute}, volume={music?.volume:0.00}, main={music?.isPlaying}");
            Finish(0);
        }
        else if (t > 30) { Log("GAGAL: waktu habis"); Finish(1); }
    }

    private static void Press(string name)
    {
        Button b = Find<Button>(name);
        Log($"Tekan {name}: ada={b != null}");
        b?.onClick.Invoke();
    }

    /// <summary>Raycast UI di tengah benda: apakah benda paling atas memang bagian dari kontrol itu?</summary>
    private static string Reachable(RectTransform rt)
    {
        if (rt == null) return "tidak ada";
        var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, hits);
        if (hits.Count == 0) return $"TIDAK (tidak ada yang kena di {screen})";
        Selectable owner = rt.GetComponentInParent<Selectable>();
        Selectable hit = hits[0].gameObject.GetComponentInParent<Selectable>();
        return hit == owner ? $"ya ({hits[0].gameObject.name})" : $"TIDAK, tertutup {hits[0].gameObject.name}";
    }

    private static T Find<T>(string name) where T : Component
    {
        foreach (T c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.name == name) return c;
        return null;
    }

    private static void Finish(int code)
    {
        EditorApplication.update -= Tick;
        SessionState.EraseBool(TestFlag);
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(code);
    }

    private static void Log(string msg) => Debug.Log("[UjiMusik] " + msg);
}
