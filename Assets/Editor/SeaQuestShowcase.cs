using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Isi scene yang bisa ditunjukkan tanpa menekan Play.
/// Pameran3D.unity: 9 marker buku dengan model 3D di atasnya (tidak ikut APK).
/// ARScan: pratinjau EditorOnly. Explore: header dan beranda berupa objek asli. Menu: SeaQuest → Pasang Pameran dan Pratinjau.
/// </summary>
public static class SeaQuestShowcase
{
    public const string ScenePath = "Assets/_Project/Scenes/Pameran3D.unity";
    private const string Folder = "Assets/_Project/Showcase";
    private const string DatabasePath = "Assets/_Project/Data/AnimalDatabase.asset";
    private const string PreviewName = "Pratinjau (hanya di Editor)";

    [MenuItem("SeaQuest/Pasang Pameran dan Pratinjau (menimpa Pameran3D)")]
    public static void Apply()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        BuildGallery();
        DecorateScan();
        BakeExplore();
        AssetDatabase.SaveAssets();
        Debug.Log("[SeaQuest] Pameran dan pratinjau terpasang.");
    }

    private static void BuildGallery()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var db = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(DatabasePath);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.35f, 0.6f);
        cam.transform.position = new Vector3(0f, 0.74f, -0.72f);
        cam.transform.LookAt(new Vector3(0f, 0.01f, -0.015f));
        cam.fieldOfView = 46f;
        cam.nearClipPlane = 0.02f;

        var light = new GameObject("Directional Light", typeof(Light)).GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.transform.rotation = Quaternion.Euler(45f, -25f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.72f);

        var root = new GameObject("Pameran 9 Hewan").transform;
        for (int i = 0; i < db.animals.Count; i++)
        {
            AnimalInfo a = db.animals[i];
            var spot = new GameObject(a.displayName).transform;
            spot.SetParent(root, false);
            spot.localPosition = new Vector3((i % 3 - 1) * 0.27f, 0f, (1 - i / 3) * 0.23f);
            MarkerCard(spot, a);
            GameObject model = AnimalModelSpawner.SpawnFitted(a, spot);
            model.name = "Model " + a.displayName;
            model.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);

            var label = new GameObject("Nama", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(spot, false);
            label.transform.localPosition = new Vector3(0f, 0.004f, -0.095f);
            label.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            label.rectTransform.sizeDelta = new Vector2(0.26f, 0.04f);
            label.text = a.displayName;
            label.fontSize = 0.22f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
        }
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    private static void MarkerCard(Transform parent, AnimalInfo a)
    {
        Texture2D tex = a.markerTexture;
        if (tex == null) return;
        string path = $"{Folder}/{a.referenceImageName}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Unlit/Texture"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.mainTexture = tex;
        EditorUtility.SetDirty(mat);

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Marker";
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(parent, false);
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        float aspect = tex.width / (float)tex.height;
        float h = 0.15f;
        quad.transform.localScale = new Vector3(h * aspect, h, 1f);
        quad.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static GameObject FreshPreview(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == PreviewName) Object.DestroyImmediate(go);
        var root = new GameObject(PreviewName, typeof(EditorOnlyPreview));
        root.tag = "EditorOnly";
        return root;
    }

    /// <summary>Scene scan: satu marker + model di depan kamera, petunjuk dikecilkan seperti saat jalan.</summary>
    private static void DecorateScan()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/ARScan.unity", OpenSceneMode.Single);
        var db = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(DatabasePath);
        GameObject root = FreshPreview(scene);

        var spot = new GameObject("Contoh scan").transform;
        spot.SetParent(root.transform, false);
        spot.localPosition = new Vector3(0f, -0.07f, 0.42f);
        spot.localRotation = Quaternion.Euler(-35f, 0f, 0f);
        MarkerCard(spot, db.animals[0]);
        GameObject model = AnimalModelSpawner.SpawnFitted(db.animals[0], spot);
        model.transform.localRotation = Quaternion.Euler(0f, 120f, 0f);

        var light = new GameObject("Lampu pratinjau", typeof(Light)).GetComponent<Light>();
        light.type = LightType.Directional;
        light.transform.SetParent(root.transform, false);
        light.transform.rotation = Quaternion.Euler(40f, -20f, 0f);

        var panel = GameObject.Find("InstructionPanel");
        if (panel != null)
        {
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(50f, 70f);
            rt.offsetMax = new Vector2(-50f, 330f);
        }
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Header dan beranda Jelajah dipasang sebagai objek asli yang bisa diklik dan diedit.</summary>
    [MenuItem("SeaQuest/Pasang Jelajah sebagai Objek (menimpa ExploreCanvas)")]
    public static void BakeExplore()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Explore.unity", OpenSceneMode.Single);
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == PreviewName || go.name == "ExploreCanvas") Object.DestroyImmediate(go);
        var controller = Object.FindFirstObjectByType<ExploreController>();
        GameObject canvas = controller.Bake();
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[SeaQuest] Jelajah dipasang: {canvas.GetComponentsInChildren<Button>(true).Length} tombol.");
    }

    /// <summary>Menyimpan gambar kamera scene pameran ke Builds/Pameran3D.png untuk diperiksa.</summary>
    public static void RenderPreview()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Camera cam = Object.FindFirstObjectByType<Camera>();
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        File.WriteAllBytes("Builds/Pameran3D.png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
    }

    public static void BatchAll()
    {
        Apply();
        RenderPreview();
    }
}
