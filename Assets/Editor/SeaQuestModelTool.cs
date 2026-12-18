using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu SeaQuest → Pasang Model 3D dari Folder.
/// Mencari model (GLB/GLTF/FBX/OBJ, mis. hasil Tencent Hunyuan3D) di Assets/_Project/Models
/// dan memasangnya ke kolom Prefab tiap AnimalInfo berdasarkan nama file.
/// Nama file cukup mengandung id hewan, mis. ikan_badut.glb, 02_ikan_badut.glb, atau "Ikan Badut.fbx".
/// </summary>
public static class SeaQuestModelTool
{
    public const string ModelFolder = "Assets/_Project/Models";
    private const string AnimalFolder = "Assets/_Project/Data/Animals";

    [MenuItem("SeaQuest/Pasang Model 3D dari Folder")]
    public static void AssignFromFolder()
    {
        string[] modelGuids = AssetDatabase.FindAssets("t:GameObject", new[] { ModelFolder });
        int assigned = 0;
        var missing = new System.Text.StringBuilder();

        foreach (string guid in AssetDatabase.FindAssets("t:AnimalInfo", new[] { AnimalFolder }))
        {
            var animal = AssetDatabase.LoadAssetAtPath<AnimalInfo>(AssetDatabase.GUIDToAssetPath(guid));
            if (animal == null) continue;

            GameObject found = null;
            foreach (string mg in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(mg);
                string name = Normalize(Path.GetFileNameWithoutExtension(path));
                if (!name.Contains(animal.id)) continue;
                found = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
                if (found != null) break;
            }

            if (found != null)
            {
                animal.prefab = found;
                EditorUtility.SetDirty(animal);
                assigned++;
            }
            else
            {
                missing.AppendLine("• " + animal.displayName + "  (nama file harus mengandung \"" + animal.id + "\")");
            }
        }

        AssetDatabase.SaveAssets();
        string msg = $"{assigned} model dipasang.";
        if (missing.Length > 0) msg += "\n\nBelum ada model untuk:\n" + missing;
        Debug.Log("[SeaQuest] " + msg);
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("SeaQuest", msg, "OK");
    }

    private static string Normalize(string s) =>
        s.ToLowerInvariant().Replace(' ', '_').Replace('-', '_');
}
