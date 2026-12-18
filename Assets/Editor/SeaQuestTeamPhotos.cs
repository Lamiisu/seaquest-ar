using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SeaQuest → Pasang Foto Tim (About Us): memasang foto bulat di Assets/_Project/Art/Tim ke avatar
/// tiap anggota di layar About Us (MainMenu). Foto dibuat oleh Tools/make_team_avatars.py.
/// </summary>
public static class SeaQuestTeamPhotos
{
    private const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";
    private const string Folder = "Assets/_Project/Art/Tim/";

    /// <summary>Nama objek Member_… di scene → nama file foto.</summary>
    public static string PhotoFor(string memberName)
    {
        if (memberName.Contains("Lamis")) return "lamis";
        if (memberName.Contains("Adelia")) return "adel";
        if (memberName.Contains("Veyrani")) return "vey";
        return null;
    }

    public static Sprite LoadPhoto(string memberName)
    {
        string file = PhotoFor(memberName);
        if (file == null) return null;
        string path = Folder + file + ".png";
        if (AssetImporter.GetAtPath(path) is TextureImporter imp &&
            (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 512;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Dipakai juga oleh SeaQuestBuilder saat membuat ulang scene.</summary>
    public static bool Apply(Image avatar, string memberName)
    {
        Sprite s = LoadPhoto(memberName);
        if (s == null) return false;
        avatar.sprite = s;
        avatar.type = Image.Type.Simple;
        avatar.preserveAspect = true;
        avatar.color = Color.white;
        return true;
    }

    [MenuItem("SeaQuest/Pasang Foto Tim (About Us)")]
    public static void Install()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        int done = 0;
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("Member_")) continue;
            Transform av = t.Find("Avatar");
            if (av != null && av.TryGetComponent(out Image img) && Apply(img, t.name))
            {
                EditorUtility.SetDirty(img);
                done++;
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Tim] Foto dipasang di {done} anggota About Us.");
    }

    /// <summary>Batch: tulis Builds/About_preview.png tanpa menyimpan perubahan scene.</summary>
    public static void RenderPreview()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Canvas canvas = null;
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == "AboutScreen") { t.gameObject.SetActive(true); canvas = t.GetComponentInParent<Canvas>(true).rootCanvas; }
            if (t.name == "QuitDialog" || t.name == "SettingScreen") t.gameObject.SetActive(false);
        }
        if (canvas == null) { Debug.LogError("[Tim] AboutScreen tidak ditemukan"); return; }
        foreach (var t in canvas.GetComponentsInChildren<RectTransform>(true))
            if (t.parent != null && t.parent.name == "SafeArea" && t.name != "AboutScreen" && !t.name.Contains("Latar")) t.gameObject.SetActive(false);
        var cam = new GameObject("PreviewCam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.35f, 0.6f);
        var rt = new RenderTexture(1080, 1920, 24);
        cam.targetTexture = rt;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
        tex.Apply();
        System.IO.File.WriteAllBytes("Builds/About_preview.png", tex.EncodeToPNG());
        RenderTexture.active = null;
        Debug.Log("[Tim] Pratinjau ditulis ke Builds/About_preview.png");
    }
}
