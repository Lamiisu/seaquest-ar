using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Membuat scene Explore ("Jelajah") dan tombolnya di main menu.
/// Menu: SeaQuest → Pasang Layar Jelajah. Aman dijalankan berulang.
/// </summary>
public static class SeaQuestExploreSetup
{
    private const string ScenesDir = "Assets/_Project/Scenes";
    private const string ExploreScene = ScenesDir + "/Explore.unity";
    private const string MenuScene = ScenesDir + "/MainMenu.unity";
    private const string DatabasePath = "Assets/_Project/Data/AnimalDatabase.asset";
    private const string IllusDir = "Assets/_Project/Resources/Illus";

    [MenuItem("SeaQuest/Pasang Layar Jelajah")]
    public static void Apply()
    {
        ImportIllustrations();
        CreateExploreScene();
        AddMenuButton();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(ScenesDir + "/ARScan.unity", true),
            new EditorBuildSettingsScene(ExploreScene, true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("[SeaQuest] Layar Jelajah dipasang.");
    }

    private static void ImportIllustrations()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { IllusDir }))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
    }

    private static void CreateExploreScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.09f, 0.25f, 0.45f);
        cam.farClipPlane = 50f;

        var light = new GameObject("Directional Light", typeof(Light));
        light.GetComponent<Light>().type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

        var es = new GameObject("EventSystem", typeof(EventSystem));
        es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var root = new GameObject("Explore");
        var controller = root.AddComponent<ExploreController>();
        var so = new SerializedObject(controller);
        so.FindProperty("database").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(DatabasePath);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ExploreScene);
    }

    private static void AddMenuButton()
    {
        Scene scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
        Transform buttons = Object.FindFirstObjectByType<Canvas>().transform.Find("SafeArea/MenuScreen/Buttons");
        if (buttons == null) { Debug.LogError("[SeaQuest] Kolom tombol menu tidak ditemukan."); return; }

        Transform old = buttons.Find("Btn_Explore");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Transform about = buttons.Find("Btn_About");
        GameObject copy = Object.Instantiate(about.gameObject, buttons);
        copy.name = "Btn_Explore";
        copy.transform.SetSiblingIndex(1);
        copy.GetComponentInChildren<TMP_Text>().text = "Jelajah";
        copy.AddComponent<MenuExploreButton>();

        buttons.GetComponent<VerticalLayoutGroup>().spacing = 30f;
        var rt = (RectTransform)buttons;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, 800f);
        rt.anchoredPosition = new Vector2(0f, -330f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Pratinjau statis tiap halaman ke Builds/Explore_*.png (tanpa Play).</summary>
    public static void RenderPreview()
    {
        string[] names = { "home", "animal", "quiz", "match" };
        Directory.CreateDirectory("Builds");
        foreach (string name in names)
        {
            EditorSceneManager.OpenScene(ExploreScene, OpenSceneMode.Single);
            var controller = Object.FindFirstObjectByType<ExploreController>();
            controller.Init();
            var content = WebContent.Load();
            if (name == "home") controller.ShowHome();
            else if (name == "animal") controller.ShowAnimal(content.animals[0]);
            else if (name == "quiz") controller.ShowQuiz();
            else controller.ShowMatch();
            Shoot("Builds/Explore_" + name + ".png");
            foreach (var v in Object.FindObjectsByType<ModelViewer>(FindObjectsSortMode.None)) Object.DestroyImmediate(v);
        }
        EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
        Debug.Log("[SeaQuest] Pratinjau Jelajah dibuat.");
    }

    private static void Shoot(string path)
    {
        Camera cam = Camera.main;
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        var target = new RenderTexture(1080, 1920, 24);
        cam.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        for (int i = 0; i < 3; i++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var group in canvas.GetComponentsInChildren<RectTransform>())
                LayoutRebuilder.ForceRebuildLayoutImmediate(group);
        }
        foreach (var v in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (v != cam) v.Render();
        cam.Render();

        RenderTexture.active = target;
        var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
    }
}
