using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Memasang gaya buku (font Poppins/Nunito, tombol pil, latar laut, hewan ilustrasi berenang)
/// ke MainMenu dan ARScan. Layar Jelajah dibuat dari kode dan otomatis ikut.
/// Menu: SeaQuest → Pasang Gaya Buku (aman dijalankan berulang).
/// </summary>
public static class SeaQuestBookStyle
{
    private const string FontDir = "Assets/_Project/Fonts";
    private const string FontOut = "Assets/_Project/Resources/Fonts";
    private const string StyleDir = "Assets/_Project/Resources/Style";

    [MenuItem("SeaQuest/Pasang Gaya Buku")]
    public static void Apply()
    {
        ImportSprites();
        CreateFonts();
        StyleMenu();
        StyleScan();
        AssetDatabase.SaveAssets();
        Debug.Log("[SeaQuest] Gaya buku terpasang.");
    }

    private static void ImportSprites()
    {
        AssetDatabase.Refresh();
        foreach (string file in Directory.GetFiles(StyleDir, "*.png"))
        {
            string path = file.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            string name = Path.GetFileNameWithoutExtension(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            // gradasi latar tanpa kompresi supaya tidak bergaris
            imp.textureCompression = name == "latar" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.spriteBorder = name == "tombol" ? new Vector4(70, 70, 70, 66)
                : name == "kartu" ? new Vector4(56, 60, 56, 52)
                : name == "bundar" ? new Vector4(40, 40, 40, 40) : Vector4.zero;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }
    }

    // ------------------------------------------------------------------ font

    private static void CreateFonts()
    {
        Directory.CreateDirectory(FontOut);
        AssetDatabase.Refresh();
        MakeFont("Judul", FontDir + "/Poppins-ExtraBold.ttf", 0);
        MakeFont("Tombol", FontDir + "/Poppins-SemiBold.ttf", 0);
        // Nunito berbentuk variable font: instance ke-6 = Bold, sama dengan teks di buku
        MakeFont("Teks", FontDir + "/Nunito-wght.ttf", 6 << 16);
    }

    private static void MakeFont(string name, string source, int face)
    {
        string path = $"{FontOut}/{name}.asset";
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;

        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(Path.GetFullPath(source), face, 90, 9,
            GlyphRenderMode.SDFAA, 2048, 2048);
        if (font == null) throw new System.Exception("Font gagal dibuat: " + source);

        var chars = new System.Text.StringBuilder();
        for (char c = ' '; c <= '~'; c++) chars.Append(c);
        for (char c = ' '; c <= 'ÿ'; c++) chars.Append(c);
        chars.Append("–—‘’“”•…←→✓");
        font.TryAddCharacters(chars.ToString(), out string missing);
        Debug.Log($"[SeaQuest] Font {name}: {font.faceInfo.familyName} {font.faceInfo.styleName}, tidak ada: {missing?.Length ?? 0}");
        font.atlasPopulationMode = AtlasPopulationMode.Static;

        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fallback != null) font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };

        font.name = name;
        AssetDatabase.CreateAsset(font, path);
        Texture2D atlas = font.atlasTextures[0];
        atlas.name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(atlas, font);
        font.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ main menu

    private static void StyleMenu()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
        Transform canvas = Object.FindFirstObjectByType<Canvas>().transform;
        foreach (string old in new[] { "Background", "Bubbles", "Sand", "Decor", "Latar Buku" })
        {
            Transform t = canvas.Find(old);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        RectTransform back = Book.Backdrop(canvas);
        back.SetSiblingIndex(0);

        // diam di pasir
        Sitter(back, "gurita", new Vector2(360f, -775f), 210f, 4f, 1.4f);
        Sitter(back, "bintang_laut", new Vector2(-190f, -850f), 120f, 8f, 0.9f);

        // berenang (jalur di sela judul dan tombol)
        Swimmer(back, "ikan_badut", new Vector2(-250f, 800f), 230f, 120f, true, 0f, new Vector2(780f, 850f), 13f);
        Swimmer(back, "ikan_kupu_kupu", new Vector2(330f, 80f), 170f, 90f, false, 0f, new Vector2(40f, 120f), 9f);
        Swimmer(back, "penyu_hijau", new Vector2(-700f, -230f), 330f, 65f, true, 1.5f, new Vector2(-330f, -120f), 8f);
        Swimmer(back, "ikan_kakatua", new Vector2(-300f, -690f), 250f, 105f, false, 0f, new Vector2(-710f, -660f), 13f);

        Transform menu = canvas.Find("SafeArea/MenuScreen");
        Transform title = menu.Find("Txt_Title");
        var titleText = title.GetComponent<TMP_Text>();
        Book.GameTitle(titleText);
        titleText.fontSize = 104f;
        titleText.enableAutoSizing = true;
        titleText.fontSizeMax = 104f;
        titleText.fontSizeMin = 70f;
        titleText.lineSpacing = -22f;

        foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text == titleText) continue;
            Button button = text.GetComponentInParent<Button>(true);
            bool header = text.name.StartsWith("Txt_Header") || text.name == "Txt_Heading" || text.name == "Txt_Title";
            Book.Font(text, header ? Book.Heading : button != null ? Book.Strong : Book.Body);
        }

        foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
        {
            var image = button.GetComponent<Image>();
            bool menuButton = button.transform.parent.name == "Buttons";
            if (button.name == "Btn_Back") continue;
            Color keep = image.color;
            Book.Shape(image, "tombol", menuButton ? Color.white : keep);
            if (!menuButton) continue;
            SeaQuestBuilder.ApplyMenuButtonColors(button); // krem, kuning saat ditekan
            ColorBlock c = button.colors;
            c.normalColor = c.highlightedColor = c.selectedColor = Book.Button;
            c.pressedColor = Book.Yellow;
            button.colors = c;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.color = Book.Hex("26231E");
            label.rectTransform.offsetMin = new Vector2(0f, 10f);
        }

        foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
            if (image.name == "Card") Book.Shape(image, "kartu",
                image.transform.parent.name == "QuitDialog" ? Book.Cream : new Color(0.04f, 0.17f, 0.32f, 0.82f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static RectTransform Animal(RectTransform parent, string id, Vector2 position, float width)
    {
        Sprite sprite = Book.Sprite("hewan_" + id);
        Image image = Book.Picture(parent, "hewan_" + id, position,
            new Vector2(width, width * sprite.rect.height / sprite.rect.width));
        return image.rectTransform;
    }

    private static void Sitter(RectTransform parent, string id, Vector2 position, float width, float angle, float speed)
    {
        Animal(parent, id, position, width).gameObject.AddComponent<Ripple>().Set(angle, 0f, speed);
    }

    private static void Swimmer(RectTransform parent, string id, Vector2 position, float width, float speed,
        bool toRight, float delay, Vector2 lane, float wiggle)
    {
        RectTransform rt = Animal(parent, id, position, width);
        if (toRight) rt.localScale = new Vector3(-1f, 1f, 1f); // tampak benar juga sebelum Play
        rt.gameObject.AddComponent<FishWiggle>().Set(wiggle, 6.5f);
        var swim = rt.gameObject.AddComponent<SwimAcross>();
        var so = new SerializedObject(swim);
        so.FindProperty("speed").floatValue = speed;
        so.FindProperty("toRight").boolValue = toRight;
        so.FindProperty("facesLeft").boolValue = true;
        so.FindProperty("startDelay").floatValue = delay;
        so.FindProperty("yRange").vector2Value = lane;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ layar scan

    private static void StyleScan()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/ARScan.unity", OpenSceneMode.Single);
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name == "Txt_Arrow") continue;
                if (text.name == "Txt_Name" || text.name == "Txt_Fact") text.color = Book.Ink; // warna dulu, lalu font
                Book.Font(text, text.name == "Txt_Name" ? Book.Heading
                    : text.GetComponentInParent<Button>(true) != null ? Book.Strong : Book.Body);
            }
            foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "InfoCard") Book.Shape(image, "kartu", Book.Cream);
                else if (image.name == "Btn_Learn") Book.Shape(image, "tombol", Book.Coral);
                else if (image.name == "Btn_Close") Book.Shape(image, "tombol", Book.Button);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
