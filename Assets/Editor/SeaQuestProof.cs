using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SeaQuest → Bukti Semua Halaman: menjalankan app di Play mode, membuka setiap layar lewat tombol aslinya
/// (onClick), lalu menyimpan screenshot 1080x1920 ke Builds/Bukti/. Batch:
/// -batchmode -projectPath . -executeMethod SeaQuestProof.RunBatch   (tanpa -quit; keluar sendiri)
/// Progres buka-kunci di Editor dikembalikan seperti semula setelah selesai.
/// </summary>
[InitializeOnLoad]
public static class SeaQuestProof
{
    private const string ActiveKey = "seaquest.proof.active";
    private const string BatchKey = "seaquest.proof.batch";
    private const string SavedKnownKey = "seaquest.proof.known";
    private const string Out = "Builds/Bukti";
    private const int W = 1080, H = 1920;

    private static readonly List<string> Log = new List<string>();
    private static IEnumerator<float> _steps;
    private static double _wakeAt;
    private static Camera _ui;
    private static RenderTexture _rt;

    static SeaQuestProof()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ActiveKey, false)) Begin();
            if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ActiveKey, false)) Finish();
        };
    }

    [MenuItem("SeaQuest/Bukti Semua Halaman (screenshot)")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) return;
        Directory.CreateDirectory(Out);
        foreach (string f in Directory.GetFiles(Out, "*.png")) File.Delete(f);
        SessionState.SetBool(ActiveKey, true);
        SessionState.SetString(SavedKnownKey, PlayerPrefs.GetString("seaquest.kenal", ""));
        WebContent.ResetKnown();
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Project/Scenes/MainMenu.unity");
        EditorApplication.isPlaying = true;
    }

    public static void RunBatch()
    {
        SessionState.SetBool(BatchKey, true);
        Run();
    }

    private static void Begin()
    {
        Log.Clear();
        _steps = Steps();
        _wakeAt = 0;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _wakeAt) return;
        bool more;
        try { more = _steps.MoveNext(); }
        catch (System.Exception e) { Note("GAGAL: " + e); more = false; }
        if (!more) { EditorApplication.update -= Tick; EditorApplication.isPlaying = false; return; }
        _wakeAt = EditorApplication.timeSinceStartup + _steps.Current;
    }

    private static void Finish()
    {
        SessionState.SetBool(ActiveKey, false);
        PlayerPrefs.SetString("seaquest.kenal", SessionState.GetString(SavedKnownKey, ""));
        PlayerPrefs.Save();
        File.WriteAllLines(Out + "/hasil.txt", Log);
        Debug.Log("[Bukti] Selesai:\n" + string.Join("\n", Log));
        if (SessionState.GetBool(BatchKey, false)) EditorApplication.Exit(0);
    }

    // ------------------------------------------------------------------ urutan halaman

    private static IEnumerator<float> Steps()
    {
        // intro: logo Telkom, splash, bar loading
        for (int i = 0; i < 40 && !TelkomSplash.Showing; i++) yield return 0.05f;
        yield return 0.6f;
        if (TelkomSplash.Showing) Shot("01_logo_telkom");
        for (int i = 0; i < 100 && Object.FindAnyObjectByType<SeaQuestIntro>() == null; i++) yield return 0.1f;
        var intro = Object.FindAnyObjectByType<SeaQuestIntro>();
        for (int i = 0; i < 100 && intro != null && State(intro) != "Splash"; i++) yield return 0.1f;
        yield return 1.5f; // animasi logo dan tombol selesai
        if (intro != null)
        {
            Shot("02_splash");
            Call(intro, "OnTapStart"); // sama dengan mengetuk "Ketuk untuk mulai"
            Note("Ketuk untuk mulai: OK");
            yield return 1.2f;
            if (intro != null) Shot("03_loading");
        }
        for (int i = 0; i < 300 && (Object.FindAnyObjectByType<SeaQuestIntro>() != null || TelkomSplash.Showing); i++) yield return 0.1f;
        yield return 1f;

        var menu = Object.FindAnyObjectByType<MainMenuController>();
        Shot("04_menu_utama");
        Press(Field<Button>(menu, "btnAbout")); yield return 0.8f; Shot("05_about_us");
        Press(Field<Button>(menu, "btnAboutBack")); yield return 0.5f;
        Press(Field<Button>(menu, "btnSetting")); yield return 0.8f; Shot("06_setting");
        Press(Field<Button>(menu, "btnSettingBack")); yield return 0.5f;
        Press(Field<Button>(menu, "btnQuit")); yield return 0.8f; Shot("07_dialog_keluar");
        Press(Field<Button>(menu, "btnStay")); yield return 0.5f;

        // tombol Jelajah di menu → beranda Jelajah, lalu kembali ke menu
        var jelajah = Object.FindAnyObjectByType<MenuExploreButton>();
        if (jelajah != null && jelajah.TryGetComponent(out Button jb))
        {
            Press(jb); yield return 5f;
            var ex = Object.FindAnyObjectByType<ExploreController>();
            if (ex != null)
            {
                Shot("07b_jelajah_dari_menu");
                ex.OnBackPressed(); yield return 5f;
                menu = Object.FindAnyObjectByType<MainMenuController>();
                if (menu != null) { Shot("07c_kembali_ke_menu"); Note("Kembali dari Jelajah ke menu: OK"); }
                else { Note("Kembali dari Jelajah: menu tidak muncul"); yield break; }
            }
            else Note("Tombol Jelajah di menu: Jelajah tidak terbuka");
        }
        else Note("Tombol Jelajah di menu tidak ditemukan");
        Press(Field<Button>(menu, "btnStart")); yield return 5f;

        // layar scan AR (tanpa kamera HP: latar kosong)
        var scan = Object.FindAnyObjectByType<ARScanController>();
        if (scan == null) { Note("Layar scan tidak terbuka"); yield break; }
        Shot("08_scan_ar");
        AnimalDatabase db = AppState.Instance != null ? AppState.Instance.Config.animals : null;
        AnimalInfo first = db != null ? db.animals[0] : null;
        AnimalInfo fifth = db != null && db.animals.Count > 4 ? db.animals[4] : null;
        if (first != null)
        {
            Call(scan, "HandleAnimalFound", first); yield return 1f; Shot("09_scan_kuis_buka_hewan");
            Call(scan, "CloseCard");
        }
        if (fifth != null)
        {
            Call(scan, "HandleAnimalFound", fifth); yield return 1f; Shot("10_scan_hewan_terkunci");
            Call(scan, "CloseCard");
        }
        if (first != null)
        {
            WebContent.MarkKnown(first.id);
            Call(scan, "HandleAnimalFound", first); yield return 1f; Shot("11_scan_kartu_info");
            Press(Field<Button>(scan, "btnLearn")); yield return 5f;
        }

        // Jelajah
        var explore = Object.FindAnyObjectByType<ExploreController>();
        if (explore == null) { Note("Jelajah tidak terbuka"); yield break; }
        yield return 1f;
        Shot("12_jelajah_halaman_hewan_dari_scan");
        explore.ShowHome(); yield return 1f; Shot("13_jelajah_beranda_1_terbuka");
        WebContent data = Field<WebContent>(explore, "_data");
        data.UnlockAll();
        explore.ShowHome(); yield return 1f; Shot("14_jelajah_beranda_semua_terbuka");
        var scroll = Field<ScrollRect>(explore, "_scroll");
        if (scroll != null) { scroll.verticalNormalizedPosition = 0f; yield return 0.6f; Shot("14b_jelajah_beranda_bawah"); scroll.verticalNormalizedPosition = 1f; }
        int n = 15;
        foreach (WebContent.Animal a in data.animals)
        {
            explore.ShowAnimal(a); yield return 1.2f;
            Shot($"{n++}_hewan_{a.id}");
        }
        explore.ShowQuiz(); yield return 1.2f; Shot($"{n++}_kuis");
        explore.ShowMatch(); yield return 1.2f; Shot($"{n++}_cocokkan");
        explore.ShowHome(); yield return 0.5f;
        explore.OnBackPressed(); yield return 5f;
        if (Object.FindAnyObjectByType<MainMenuController>() != null) { Shot($"{n++}_kembali_ke_menu"); Note("Tombol kembali dari Jelajah ke menu: OK"); }
        else if (Object.FindAnyObjectByType<ARScanController>() != null) { Shot($"{n++}_kembali_ke_scan"); Note("Tombol kembali dari Jelajah ke layar scan: OK"); }
        else Note("Tombol kembali dari Jelajah: layar tujuan tidak dikenali");
    }

    // ------------------------------------------------------------------ alat

    private static string State(object o) => o.GetType().GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(o)?.ToString();

    private static void Note(string s) { Log.Add(s); Debug.Log("[Bukti] " + s); }

    private static T Field<T>(object o, string name) where T : class =>
        o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(o) as T;

    private static void Call(object o, string name, params object[] args) =>
        o.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(o, args);

    private static void Press(Button b)
    {
        if (b == null) { Note("Tombol tidak ditemukan"); return; }
        b.onClick.Invoke();
        Note($"Tekan tombol '{b.name}': OK");
    }

    /// <summary>Render kamera scene + semua canvas overlay ke gambar 1080x1920.</summary>
    private static void Shot(string name)
    {
        if (_rt == null) _rt = new RenderTexture(W, H, 24);
        if (_ui == null)
        {
            var go = new GameObject("BuktiCam");
            Object.DontDestroyOnLoad(go);
            _ui = go.AddComponent<Camera>();
            _ui.enabled = false;
        }
        var canvases = new List<Canvas>();
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.isActiveAndEnabled) canvases.Add(c);

        RenderTexture.active = _rt;
        GL.Clear(true, true, new Color(0.02f, 0.1f, 0.2f));
        var cams = new List<Camera>(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None));
        cams.Sort((a, b) => a.depth.CompareTo(b.depth));
        foreach (Camera cam in cams)
        {
            if (cam == _ui || !cam.isActiveAndEnabled || cam.targetTexture != null) continue;
            cam.targetTexture = _rt;
            cam.Render();
            cam.targetTexture = null;
        }
        int mask = 0;
        foreach (Canvas c in canvases)
        {
            mask |= 1 << c.gameObject.layer;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = _ui;
            c.planeDistance = 10f;
        }
        _ui.clearFlags = CameraClearFlags.Depth;
        _ui.cullingMask = mask;
        _ui.targetTexture = _rt;
        Canvas.ForceUpdateCanvases();
        foreach (Canvas c in canvases) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)c.transform);
        Canvas.ForceUpdateCanvases();
        _ui.Render();

        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        RenderTexture.active = _rt;
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        foreach (Canvas c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
        Note("Screenshot " + name);
    }
}
