using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Splash + loading dari Figma (SeaQuestIntro.cs):
/// - pengaturan impor gambar Resources/Intro (dibuat Tools/make_intro_sprites.js dari SVG Figma)
/// - font Fredoka (Google Fonts, OFL) untuk teks splash/loading
/// - render pratinjau ke Builds/Intro_*.png
/// Menu: SeaQuest → Pasang Font Splash (Fredoka), SeaQuest → Render Pratinjau Splash.
/// Tidak mengubah scene apa pun.
/// </summary>
public class SeaQuestIntroSetup : AssetPostprocessor
{
    private const string IntroFolder = "Assets/_Project/Resources/Intro/";

    // pinggir 9-slice (piksel, gambar dirender 3x)
    private static readonly System.Collections.Generic.Dictionary<string, int> Borders =
        new System.Collections.Generic.Dictionary<string, int>
        {
            { "kartu_tips", 62 }, { "bar_latar", 36 }, { "bar_isi", 27 }, { "bar_kilau", 6 },
            { "tombol_mulai", 73 }, { "lencana_ar", 38 },
        };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(IntroFolder)) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.spritePixelsPerUnit = 100f;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        // gradasi halus tanpa pita warna
        ti.textureCompression = name == "intro_gradasi" ? TextureImporterCompression.Uncompressed
            : TextureImporterCompression.CompressedHQ;
        if (Borders.TryGetValue(name, out int b)) ti.spriteBorder = new Vector4(b, b, b, b);
    }

    // ------------------------------------------------------------------ font

    private static readonly (string source, string asset)[] Fonts =
    {
        ("Assets/_Project/Fonts/Fredoka-Bold.ttf", "Assets/_Project/Resources/Fonts/FredokaBold.asset"),
        ("Assets/_Project/Fonts/Fredoka-Medium.ttf", "Assets/_Project/Resources/Fonts/FredokaMedium.asset"),
    };

    [MenuItem("SeaQuest/Pasang Font Splash (Fredoka)")]
    public static void MakeFonts()
    {
        AssetDatabase.ImportAsset(IntroFolder.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        foreach (var (source, path) in Fonts)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) continue;
            AssetDatabase.ImportAsset(source);
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(Path.GetFullPath(source), 0, 72, 9,
                GlyphRenderMode.SDFAA, 1024, 1024);
            if (font == null) throw new System.Exception("Font gagal dibuat: " + source);
            var chars = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) chars.Append(c);
            for (char c = ' '; c <= 'ÿ'; c++) chars.Append(c);
            chars.Append("–—‘’“”•…·");
            font.TryAddCharacters(chars.ToString(), out string missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            string name = Path.GetFileNameWithoutExtension(path);
            font.name = name;
            AssetDatabase.CreateAsset(font, path);
            font.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            Debug.Log($"[SeaQuest] Font {name}: huruf tidak ada {missing?.Length ?? 0}");
        }
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ uji Play mode (batch)

    private static double _testStart, _lastLog;
    private static int _phase;
    private const string TestFlag = "SeaQuest.UjiIntro";

    // Masuk Play me-reload domain, jadi pendaftaran Tick dipasang ulang dari tanda sesi.
    [InitializeOnLoadMethod]
    private static void Resume()
    {
        if (SessionState.GetBool(TestFlag, false)) EditorApplication.update += Tick;
    }

    /// <summary>
    /// Batch mode (tanpa -quit): buka MainMenu, Play, tunggu logo Telkom, ketuk splash, tunggu loading
    /// selesai, lalu cek tombol menu berbunyi dan transisi ke Jelajah. Hasil di log "[UjiIntro]".
    /// </summary>
    public static void BatchPlayTest()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
        _phase = 0;
        SessionState.SetBool(TestFlag, true);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;
        if (_phase == 0) { _testStart = now; _phase = 1; Log("Play dimulai"); }
        double t = now - _testStart;
        var intro = Object.FindFirstObjectByType<SeaQuestIntro>();

        if (_phase == 1 && t > 1.0)
        {
            Log($"Telkom tampil={TelkomSplash.Showing}, intro ada={intro != null}");
            _phase = 2;
        }
        else if (_phase == 2 && !TelkomSplash.Showing && t > 3.5)
        {
            Log("Telkom selesai, mengetuk splash");
            Call(intro, "OnTapStart");
            _phase = 3;
        }
        else if (_phase == 3)
        {
            if (intro == null)
            {
                Log($"Intro selesai dan hilang pada {t:0.0} dtk; scene aktif {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
                _phase = 4;
            }
            else if (t - _lastLog > 0.25)
            {
                _lastLog = t;
                var detail = Field<TMP_Text>(intro, "_detail");
                Log($"{t:0.0} dtk: progres asli {Field<float>(intro, "_realProgress"):0.00}, tampil {Field<float>(intro, "_shownProgress"):0.00}, \"{detail?.text}\"");
            }
            if (t > 40) { Log("GAGAL: intro tidak selesai dalam 40 dtk"); Finish(1); }
        }
        else if (_phase == 4)
        {
            var sfx = Object.FindFirstObjectByType<Sfx>();
            Log($"Klip suara: pop={Field<AudioClip>(sfx, "_pop") != null}, blub={Field<AudioClip>(sfx, "_blub") != null}");
            NavigationManager.Instance.Push(SceneNames.EXPLORE);
            _phase = 5;
        }
        else if (_phase == 5 && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneNames.EXPLORE)
        {
            Log("Transisi ke Explore berhasil (bunyi blub dipanggil di BubbleTransition.Cover)");
            Finish(0);
        }
        else if (t > 60) { Log("GAGAL: waktu habis di fase " + _phase); Finish(1); }
    }

    private static void Finish(int code)
    {
        EditorApplication.update -= Tick;
        SessionState.EraseBool(TestFlag);
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(code);
    }

    private static void Log(string msg) => Debug.Log("[UjiIntro] " + msg);

    private static void Call(object target, string method) =>
        target?.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.Invoke(target, null);

    private static T Field<T>(object target, string name)
    {
        if (target == null) return default;
        var f = target.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return f != null ? (T)f.GetValue(target) : default;
    }

    // ------------------------------------------------------------------ pratinjau

    /// <summary>Batch mode: font + pratinjau.</summary>
    public static void BatchSetup()
    {
        MakeFonts();
        RenderPreviews();
    }

    [MenuItem("SeaQuest/Render Pratinjau Splash")]
    public static void RenderPreviews()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[SeaQuest] Hentikan Play dulu."); return; }
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string current = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;

        Render("Intro_Splash", 1080, 2400, i => i.PreviewSplash());
        Render("Intro_Loading", 1080, 2400, i => i.PreviewLoading(0.65f, "Memuat model 3D  ·  6 / 9"));
        Render("Intro_Splash_16x9", 1080, 1920, i => i.PreviewSplash());
        Render("Intro_Loading_16x9", 1080, 1920, i => i.PreviewLoading(0.3f, "Memuat model 3D  ·  2 / 9"));

        if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
    }

    private static void Render(string label, int w, int h, System.Action<SeaQuestIntro> setup)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SeaQuestIntro intro = SeaQuestIntro.Build();
        setup(intro);

        var camGo = new GameObject("Kamera Pratinjau", typeof(Camera));
        Camera cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        var rtex = new RenderTexture(w, h, 24);
        cam.targetTexture = rtex;
        cam.aspect = w / (float)h;

        var canvas = intro.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        for (int i = 0; i < 3; i++)
        {
            Canvas.ForceUpdateCanvases();
            intro.GetComponent<CanvasScaler>().SendMessage("Handle", SendMessageOptions.DontRequireReceiver);
            foreach (var rt in intro.GetComponentsInChildren<RectTransform>())
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            foreach (var t in intro.GetComponentsInChildren<TMP_Text>())
                t.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();
            cam.Render();
        }

        RenderTexture.active = rtex;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        Directory.CreateDirectory("Builds");
        File.WriteAllBytes($"Builds/{label}.png", tex.EncodeToPNG());
        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Debug.Log($"[SeaQuest] Pratinjau: Builds/{label}.png");
    }
}
