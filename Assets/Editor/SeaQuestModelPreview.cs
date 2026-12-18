using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu SeaQuest → Render Pratinjau Model: membuat gambar PNG tiap model 3D yang sudah dipasang
/// ke folder Builds/ModelPreview, untuk mengecek tekstur dan bentuknya tanpa HP.
/// </summary>
public static class SeaQuestModelPreview
{
    [MenuItem("SeaQuest/Render Pratinjau Model")]
    public static void RenderAll()
    {
        string outDir = Path.GetFullPath("Builds/ModelPreview");
        Directory.CreateDirectory(outDir);
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.85f, 0.93f, 1f);
        var rt = new RenderTexture(512, 512, 24);
        cam.targetTexture = rt;

        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:AnimalInfo", new[] { "Assets/_Project/Data/Animals" }))
        {
            var a = AssetDatabase.LoadAssetAtPath<AnimalInfo>(AssetDatabase.GUIDToAssetPath(guid));
            if (a == null || a.prefab == null) continue;

            var go = (GameObject)Object.Instantiate(a.prefab);
            go.transform.rotation = Quaternion.Euler(a.modelRotation);
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool has = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            cam.transform.position = b.center + new Vector3(0.6f, 0.45f, -1f).normalized * size * 1.8f;
            cam.transform.LookAt(b.center);
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(512, 512, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, a.id + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;

            int renderers = go.GetComponentsInChildren<Renderer>().Length;
            string shader = go.GetComponentInChildren<Renderer>()?.sharedMaterial?.shader?.name ?? "-";
            Debug.Log($"[SeaQuest] {a.id}: ukuran asli {b.size}, renderer {renderers}, shader {shader}");
            Object.DestroyImmediate(go);
            n++;
        }
        cam.targetTexture = null;
        Debug.Log($"[SeaQuest] {n} pratinjau disimpan di {outDir}");
    }
}
