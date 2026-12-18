using System;
using System.IO;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using Object = UnityEngine.Object;

/// <summary>
/// Membangun proyek SeaQuest AR dari desain Figma "Mengenal Kehidupan di Terumbu Karang":
/// sprite UI, data hewan, scene MainMenu dan ARScan, XR (ARCore), serta Player Settings.
/// Menu: SeaQuest → Bangun Ulang Proyek (menimpa scene!).
/// </summary>
public static class SeaQuestBuilder
{
    private const string Root = "Assets/_Project";
    private const string ArtDir = Root + "/Art/UI";
    private const string ScenesDir = Root + "/Scenes";
    private const string DataDir = Root + "/Data";

    // Warna dari Figma
    private static readonly Color Navy = Hex("1B2A4A");
    private static readonly Color Coral = Hex("FF6B4A");
    private static readonly Color Cream = Hex("F4E4CF");
    private static readonly Color StartYellow = Hex("FFC97A");
    private static readonly Color DialogCream = Hex("F7EAD8");
    private static readonly Color BtnStay = Hex("F26B4F");
    private static readonly Color BtnExit = Hex("C24A36");
    private static readonly Color LearnBlue = Hex("2F80ED");
    private static readonly Color Glass = new Color(1f, 1f, 1f, 0.28f);

    private static Sprite _rounded, _circle, _gradient, _sand;

    public static void RunBatch()
    {
        try { Build(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogError("[Builder] GAGAL: " + e); EditorApplication.Exit(1); }
    }

    public static void ImportTmpEssentials()
    {
        if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            Debug.Log("[Builder] TMP Essentials sudah ada.");
            EditorApplication.Exit(0);
            return;
        }
        string pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
        Debug.Log("[Builder] Mengimpor " + pkg);
        AssetDatabase.importPackageCompleted += _ =>
        {
            Debug.Log("[Builder] TMP Essentials selesai diimpor.");
            AssetDatabase.Refresh();
            EditorApplication.Exit(0);
        };
        AssetDatabase.importPackageFailed += (_, err) =>
        {
            Debug.LogError("[Builder] Impor TMP gagal: " + err);
            EditorApplication.Exit(1);
        };
        AssetDatabase.ImportPackage(pkg, false);
    }

    public static void BuildApkBatch()
    {
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenesDir + "/MainMenu.unity", ScenesDir + "/ARScan.unity", ScenesDir + "/Explore.unity" },
            locationPathName = "Builds/SeaQuestAR.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
        Debug.Log($"[Builder] Build APK: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} error");
        EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    [MenuItem("SeaQuest/Bangun Ulang Proyek (menimpa scene)")]
    public static void Build()
    {
        foreach (string d in new[] { ArtDir, ScenesDir, DataDir + "/Animals", Root + "/Resources", Root + "/AR", SeaQuestMarkerTool.MarkerFolder, Root + "/Models", Root + "/Audio" })
            Directory.CreateDirectory(d);
        AssetDatabase.Refresh();

        CreateSprites();
        AnimalDatabase db = CreateData();
        var lib = CreateReferenceLibrary();
        BuildMainMenu();
        BuildARScan(db, lib);
        ConfigureXR();
        ConfigurePlayer();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenesDir + "/MainMenu.unity", true),
            new EditorBuildSettingsScene(ScenesDir + "/ARScan.unity", true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] Selesai.");
    }

    // ------------------------------------------------------------------
    // Sprite UI dibuat dari kode
    // ------------------------------------------------------------------
    private static void CreateSprites()
    {
        _rounded = SaveSprite("rounded.png", RoundedTex(128, 44), new Vector4(48, 48, 48, 48));
        _circle = SaveSprite("circle.png", RoundedTex(128, 64), Vector4.zero);
        _gradient = SaveSprite("bg_gradient.png", GradientTex(), Vector4.zero);
        _sand = SaveSprite("sand.png", SandTex(), Vector4.zero);
    }

    private static Texture2D RoundedTex(int size, float radius)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        t.Apply();
        return t;
    }

    private static Texture2D GradientTex()
    {
        var t = new Texture2D(8, 512, TextureFormat.RGBA32, false);
        Color top = Hex("2A7FC4"), mid = Hex("155B9C"), bottom = Hex("0A2C5C");
        for (int y = 0; y < 512; y++)
        {
            float k = y / 511f; // 0 = bawah, 1 = atas
            Color c = k > 0.5f ? Color.Lerp(mid, top, (k - 0.5f) * 2f) : Color.Lerp(bottom, mid, k * 2f);
            for (int x = 0; x < 8; x++) t.SetPixel(x, y, c);
        }
        t.Apply();
        return t;
    }

    private static Texture2D SandTex()
    {
        int w = 512, h = 160;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color sand = Hex("E7C696"), light = Hex("F3DDB6");
        for (int x = 0; x < w; x++)
        {
            float edge = h - 40 + Mathf.Sin(x / (float)w * Mathf.PI * 2f) * 14f + Mathf.Sin(x / (float)w * Mathf.PI * 5f) * 6f;
            for (int y = 0; y < h; y++)
            {
                Color c = y > edge - 14 ? light : sand;
                c.a = Mathf.Clamp01(edge - y + 0.5f);
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return t;
    }

    private static Sprite SaveSprite(string file, Texture2D tex, Vector4 border)
    {
        string path = ArtDir + "/" + file;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spriteBorder = border;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ------------------------------------------------------------------
    // Data 9 hewan ikonik (halaman 02-10 buku)
    // ------------------------------------------------------------------
    private static AnimalDatabase CreateData()
    {
        var db = LoadOrCreate<AnimalDatabase>(DataDir + "/AnimalDatabase.asset");
        db.animals.Clear();

        Add(db, "ikan_badut", "02_ikan_badut", "Ikan Badut", "Amphiprion ocellaris", "FF7A1A",
            "Ikan badut tinggal di antara tentakel anemon laut. Lendir di tubuhnya melindunginya dari sengatan anemon.");
        Add(db, "ikan_kakatua", "03_ikan_kakatua", "Ikan Kakatua", "Famili Scaridae", "2EC4B6",
            "Giginya menyatu seperti paruh burung kakatua untuk mengerik alga dari karang.");
        Add(db, "ikan_kupu_kupu", "04_ikan_kupu_kupu", "Ikan Kupu-Kupu", "Famili Chaetodontidae", "FFD23F",
            "Banyak ikan kupu-kupu punya bintik mirip mata di dekat ekor untuk mengecoh pemangsa.");
        Add(db, "penyu_hijau", "05_penyu_hijau", "Penyu Hijau", "Chelonia mydas", "6A994E",
            "Namanya berasal dari warna lemak di bawah cangkangnya yang kehijauan, bukan dari warna cangkangnya.");
        Add(db, "bintang_laut", "06_bintang_laut", "Bintang Laut", "Kelas Asteroidea", "F4743B",
            "Bintang laut dapat menumbuhkan kembali lengannya yang putus.");
        Add(db, "gurita", "07_gurita", "Gurita", "Ordo Octopoda", "D9534F",
            "Gurita punya tiga jantung dan darah berwarna biru.");
        Add(db, "kuda_laut", "08_kuda_laut", "Kuda Laut", "Genus Hippocampus", "F2A541",
            "Pada kuda laut, yang mengandung dan melahirkan bayi adalah kuda laut jantan.");
        Add(db, "anemon_laut", "09_anemon_laut", "Anemon Laut", "Ordo Actiniaria", "C77DFF",
            "Tentakel anemon laut bersengat, tetapi menjadi rumah yang aman bagi ikan badut.");
        Add(db, "kerang_raksasa", "10_kerang_raksasa", "Kerang Raksasa", "Tridacna gigas", "4D96FF",
            "Kerang raksasa adalah kerang terbesar di dunia dan bisa tumbuh lebih dari 1 meter.");

        EditorUtility.SetDirty(db);

        var cfg = LoadOrCreate<AppConfig>(Root + "/Resources/AppConfig.asset");
        cfg.animals = db;
        EditorUtility.SetDirty(cfg);
        AssetDatabase.SaveAssets();
        return db;
    }

    private static void Add(AnimalDatabase db, string id, string img, string name, string latin, string color, string fact)
    {
        var a = LoadOrCreate<AnimalInfo>($"{DataDir}/Animals/{img}.asset");
        a.id = id;
        a.referenceImageName = img;
        a.displayName = name;
        a.latinName = latin;
        a.funFact = SeaQuestBookText.Facts.TryGetValue(id, out string bookFact) ? bookFact : fact;
        a.placeholderColor = Hex(color);
        EditorUtility.SetDirty(a);
        db.animals.Add(a);
    }

    private static XRReferenceImageLibrary CreateReferenceLibrary()
    {
        var lib = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(SeaQuestMarkerTool.LibraryPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
            AssetDatabase.CreateAsset(lib, SeaQuestMarkerTool.LibraryPath);
        }
        AssetDatabase.SaveAssets();
        SeaQuestMarkerTool.FillFromFolder();
        return lib;
    }

    // ------------------------------------------------------------------
    // Scene MainMenu: Figma 00 menu, 02 About Us, 03 Setting, 04 keluar
    // ------------------------------------------------------------------
    private static void BuildMainMenu()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Hex("0A2C5C");

        CreateEventSystem();
        GameObject canvas = CreateCanvas(true);
        Transform safe = CreateSafeArea(canvas.transform);

        // Menu (Figma 00)
        GameObject menu = Stretch(NewUi("MenuScreen", safe));
        TMP_Text title = Text(menu.transform, "Txt_Title",
            "MENGENAL\nKEHIDUPAN DI\n<color=#FF6B4A>TERUMBU\nKARANG</color>", 104, Color.white, TextAlignmentOptions.Center, true);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(980f, 560f));
        title.lineSpacing = -12f;

        GameObject col = NewUi("Buttons", menu.transform);
        Place(col.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(560f, 640f));
        var vlg = col.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 34f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        Button bStart = MenuButton(col.transform, "Btn_Start", "Start");
        Button bAbout = MenuButton(col.transform, "Btn_About", "About");
        Button bSetting = MenuButton(col.transform, "Btn_Setting", "Setting");
        Button bQuit = MenuButton(col.transform, "Btn_Quit", "Quit");

        // About Us (Figma 02)
        GameObject about = Stretch(NewUi("AboutScreen", safe));
        Button aboutBack = Header(about.transform, "About Us");
        GameObject aboutCard = Card(about.transform, "Card");
        var aboutList = NewUi("Members", aboutCard.transform);
        Stretch(aboutList, 70, 110, 70, 110);
        var mv = aboutList.AddComponent<VerticalLayoutGroup>();
        mv.spacing = 60f;
        mv.childControlWidth = mv.childControlHeight = true;
        mv.childForceExpandWidth = true;
        mv.childForceExpandHeight = false;
        Member(aboutList.transform, "Lamis Fairi", "707022680002");
        Member(aboutList.transform, "Adelia Yasmin", "707082400096");
        Member(aboutList.transform, "Veyrani Aisyah", "707082400144");

        // Setting (Figma 03: "buat setting musik")
        GameObject setting = Stretch(NewUi("SettingScreen", safe));
        Button settingBack = Header(setting.transform, "Setting");
        GameObject setCard = Card(setting.transform, "Card");
        TMP_Text sTitle = Text(setCard.transform, "Txt_Heading", "Pengaturan Musik", 60, Color.white, TextAlignmentOptions.Center, true);
        Place(sTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(800f, 90f));

        TMP_Text lMusic = Text(setCard.transform, "Txt_Music", "Musik", 52, Color.white, TextAlignmentOptions.Left, false);
        Place(lMusic.rectTransform, new Vector2(0.5f, 1f), new Vector2(-180f, -260f), new Vector2(420f, 90f));
        Toggle toggle = MakeToggle(setCard.transform, new Vector2(230f, -260f));

        TMP_Text lVol = Text(setCard.transform, "Txt_Volume", "Volume", 52, Color.white, TextAlignmentOptions.Left, false);
        Place(lVol.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(780f, 90f));
        Slider slider = MakeSlider(setCard.transform, new Vector2(0f, -530f));

        // Dialog keluar (Figma 04)
        GameObject quit = Stretch(NewUi("QuitDialog", canvas.transform, typeof(CanvasRenderer), typeof(Image)));
        quit.GetComponent<Image>().color = new Color(0f, 0.05f, 0.15f, 0.55f);
        GameObject qCard = NewUi("Card", quit.transform, typeof(CanvasRenderer), typeof(Image));
        Sliced(qCard.GetComponent<Image>(), DialogCream);
        Place(qCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(860f, 600f));
        TMP_Text qTitle = Text(qCard.transform, "Txt_Title", "Keluar dari game?", 66, Navy, TextAlignmentOptions.Center, true);
        Place(qTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(780f, 100f));
        TMP_Text qBody = Text(qCard.transform, "Txt_Body", "Penyu masih mau main denganmu.", 40, new Color(Navy.r, Navy.g, Navy.b, 0.8f), TextAlignmentOptions.Center, false);
        Place(qBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -260f), new Vector2(780f, 70f));
        Button stay = PillButton(qCard.transform, "Btn_Stay", "Tetap main", BtnStay, Color.white, new Vector2(-200f, -440f), new Vector2(360f, 120f));
        Button exit = PillButton(qCard.transform, "Btn_Exit", "Keluar", BtnExit, Color.white, new Vector2(200f, -440f), new Vector2(360f, 120f));
        quit.SetActive(false);
        about.SetActive(false);
        setting.SetActive(false);

        var ctrl = canvas.AddComponent<MainMenuController>();
        SetRef(ctrl, "btnStart", bStart);
        SetRef(ctrl, "btnAbout", bAbout);
        SetRef(ctrl, "btnSetting", bSetting);
        SetRef(ctrl, "btnQuit", bQuit);
        SetRef(ctrl, "menuScreen", menu);
        SetRef(ctrl, "aboutScreen", about);
        SetRef(ctrl, "settingScreen", setting);
        SetRef(ctrl, "quitDialog", quit);
        SetRef(ctrl, "btnAboutBack", aboutBack);
        SetRef(ctrl, "btnSettingBack", settingBack);
        SetRef(ctrl, "btnStay", stay);
        SetRef(ctrl, "btnExit", exit);
        SetRef(ctrl, "toggleMusic", toggle);
        SetRef(ctrl, "sliderVolume", slider);

        SeaQuestMenuDecor.Apply(canvas.transform);
        EditorSceneManager.SaveScene(scene, ScenesDir + "/MainMenu.unity");
        Debug.Log("[Builder] MainMenu dibuat.");
    }

    // ------------------------------------------------------------------
    // Scene ARScan: Figma 01
    // ------------------------------------------------------------------
    private static void BuildARScan(AnimalDatabase db, XRReferenceImageLibrary lib)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var sessionGo = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));

        var originGo = new GameObject("XR Origin");
        var origin = originGo.AddComponent<XROrigin>();
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originGo.transform, false);

        var camGo = new GameObject("AR_Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(offset.transform, false);
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 50f;
        camGo.AddComponent<ARCameraManager>();
        camGo.AddComponent<ARCameraBackground>();
        var tpd = camGo.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
        tpd.positionInput = new InputActionProperty(new InputAction("Position", binding: "<HandheldARInputDevice>/devicePosition"));
        tpd.rotationInput = new InputActionProperty(new InputAction("Rotation", binding: "<HandheldARInputDevice>/deviceRotation"));

        origin.Camera = cam;
        origin.CameraFloorOffsetObject = offset;

        var manager = originGo.AddComponent<ARTrackedImageManager>();
        manager.referenceLibrary = lib;
        manager.requestedMaxNumberOfMovingImages = 1;

        var light = new GameObject("Directional Light", typeof(Light));
        light.GetComponent<Light>().type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var arRoot = new GameObject("AR_Root");
        var module = arRoot.AddComponent<ImageTrackingARModule>();
        SetRef(module, "arSession", sessionGo.GetComponent<ARSession>());
        SetRef(module, "imageManager", manager);
        SetRef(module, "database", db);

        CreateEventSystem();
        GameObject canvas = CreateCanvas(false);
        Transform safe = CreateSafeArea(canvas.transform);

        Button back = BackButton(safe);

        GameObject instr = NewUi("InstructionPanel", safe, typeof(CanvasRenderer), typeof(Image));
        Sliced(instr.GetComponent<Image>(), Glass);
        Stretch(instr, 70, 250, 70, 320);
        instr.GetComponent<Image>().raycastTarget = false;
        TMP_Text txtInstr = Text(instr.transform, "Txt_Instruction",
            "Arahkan kamera ke gambar hewan di halaman buku.\nHewan laut 3D akan muncul!", 48, Color.white, TextAlignmentOptions.Center, true);
        Stretch(txtInstr.gameObject, 60, 60, 60, 60);

        GameObject card = NewUi("InfoCard", safe, typeof(CanvasRenderer), typeof(Image));
        Sliced(card.GetComponent<Image>(), DialogCream);
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.offsetMin = new Vector2(40f, 40f);
        crt.offsetMax = new Vector2(-40f, 760f);
        TMP_Text txtName = Text(card.transform, "Txt_Name", "Nama Hewan", 68, Navy, TextAlignmentOptions.Left, true);
        TopBand(txtName.rectTransform, 50f, 100f);
        TMP_Text txtLatin = Text(card.transform, "Txt_Latin", "Nama latin", 38, Hex("1C8C8C"), TextAlignmentOptions.Left, false);
        txtLatin.fontStyle = FontStyles.Italic;
        TopBand(txtLatin.rectTransform, 150f, 60f);
        TMP_Text txtFact = Text(card.transform, "Txt_Fact", "Fakta menarik", 40, Navy, TextAlignmentOptions.TopLeft, false);
        TopBand(txtFact.rectTransform, 240f, 260f);
        Button learn = PillButton(card.transform, "Btn_Learn", "Pelajari", LearnBlue, Color.white, Vector2.zero, Vector2.zero);
        BottomButton(learn.GetComponent<RectTransform>(), 0f, 0.62f);
        Button close = PillButton(card.transform, "Btn_Close", "Tutup", Cream, Navy, Vector2.zero, Vector2.zero);
        BottomButton(close.GetComponent<RectTransform>(), 0.66f, 1f);
        card.SetActive(false);

        TMP_Text status = Text(safe, "Txt_Status", "", 34, Color.white, TextAlignmentOptions.Center, false);
        RectTransform srt = status.rectTransform;
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.offsetMin = new Vector2(40f, 820f);
        srt.offsetMax = new Vector2(-40f, 890f);

        var ctrl = canvas.AddComponent<ARScanController>();
        SetRef(ctrl, "arModule", module);
        SetRef(ctrl, "btnBack", back);
        SetRef(ctrl, "instructionPanel", instr);
        SetRef(ctrl, "txtInstruction", txtInstr);
        SetRef(ctrl, "infoCard", card);
        SetRef(ctrl, "txtName", txtName);
        SetRef(ctrl, "txtLatin", txtLatin);
        SetRef(ctrl, "txtFact", txtFact);
        SetRef(ctrl, "btnLearn", learn);
        SetRef(ctrl, "btnCloseCard", close);
        SetRef(ctrl, "txtStatus", status);

        EditorSceneManager.SaveScene(scene, ScenesDir + "/ARScan.unity");
        Debug.Log("[Builder] ARScan dibuat.");
    }

    // ------------------------------------------------------------------
    // XR Plug-in Management: ARCore untuk Android
    // ------------------------------------------------------------------
    private static void ConfigureXR()
    {
        const string path = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
        Directory.CreateDirectory("Assets/XR");
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perBT);
        if (perBT == null)
        {
            perBT = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
            if (perBT == null)
            {
                perBT = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perBT, path);
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perBT, true);
        }

        XRGeneralSettings gs = perBT.SettingsForBuildTarget(BuildTargetGroup.Android);
        if (gs == null)
        {
            gs = ScriptableObject.CreateInstance<XRGeneralSettings>();
            gs.name = "Android Settings";
            var mgr = ScriptableObject.CreateInstance<XRManagerSettings>();
            mgr.name = "Android Providers";
            gs.Manager = mgr;
            AssetDatabase.AddObjectToAsset(gs, perBT);
            AssetDatabase.AddObjectToAsset(mgr, perBT);
            perBT.SetSettingsForBuildTarget(BuildTargetGroup.Android, gs);
        }
        gs.InitManagerOnStart = true;
        bool ok = XRPackageMetadataStore.AssignLoader(gs.Manager, "UnityEngine.XR.ARCore.ARCoreLoader", BuildTargetGroup.Android);
        EditorUtility.SetDirty(perBT);
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] ARCore loader untuk Android: " + (ok ? "aktif" : "GAGAL"));
    }

    private static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "SeaQuest";
        PlayerSettings.productName = "Mengenal Terumbu Karang";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.seaquest.terumbukarang");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29; // syarat Vuforia Engine 11
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.forceInternetPermission = true;
        Debug.Log("[Builder] Player Settings Android disetel.");
    }

    // ------------------------------------------------------------------
    // Pembantu UI
    // ------------------------------------------------------------------
    private static void CreateEventSystem()
    {
        var es = new GameObject("EventSystem", typeof(EventSystem));
        var module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    private static GameObject CreateCanvas(bool withBackground)
    {
        var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1080f, 1920f);
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        s.matchWidthOrHeight = 0.5f;

        if (withBackground)
        {
            var bg = Stretch(NewUi("Background", go.transform, typeof(CanvasRenderer), typeof(Image)));
            bg.GetComponent<Image>().sprite = _gradient;
            bg.GetComponent<Image>().raycastTarget = false;

            var bubbles = Stretch(NewUi("Bubbles", go.transform));
            float[,] pos = { { -420, 600 }, { 400, 820 }, { -300, -120 }, { 440, 160 }, { -460, -520 }, { 360, -360 }, { 120, 900 }, { -100, -700 } };
            for (int i = 0; i < pos.GetLength(0); i++)
            {
                var b = NewUi("Bubble" + i, bubbles.transform, typeof(CanvasRenderer), typeof(Image), typeof(BubbleDrift));
                var img = b.GetComponent<Image>();
                img.sprite = _circle;
                img.color = new Color(1f, 1f, 1f, 0.22f);
                img.raycastTarget = false;
                float size = 26f + (i % 3) * 16f;
                Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(pos[i, 0], pos[i, 1]), new Vector2(size, size));
            }

            var sand = NewUi("Sand", go.transform, typeof(CanvasRenderer), typeof(Image));
            var simg = sand.GetComponent<Image>();
            simg.sprite = _sand;
            simg.raycastTarget = false;
            RectTransform rt = sand.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(-40f, 0f);
            rt.offsetMax = new Vector2(40f, 300f);
        }
        return go;
    }

    private static Transform CreateSafeArea(Transform canvas)
    {
        var safe = Stretch(NewUi("SafeArea", canvas, typeof(SafeAreaFitter)));
        return safe.transform;
    }

    private static Button Header(Transform parent, string title)
    {
        Button back = BackButton(parent);
        TMP_Text t = Text(parent, "Txt_Header", title, 70, Color.white, TextAlignmentOptions.Left, true);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(700f, 110f);
        rt.anchoredPosition = new Vector2(210f, -130f);
        return back;
    }

    private static Button BackButton(Transform parent)
    {
        var go = NewUi("Btn_Back", parent, typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(ButtonScaleFeedback));
        var img = go.GetComponent<Image>();
        img.sprite = _circle;
        img.color = new Color(1f, 1f, 1f, 0.9f);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(110f, 110f);
        rt.anchoredPosition = new Vector2(120f, -130f);
        TMP_Text t = Text(go.transform, "Txt_Arrow", "←", 64, Hex("155B9C"), TextAlignmentOptions.Center, true);
        Stretch(t.gameObject);
        return go.GetComponent<Button>();
    }

    private static GameObject Card(Transform parent, string name)
    {
        var go = NewUi(name, parent, typeof(CanvasRenderer), typeof(Image));
        Sliced(go.GetComponent<Image>(), Glass);
        Stretch(go, 70, 250, 70, 330);
        return go;
    }

    private static void Member(Transform parent, string name, string nim)
    {
        var row = NewUi("Member_" + name, parent);
        row.AddComponent<LayoutElement>().preferredHeight = 200f;
        var avatar = NewUi("Avatar", row.transform, typeof(CanvasRenderer), typeof(Image));
        Sliced(avatar.GetComponent<Image>(), Color.white);
        SeaQuestTeamPhotos.Apply(avatar.GetComponent<Image>(), row.name); // foto tim kalau ada
        RectTransform art = avatar.GetComponent<RectTransform>();
        art.anchorMin = art.anchorMax = new Vector2(0f, 0.5f);
        art.pivot = new Vector2(0f, 0.5f);
        art.sizeDelta = new Vector2(190f, 190f);
        art.anchoredPosition = Vector2.zero;

        TMP_Text t = Text(row.transform, "Txt_Member", $"{name}\n<size=44>{nim}</size>", 52, Color.white, TextAlignmentOptions.Left, false);
        RectTransform trt = t.rectTransform;
        trt.anchorMin = new Vector2(0f, 0f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2(230f, 0f);
        trt.offsetMax = Vector2.zero;
    }

    private static Button MenuButton(Transform parent, string name, string label)
    {
        Button b = PillButton(parent, name, label, Cream, Navy, Vector2.zero, new Vector2(560f, 130f));
        b.gameObject.AddComponent<LayoutElement>().preferredHeight = 130f;
        ApplyMenuButtonColors(b);
        return b;
    }

    /// <summary>
    /// Figma: semua tombol menu berwarna krem, dan berubah kuning (warna Start) saat ditekan.
    /// Image dibuat putih supaya warna dari ColorBlock tampil apa adanya.
    /// </summary>
    public static void ApplyMenuButtonColors(Button b)
    {
        b.GetComponent<Image>().color = Color.white;
        b.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = b.colors;
        cb.normalColor = Cream;
        cb.highlightedColor = Cream;
        cb.selectedColor = Cream;
        cb.pressedColor = StartYellow;
        cb.disabledColor = new Color(Cream.r, Cream.g, Cream.b, 0.5f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
    }

    [MenuItem("SeaQuest/Terapkan Warna Tombol Menu")]
    public static void FixMenuButtonColorsInScene()
    {
        const string scenePath = "Assets/_Project/Scenes/MainMenu.unity";
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        int n = 0;
        foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b.name != "Btn_Start" && b.name != "Btn_About" && b.name != "Btn_Setting" && b.name != "Btn_Quit") continue;
            Undo.RecordObject(b, "Warna tombol menu");
            Undo.RecordObject(b.GetComponent<Image>(), "Warna tombol menu");
            ApplyMenuButtonColors(b);
            EditorUtility.SetDirty(b);
            EditorUtility.SetDirty(b.GetComponent<Image>());
            n++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[SeaQuest] Warna {n} tombol menu diperbarui.");
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("SeaQuest", $"Warna {n} tombol menu diperbarui. Tekan Play untuk mencoba.", "OK");
    }

    private static Button PillButton(Transform parent, string name, string label, Color bg, Color fg, Vector2 pos, Vector2 size)
    {
        var go = NewUi(name, parent, typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(ButtonScaleFeedback));
        Sliced(go.GetComponent<Image>(), bg);
        if (size != Vector2.zero) Place(go.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), pos, size);
        var btn = go.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
        cb.pressedColor = new Color(0.82f, 0.82f, 0.82f);
        cb.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.5f);
        btn.colors = cb;
        TMP_Text t = Text(go.transform, "Text", label, 52, fg, TextAlignmentOptions.Center, true);
        Stretch(t.gameObject);
        return btn;
    }

    private static Toggle MakeToggle(Transform parent, Vector2 pos)
    {
        var go = NewUi("Toggle_Music", parent, typeof(Toggle));
        Place(go.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), pos, new Vector2(110f, 110f));
        var bg = NewUi("Background", go.transform, typeof(CanvasRenderer), typeof(Image));
        Sliced(bg.GetComponent<Image>(), Color.white);
        Stretch(bg);
        var check = NewUi("Checkmark", bg.transform, typeof(CanvasRenderer), typeof(Image));
        check.GetComponent<Image>().sprite = _circle;
        check.GetComponent<Image>().color = Coral;
        Stretch(check, 22, 22, 22, 22);
        var toggle = go.GetComponent<Toggle>();
        toggle.targetGraphic = bg.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.isOn = true;
        return toggle;
    }

    private static Slider MakeSlider(Transform parent, Vector2 pos)
    {
        var go = NewUi("Slider_Volume", parent, typeof(Slider));
        Place(go.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), pos, new Vector2(780f, 70f));
        var bg = NewUi("Background", go.transform, typeof(CanvasRenderer), typeof(Image));
        Sliced(bg.GetComponent<Image>(), new Color(1f, 1f, 1f, 0.5f));
        Stretch(bg, 0, 20, 0, 20);
        var fillArea = Stretch(NewUi("Fill Area", go.transform), 0, 20, 0, 20);
        var fill = NewUi("Fill", fillArea.transform, typeof(CanvasRenderer), typeof(Image));
        Sliced(fill.GetComponent<Image>(), StartYellow);
        Stretch(fill);
        var handleArea = Stretch(NewUi("Handle Slide Area", go.transform), 35, 0, 35, 0);
        var handle = NewUi("Handle", handleArea.transform, typeof(CanvasRenderer), typeof(Image));
        handle.GetComponent<Image>().sprite = _circle;
        handle.GetComponent<RectTransform>().sizeDelta = new Vector2(70f, 0f);
        RectTransform hrt = handle.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0f, 0f);
        hrt.anchorMax = new Vector2(0f, 1f);

        var slider = go.GetComponent<Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = hrt;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.6f;
        return slider;
    }

    private static TMP_Text Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align, bool bold)
    {
        var go = NewUi(name, parent, typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        if (bold) t.fontStyle = FontStyles.Bold;
        return t;
    }

    private static void Sliced(Image img, Color color)
    {
        img.sprite = _rounded;
        img.type = Image.Type.Sliced;
        img.color = color;
    }

    private static void TopBand(RectTransform rt, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(50f, -(top + height));
        rt.offsetMax = new Vector2(-50f, -top);
    }

    private static void BottomButton(RectTransform rt, float xMin, float xMax)
    {
        rt.anchorMin = new Vector2(xMin, 0f);
        rt.anchorMax = new Vector2(xMax, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(xMin == 0f ? 50f : 0f, 50f);
        rt.offsetMax = new Vector2(xMax == 1f ? -50f : 0f, 170f);
    }

    private static GameObject NewUi(string name, Transform parent, params Type[] extra)
    {
        var types = new Type[extra.Length + 1];
        types[0] = typeof(RectTransform);
        Array.Copy(extra, 0, types, 1, extra.Length);
        var go = new GameObject(name, types);
        go.transform.SetParent(parent, false);
        go.layer = 5;
        return go;
    }

    private static GameObject Stretch(GameObject go, float l = 0, float t = 0, float r = 0, float b = 0)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
        return go;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, anchor.y);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    private static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static void SetRef(Object target, string prop, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) throw new Exception($"Properti '{prop}' tidak ada pada {target.GetType().Name}.");
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }
}
