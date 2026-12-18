using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Mencoba scan AR di Editor dengan kamera laptop (Vuforia Play Mode = Webcam).
/// Menu SeaQuest → Coba Scan pakai Webcam: atur mode, buka scene ARScan, lalu tekan Play.
/// </summary>
public static class SeaQuestWebcam
{
    private const string ConfigPath = "Assets/Resources/VuforiaConfiguration.asset";
    private const string ScenePath = "Assets/_Project/Scenes/ARScan.unity";

    [MenuItem("SeaQuest/Coba Scan pakai Webcam")]
    public static void OpenScanScene()
    {
        Configure();
        if (!Application.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Debug.Log("[SeaQuest] Siap. Tekan tombol Play, klik Start, lalu hadapkan gambar marker ke kamera laptop.");
    }

    /// <summary>Menyetel Vuforia Play Mode ke Webcam. Aman dijalankan berulang.</summary>
    public static void Configure()
    {
        Object config = AssetDatabase.LoadMainAssetAtPath(ConfigPath);
        if (config == null) { Debug.LogError("[SeaQuest] VuforiaConfiguration tidak ditemukan."); return; }

        var so = new SerializedObject(config);
        SerializedProperty type = so.FindProperty("playmode.playModeType");
        int webcam = System.Array.FindIndex(type.enumNames, n => n.ToUpperInvariant().Contains("WEBCAM"));
        Debug.Log($"[SeaQuest] Pilihan Play Mode: {string.Join(", ", type.enumNames)}");
        if (webcam >= 0) type.enumValueIndex = webcam;

        SerializedProperty it = so.FindProperty("webcam");
        if (it != null)
        {
            SerializedProperty end = it.GetEndProperty();
            while (it.NextVisible(true) && !SerializedProperty.EqualContents(it, end))
            {
                if (it.propertyType == SerializedPropertyType.String && it.name.ToLowerInvariant().Contains("device")
                    && string.IsNullOrEmpty(it.stringValue) && WebCamTexture.devices.Length > 0)
                    it.stringValue = WebCamTexture.devices[0].name;
                Debug.Log($"[SeaQuest] webcam.{it.name} ({it.propertyType})");
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SeaQuest] Play Mode = {type.enumNames[type.enumValueIndex]}; kamera terdeteksi: " +
                  string.Join(", ", System.Array.ConvertAll(WebCamTexture.devices, d => d.name)));
    }
}
