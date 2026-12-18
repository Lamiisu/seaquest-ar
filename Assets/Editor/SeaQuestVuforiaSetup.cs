using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using Vuforia;

/// <summary>
/// Memindahkan pemindai AR dari AR Foundation/ARCore ke Vuforia Engine.
/// Menu: SeaQuest → Pasang Vuforia (marker + scene scan). Aman dijalankan berulang.
/// 1. Gambar di Assets/_Project/Markers diatur Read/Write + tanpa kompresi (syarat Vuforia).
/// 2. AnimalInfo.markerTexture dan markerWidth diisi (lebar dari marker_fractions.txt).
/// 3. Loader ARCore di XR Plug-in Management dimatikan supaya tidak berebut kamera.
/// 4. Scene ARScan: AR Session/XR Origin diganti ARCamera (VuforiaBehaviour) + VuforiaImageModule.
/// License key tetap diisi sendiri di Window → Vuforia Configuration.
/// </summary>
public static class SeaQuestVuforiaSetup
{
    private const string MarkerFolder = "Assets/_Project/Markers";
    private const string FractionFile = MarkerFolder + "/marker_fractions.txt";
    private const string AnimalFolder = "Assets/_Project/Data/Animals";
    private const string DatabasePath = "Assets/_Project/Data/AnimalDatabase.asset";
    private const string ScenePath = "Assets/_Project/Scenes/ARScan.unity";
    private const float PageWidthMeters = 0.297f; // A4 landscape

    [MenuItem("SeaQuest/Pasang Vuforia (marker + scene scan)")]
    public static void Apply()
    {
        int markers = AssignMarkers();
        DisableArCoreLoader();
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29; // syarat Vuforia Engine 11
        SetupScene();
        Debug.Log($"[SeaQuest] Vuforia terpasang: {markers} marker. Isi license key di Window → Vuforia Configuration.");
    }

    private static int AssignMarkers()
    {
        var fractions = new Dictionary<string, float>();
        if (File.Exists(FractionFile))
            foreach (string line in File.ReadAllLines(FractionFile))
            {
                string l = line.Trim();
                if (l.Length == 0 || l.StartsWith("#")) continue;
                string[] kv = l.Split('=');
                if (kv.Length == 2 && float.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
                    fractions[kv[0].Trim()] = f;
            }

        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:AnimalInfo", new[] { AnimalFolder }))
        {
            var animal = AssetDatabase.LoadAssetAtPath<AnimalInfo>(AssetDatabase.GUIDToAssetPath(guid));
            string texPath = $"{MarkerFolder}/{animal.referenceImageName}.png";
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer == null) { Debug.LogWarning("[SeaQuest] Marker tidak ada: " + texPath); continue; }

            if (!importer.isReadable || importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.npotScale != TextureImporterNPOTScale.None || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Default;
                importer.isReadable = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            animal.markerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            animal.markerWidth = PageWidthMeters * (fractions.TryGetValue(animal.referenceImageName, out float fr) ? fr : 0.3f);
            EditorUtility.SetDirty(animal);
            n++;
        }
        AssetDatabase.SaveAssets();
        return n;
    }

    private static void DisableArCoreLoader()
    {
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perBT);
        if (perBT == null) return;
        XRGeneralSettings gs = perBT.SettingsForBuildTarget(BuildTargetGroup.Android);
        if (gs == null) return;
        gs.InitManagerOnStart = false;
        if (gs.Manager != null)
            XRPackageMetadataStore.RemoveLoader(gs.Manager, "UnityEngine.XR.ARCore.ARCoreLoader", BuildTargetGroup.Android);
        EditorUtility.SetDirty(gs);
        EditorUtility.SetDirty(perBT);
        AssetDatabase.SaveAssets();
    }

    private static void SetupScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (string name in new[] { "AR Session", "XR Origin", "AR_Root", "ARCamera" })
        {
            GameObject old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        var camGo = new GameObject("ARCamera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 20f;
        camGo.AddComponent<VuforiaBehaviour>();
        var errorHandler = System.Type.GetType("DefaultInitializationErrorHandler, Assembly-CSharp")
                           ?? System.Type.GetType("Vuforia.DefaultInitializationErrorHandler, Vuforia.Unity.Engine");
        if (errorHandler != null) camGo.AddComponent(errorHandler);

        var root = new GameObject("AR_Root");
        var module = root.AddComponent<VuforiaImageModule>();
        var so = new SerializedObject(module);
        so.FindProperty("database").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(DatabasePath);
        so.ApplyModifiedPropertiesWithoutUndo();

        var ctrl = Object.FindFirstObjectByType<ARScanController>();
        if (ctrl != null)
        {
            var cso = new SerializedObject(ctrl);
            cso.FindProperty("arModule").objectReferenceValue = module;
            cso.ApplyModifiedPropertiesWithoutUndo();
        }
        else Debug.LogWarning("[SeaQuest] ARScanController tidak ditemukan di scene ARScan.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
