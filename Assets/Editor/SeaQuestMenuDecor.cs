using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Hiasan main menu: ikan dan penyu berenang, rumput laut bergoyang, karang dan
/// bintang laut di pasir, judul mengapung, tombol muncul satu per satu.
/// Sprite ada di Assets/_Project/Art/Menu (dibuat oleh Tools/make_menu_sprites.py).
/// Menu: SeaQuest → Pasang Hiasan Main Menu (aman dijalankan berulang).
/// </summary>
public static class SeaQuestMenuDecor
{
    private const string ArtDir = "Assets/_Project/Art/Menu";
    private const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";

    [MenuItem("SeaQuest/Pasang Hiasan Main Menu")]
    public static void ApplyToScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Apply(canvas.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SeaQuest] Hiasan main menu dipasang.");
    }

    /// <summary>
    /// Pratinjau statis ke Builds/MenuPreview.png (1080x1920). Hewan yang berenang
    /// dipindah ke dalam layar dulu, karena posisi awalnya di luar layar.
    /// Scene tidak disimpan.
    /// </summary>
    [MenuItem("SeaQuest/Render Pratinjau Main Menu")]
    public static void RenderPreview()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Camera cam = Object.FindFirstObjectByType<Camera>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;

        Vector2[] onScreen = { new Vector2(-180f, 140f), new Vector2(380f, -200f), new Vector2(-300f, -620f), new Vector2(230f, 820f) };
        int i = 0;
        foreach (var s in canvas.GetComponentsInChildren<SwimAcross>(true))
        {
            var rt = (RectTransform)s.transform;
            rt.anchoredPosition = onScreen[i++ % onScreen.Length];
        }

        var rtex = new RenderTexture(1080, 1920, 24);
        cam.targetTexture = rtex;
        cam.aspect = 1080f / 1920f;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        Canvas.ForceUpdateCanvases();
        cam.Render();

        RenderTexture.active = rtex;
        var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        System.IO.Directory.CreateDirectory("Builds");
        System.IO.File.WriteAllBytes("Builds/MenuPreview.png", tex.EncodeToPNG());
        cam.targetTexture = null;
        Debug.Log("[SeaQuest] Pratinjau main menu: Builds/MenuPreview.png");
    }

    /// <summary>Dipanggil juga dari SeaQuestBuilder setelah MainMenu dibuat.</summary>
    public static void Apply(Transform canvas)
    {
        ImportSprites();

        Transform old = canvas.Find("Decor");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var decor = new GameObject("Decor", typeof(RectTransform)).GetComponent<RectTransform>();
        decor.SetParent(canvas, false);
        decor.anchorMin = Vector2.zero;
        decor.anchorMax = Vector2.one;
        decor.offsetMin = decor.offsetMax = Vector2.zero;
        Transform safe = canvas.Find("SafeArea");
        decor.SetSiblingIndex(safe != null ? safe.GetSiblingIndex() : canvas.childCount - 1);

        // Tanaman dan karang menempel di pasir (jangkar bawah layar)
        Ground(decor, "Seaweed_L1", "seaweed", new Vector2(-470f, 40f), 1.0f, sway: 7f, speed: 1.1f);
        Ground(decor, "Seaweed_L2", "seaweed", new Vector2(-385f, 70f), 0.75f, sway: 9f, speed: 1.4f);
        Ground(decor, "Coral_L", "coral", new Vector2(-230f, 60f), 0.6f, sway: 1.5f, speed: 0.8f);
        Ground(decor, "Coral_R", "coral", new Vector2(330f, 50f), 0.9f, sway: 2f, speed: 0.7f);
        Ground(decor, "Seaweed_R1", "seaweed", new Vector2(480f, 30f), 0.9f, sway: 8f, speed: 1.2f);
        Ground(decor, "Seaweed_R2", "seaweed", new Vector2(415f, 80f), 0.6f, sway: 10f, speed: 1.6f);

        RectTransform star = Sprite(decor, "Starfish", "starfish", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-60f, 120f), 0.7f);
        star.localRotation = Quaternion.Euler(0f, 0f, 12f);
        Sway(star.gameObject, angle: 0f, moveY: 0f, pulse: 0.06f, speed: 2f);

        // Hewan yang berenang (sprite menghadap kanan)
        Swimmer(decor, "Fish_Badut", "fish_badut", new Vector2(-700f, 140f), 0.7f, 130f, true, 0f, new Vector2(80f, 200f));
        Swimmer(decor, "Fish_Kupu", "fish_kupu", new Vector2(700f, -200f), 0.55f, 95f, false, 1.5f, new Vector2(-380f, -60f));
        Swimmer(decor, "Fish_Kakatua", "fish_kakatua", new Vector2(-700f, -620f), 0.65f, 110f, true, 4f, new Vector2(-680f, -560f));
        Swimmer(decor, "Penyu", "penyu", new Vector2(750f, 820f), 0.75f, 60f, false, 2.5f, new Vector2(780f, 860f));

        Transform menu = canvas.Find("SafeArea/MenuScreen");
        if (menu != null)
        {
            Transform title = menu.Find("Txt_Title");
            if (title != null) Sway(title.gameObject, angle: 1.5f, moveY: 14f, pulse: 0f, speed: 1.3f);
            Transform buttons = menu.Find("Buttons");
            if (buttons != null && buttons.GetComponent<PopInChildren>() == null)
                buttons.gameObject.AddComponent<PopInChildren>();
        }
    }

    private static void Ground(RectTransform parent, string name, string sprite, Vector2 pos, float scale, float sway, float speed)
    {
        RectTransform rt = Sprite(parent, name, sprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, scale);
        Sway(rt.gameObject, angle: sway, moveY: 0f, pulse: 0f, speed: speed);
    }

    private static void Swimmer(RectTransform parent, string name, string sprite, Vector2 pos, float scale, float speed, bool toRight, float delay, Vector2 yRange)
    {
        RectTransform rt = Sprite(parent, name, sprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, scale);
        var s = rt.gameObject.AddComponent<SwimAcross>();
        var so = new SerializedObject(s);
        so.FindProperty("speed").floatValue = speed;
        so.FindProperty("toRight").boolValue = toRight;
        so.FindProperty("startDelay").floatValue = delay;
        so.FindProperty("yRange").vector2Value = yRange; // jalur renang, supaya tidak menutupi judul
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Sway(GameObject go, float angle, float moveY, float pulse, float speed)
    {
        var s = go.GetComponent<SwayLoop>();
        if (s == null) s = go.AddComponent<SwayLoop>();
        var so = new SerializedObject(s);
        so.FindProperty("angle").floatValue = angle;
        so.FindProperty("moveY").floatValue = moveY;
        so.FindProperty("pulse").floatValue = pulse;
        so.FindProperty("speed").floatValue = speed;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform Sprite(RectTransform parent, string name, string sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, float scale)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/{sprite}.png");
        img.raycastTarget = false;
        img.preserveAspect = true;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        Vector2 size = img.sprite != null ? img.sprite.rect.size : new Vector2(100f, 100f);
        rt.sizeDelta = size * scale;
        return rt;
    }

    private static void ImportSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType == TextureImporterType.Sprite && !imp.mipmapEnabled) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
    }
}
