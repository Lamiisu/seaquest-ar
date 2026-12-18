using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Font judul bergaya game (Lilita One, Google Fonts, lisensi OFL) seperti logo SeaQuest di Figma:
/// huruf tebal, garis tepi biru tua, dan bayangan. Mengganti semua teks yang memakai font "Judul"
/// di MainMenu, ARScan, dan Explore. Judul utama dan logo "SeaQuest" diberi gradasi kuning.
/// Menu: SeaQuest → Pasang Font Judul Game (aman dijalankan berulang).
/// </summary>
public static class SeaQuestTitleFont
{
    private const string Source = "Assets/_Project/Fonts/LilitaOne-Regular.ttf";
    private const string FontPath = "Assets/_Project/Resources/Fonts/JudulGame.asset";
    private const string PlainPath = "Assets/_Project/Resources/Fonts/JudulGame Polos.mat";
    private const string OldPath = "Assets/_Project/Resources/Fonts/Judul.asset";

    private static readonly string[] Scenes =
    {
        "Assets/_Project/Scenes/MainMenu.unity",
        "Assets/_Project/Scenes/ARScan.unity",
        "Assets/_Project/Scenes/Explore.unity",
    };

    [MenuItem("SeaQuest/Pasang Font Judul Game")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[SeaQuest] Hentikan Play dulu."); return; }
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string current = SceneManager.GetActiveScene().path;

        TMP_FontAsset font = MakeFont();
        Material plain = MakePlain(font);
        int total = 0;
        foreach (string scene in Scenes) total += StyleScene(scene, font, plain);
        AssetDatabase.SaveAssets();

        if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
        Debug.Log($"[SeaQuest] Font judul Lilita One terpasang di {total} teks.");
    }

    // ------------------------------------------------------------------ aset font

    private static TMP_FontAsset MakeFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            AssetDatabase.ImportAsset(Source);
            // padding lebih lebar dari font lain supaya garis tepi dan bayangan tidak terpotong
            font = TMP_FontAsset.CreateFontAsset(Path.GetFullPath(Source), 0, 90, 13,
                GlyphRenderMode.SDFAA, 2048, 2048);
            if (font == null) throw new System.Exception("Font gagal dibuat: " + Source);

            var chars = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) chars.Append(c);
            for (char c = ' '; c <= 'ÿ'; c++) chars.Append(c);
            chars.Append("–—‘’“”•…");
            font.TryAddCharacters(chars.ToString(), out string missing);
            Debug.Log($"[SeaQuest] Font JudulGame: {font.faceInfo.familyName}, huruf tidak ada: {missing?.Length ?? 0}");
            font.atlasPopulationMode = AtlasPopulationMode.Static;

            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OldPath);
            if (fallback != null) font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };

            font.name = "JudulGame";
            AssetDatabase.CreateAsset(font, FontPath);
            Texture2D atlas = font.atlasTextures[0];
            atlas.name = "JudulGame Atlas";
            AssetDatabase.AddObjectToAsset(atlas, font);
            font.material.name = "JudulGame Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
        }

        // gaya logo: garis tepi biru tua tebal + bayangan jatuh ke kanan bawah
        Material m = font.material;
        m.shader = Shader.Find("TextMeshPro/Distance Field");
        m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.08f);
        m.SetColor(ShaderUtilities.ID_OutlineColor, Book.Hex("0A2540"));
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.04f, 0.15f, 0.25f, 0.75f));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.35f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.75f);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.3f);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.1f);
        ShaderUtilities.UpdateShaderRatios(m);
        EditorUtility.SetDirty(m);
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    /// <summary>Versi tanpa garis tepi untuk judul berwarna gelap di atas kartu krem.</summary>
    private static Material MakePlain(TMP_FontAsset font)
    {
        var plain = AssetDatabase.LoadAssetAtPath<Material>(PlainPath);
        if (plain == null)
        {
            plain = new Material(font.material) { name = "JudulGame Polos" };
            AssetDatabase.CreateAsset(plain, PlainPath);
        }
        plain.CopyPropertiesFromMaterial(font.material);
        plain.shader = font.material.shader;
        plain.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
        plain.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
        plain.DisableKeyword(ShaderUtilities.Keyword_Underlay);
        ShaderUtilities.UpdateShaderRatios(plain);
        EditorUtility.SetDirty(plain);
        return plain;
    }

    // ------------------------------------------------------------------ scene

    private static int StyleScene(string path, TMP_FontAsset font, Material plain)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OldPath);
        int count = 0;
        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.font != old && text.font != font) continue;
            bool logo = IsLogo(text);
            text.font = font;
            text.fontStyle &= ~FontStyles.Bold;
            text.characterSpacing = 0f;
            if (logo) Book.TitleColors(text);
            text.fontSharedMaterial = !logo && Book.IsDark(text.color) ? plain : font.material;
            EditorUtility.SetDirty(text);
            count++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[SeaQuest] {Path.GetFileNameWithoutExtension(path)}: {count} judul.");
        return count;
    }

    /// <summary>Judul besar di layar utama dan logo "SeaQuest" di Jelajah.</summary>
    private static bool IsLogo(TMP_Text text)
    {
        if (text.text == "SeaQuest") return true;
        if (text.name == "Txt_Title" && text.transform.parent != null && text.transform.parent.name == "MenuScreen") return true;
        return text.name == "Judul";
    }
    // ------------------------------------------------------------------ demo (pratinjau gambar)

    /// <summary>
    /// Untuk batch mode: render pratinjau ke Builds/DemoJudul_*.png (font dipasang lewat menu).
    /// Scene dibuka ulang dan tidak disimpan setelah diubah untuk pratinjau.
    /// </summary>
    public static void BatchDemo()
    {
        // Font sudah terpasang; demo hanya merender pratinjau.
        Preview("MainMenu", "Menu", null);
        Preview("MainMenu", "Keluar", root => Show(root, "QuitDialog"));
        Preview("Explore", "Jelajah", null);
        Preview("ARScan", "Scan", root => Show(root, "InfoCard"));
        Debug.Log("[SeaQuest] Demo judul selesai.");
    }

    [MenuItem("SeaQuest/Render Pratinjau Judul")]
    public static void PreviewAll()
    {
        Preview("MainMenu", "Menu", null);
        Preview("Explore", "Jelajah", null);
        Preview("ARScan", "Scan", root => Show(root, "InfoCard"));
    }

    private static void Show(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
            {
                for (Transform p = t; p != null; p = p.parent) p.gameObject.SetActive(true);
                return;
            }
        Debug.LogWarning("[SeaQuest] Tidak ketemu: " + name);
    }

    private static void Preview(string sceneName, string label, System.Action<Transform> setup)
    {
        EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{sceneName}.unity", OpenSceneMode.Single);
        var camGo = new GameObject("Kamera Pratinjau", typeof(Camera));
        Camera cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Book.Hex("0A5C8F");
        // Sebagian objek UI ada di layer Default (dibuat dari kode), jadi kamera melihat semua layer.
        cam.cullingMask = ~0;
        cam.orthographic = false;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camGo.transform.position = new Vector3(0f, 0f, -10000f); // jauh dari objek 3D di scene

        var rtex = new RenderTexture(1080, 1920, 24);
        cam.targetTexture = rtex;
        cam.aspect = 1080f / 1920f;
        var canvases = new System.Collections.Generic.List<Canvas>();
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
            setup?.Invoke(canvas.transform);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvases.Add(canvas);
        }
        // Tanpa player loop di batch mode, layout dan mesh teks harus dibangun manual.
        for (int i = 0; i < 3; i++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (Canvas canvas in canvases)
            {
                foreach (var scaler in canvas.GetComponentsInChildren<UnityEngine.UI.CanvasScaler>(true))
                    scaler.SendMessage("Handle", SendMessageOptions.DontRequireReceiver);
                foreach (var rt in canvas.GetComponentsInChildren<RectTransform>())
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                foreach (var t in canvas.GetComponentsInChildren<TMP_Text>())
                    t.ForceMeshUpdate(true, true);
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();
        }

        RenderTexture.active = rtex;
        var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        Directory.CreateDirectory("Builds");
        File.WriteAllBytes($"Builds/DemoJudul_{label}.png", tex.EncodeToPNG());
        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Debug.Log($"[SeaQuest] Pratinjau: Builds/DemoJudul_{label}.png");
    }
}
