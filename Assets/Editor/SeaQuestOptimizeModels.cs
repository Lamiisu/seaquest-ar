using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu SeaQuest → Optimasi Model 3D (tekstur terkompresi).
///
/// Importer glTFast memasukkan tekstur di dalam file .glb TANPA kompresi: 1024x1024 RGBA
/// ≈ 5,6 MB per tekstur, 3 tekstur per hewan, 9 hewan ≈ 150 MB memori grafis di layar scan
/// (semua model dimuat sekaligus) dan membuat APK sangat besar.
///
/// Langkah:
/// 1. python Tools/extract_model_textures.py  → menyalin tekstur .glb ke Models/Textures
/// 2. Menu ini: tekstur itu dikompres ASTC untuk Android, dibuat material baru yang memakainya,
///    lalu prefab ringan per hewan (mesh tetap dari .glb) dan AnimalInfo.prefab diarahkan ke sana.
/// Model .glb aslinya tidak diubah. Jalankan lagi setiap kali model .glb diganti.
/// </summary>
public static class SeaQuestOptimizeModels
{
    private const string TextureFolder = SeaQuestModelTool.ModelFolder + "/Textures";
    private const string OutFolder = "Assets/_Project/ModelsRingan";
    private const string AnimalFolder = "Assets/_Project/Data/Animals";
    private const int MaxSize = 1024;

    public static void RunBatch()
    {
        try { Optimize(); EditorApplication.Exit(0); }
        catch (System.Exception e) { Debug.LogError("[OptimasiModel] GAGAL: " + e); EditorApplication.Exit(1); }
    }

    [MenuItem("SeaQuest/Optimasi Model 3D (tekstur terkompresi)")]
    public static void Optimize()
    {
        if (!AssetDatabase.IsValidFolder(OutFolder))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(OutFolder).Replace('\\', '/'), Path.GetFileName(OutFolder));
        AssetDatabase.Refresh();

        int done = 0;
        var log = new System.Text.StringBuilder();
        foreach (string guid in AssetDatabase.FindAssets("t:AnimalInfo", new[] { AnimalFolder }))
        {
            var animal = AssetDatabase.LoadAssetAtPath<AnimalInfo>(AssetDatabase.GUIDToAssetPath(guid));
            if (animal == null) continue;

            string glbPath = FindGlb(animal);
            if (glbPath == null) { log.AppendLine("lewati " + animal.id + ": .glb tidak ditemukan"); continue; }

            GameObject light = BuildLightPrefab(animal.id, glbPath, log);
            if (light == null) continue;
            animal.prefab = light;
            EditorUtility.SetDirty(animal);
            done++;
        }

        CompressMarkers();
        AssetDatabase.SaveAssets();
        Debug.Log($"[OptimasiModel] {done} model ringan dipasang.\n{log}");
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("SeaQuest", $"{done} model memakai tekstur terkompresi.", "OK");
    }

    /// <summary>Cari .glb asli hewan ini (prefab yang terpasang bisa .glb atau prefab ringan lama).</summary>
    private static string FindGlb(AnimalInfo animal)
    {
        string current = animal.prefab != null ? AssetDatabase.GetAssetPath(animal.prefab) : null;
        if (current != null && current.EndsWith(".glb")) return current;
        string candidate = SeaQuestModelTool.ModelFolder + "/" + animal.id + ".glb";
        return File.Exists(candidate) ? candidate : null;
    }

    private static GameObject BuildLightPrefab(string id, string glbPath, System.Text.StringBuilder log)
    {
        var glb = AssetDatabase.LoadMainAssetAtPath(glbPath) as GameObject;
        if (glb == null) { log.AppendLine("lewati " + id + ": .glb tidak bisa dimuat"); return null; }

        Texture2D baseColor = PrepareTexture(id, "baseColor", TextureImporterType.Default, true);
        Texture2D metalRough = PrepareTexture(id, "metallicRoughness", TextureImporterType.Default, false);
        Texture2D normal = PrepareTexture(id, "normal", TextureImporterType.NormalMap, false);
        if (baseColor == null)
        {
            log.AppendLine("lewati " + id + ": tekstur belum diekstrak (jalankan Tools/extract_model_textures.py)");
            return null;
        }

        var replaced = new Dictionary<Material, Material>();
        GameObject temp = Object.Instantiate(glb);
        try
        {
            foreach (Renderer r in temp.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null) continue;
                    if (!replaced.TryGetValue(src, out Material copy))
                    {
                        copy = MakeMaterial(id, replaced.Count, src, baseColor, metalRough, normal);
                        replaced[src] = copy;
                    }
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }

            string prefabPath = $"{OutFolder}/{id}_ringan.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            log.AppendLine($"{id}: {replaced.Count} material, prefab {prefabPath}");
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }
    }

    private static Material MakeMaterial(string id, int index, Material src,
        Texture2D baseColor, Texture2D metalRough, Texture2D normal)
    {
        string path = $"{OutFolder}/{id}_{index}.mat";
        var mat = new Material(src) { name = $"{id}_{index}" };
        foreach (string prop in mat.GetTexturePropertyNames())
        {
            if (src.GetTexture(prop) == null) continue;
            string p = prop.ToLowerInvariant();
            if (p.Contains("basecolor") || p == "_maintex") mat.SetTexture(prop, baseColor);
            else if (p.Contains("metallicroughness") || p.Contains("metallicgloss")) mat.SetTexture(prop, metalRough);
            else if (p.Contains("normal") || p.Contains("bump")) mat.SetTexture(prop, normal);
        }
        var old = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (old != null)
        {
            old.shader = mat.shader;
            old.CopyPropertiesFromMaterial(mat);
            old.shaderKeywords = mat.shaderKeywords;
            Object.DestroyImmediate(mat);
            EditorUtility.SetDirty(old);
            return old;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static Texture2D PrepareTexture(string id, string role, TextureImporterType type, bool srgb)
    {
        string path = null;
        foreach (string ext in new[] { ".jpg", ".png" })
            if (File.Exists($"{TextureFolder}/{id}_{role}{ext}")) path = $"{TextureFolder}/{id}_{role}{ext}";
        if (path == null) return null;

        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = type;
        imp.sRGBTexture = type == TextureImporterType.NormalMap || srgb;
        imp.mipmapEnabled = true;
        imp.isReadable = false;
        imp.maxTextureSize = MaxSize;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.textureCompression = TextureImporterCompression.Compressed;
        imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "Android",
            overridden = true,
            maxTextureSize = MaxSize,
            format = type == TextureImporterType.NormalMap ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6,
            textureCompression = TextureImporterCompression.Compressed,
        });
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>
    /// Gambar marker hanya cadangan (yang dipakai database Vuforia di StreamingAssets),
    /// tapi tetap ikut termuat. Di Android dibatasi 1024 px supaya hemat memori.
    /// </summary>
    private static void CompressMarkers()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Markers" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            TextureImporterPlatformSettings s = imp.GetPlatformTextureSettings("Android");
            if (s.overridden && s.maxTextureSize <= 1024) continue;
            s.overridden = true;
            s.maxTextureSize = 1024;
            s.format = TextureImporterFormat.Automatic;
            s.textureCompression = TextureImporterCompression.Compressed;
            imp.SetPlatformTextureSettings(s);
            imp.SaveAndReimport();
        }
    }
}
