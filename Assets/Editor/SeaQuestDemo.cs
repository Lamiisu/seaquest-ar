using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Supaya demo di Editor tidak tampak kosong: tombol Play selalu mulai dari menu utama
/// (scene Explore dibangun dari kode, jadi kosong sebelum Play) dan Game view dibuat portrait.
/// Menu: SeaQuest → DEMO (Play dari menu utama).
/// </summary>
[InitializeOnLoad]
public static class SeaQuestDemo
{
    private const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";
    private const string ShownKey = "seaquest.demo.shown";

    static SeaQuestDemo()
    {
        EditorApplication.delayCall += Prepare;
    }

    private static void Prepare()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene);

        // sekali per sesi Editor: tampilkan menu utama dan Game view portrait
        if (SessionState.GetBool(ShownKey, false)) return;
        SessionState.SetBool(ShownKey, true);
        if (!EditorSceneManager.GetActiveScene().isDirty)
        {
            bool gallery = System.IO.File.Exists(SeaQuestShowcase.ScenePath);
            EditorSceneManager.OpenScene(gallery ? SeaQuestShowcase.ScenePath : MenuScene);
            EditorApplication.delayCall += FrameGallery;
        }
        Portrait();
    }

    /// <summary>Arahkan Scene view ke deretan hewan supaya langsung terlihat.</summary>
    private static void FrameGallery()
    {
        var root = GameObject.Find("Pameran 9 Hewan");
        if (root == null || SceneView.lastActiveSceneView == null) return;
        SceneView.lastActiveSceneView.LookAt(new Vector3(0f, 0.03f, 0f), Quaternion.Euler(40f, 0f, 0f), 0.5f);
    }

    [MenuItem("SeaQuest/DEMO (Play dari menu utama)", priority = 0)]
    public static void Play()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(MenuScene);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene);
        SeaQuestWebcam.Configure();
        Portrait();
        EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
    }

    private static void Portrait()
    {
        PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "HP Portrait");
    }
}
