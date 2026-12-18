using System.IO;
using UnityEditor;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Menu SeaQuest → Isi Marker dari Folder.
/// Memasukkan semua gambar di Assets/_Project/Markers ke Reference Image Library.
/// Marker = potongan ilustrasi hewan (bagian kiri halaman buku: judul + gambar hewan),
/// bukan satu halaman penuh. Nama file harus sama dengan AnimalInfo.referenceImageName
/// (mis. 02_ikan_badut.png).
/// </summary>
public static class SeaQuestMarkerTool
{
    public const string LibraryPath = "Assets/_Project/AR/ReferenceImageLibrary.asset";
    public const string MarkerFolder = "Assets/_Project/Markers";
    // Lebar SATU halaman buku saat dicetak (meter). A4 landscape = 0.297. Ubah bila ukuran cetak berbeda.
    private const float PageWidthMeters = 0.297f;
    // Berkas berisi baris "nama=pecahan": bagian lebar halaman yang dipakai marker itu (default 1).
    private const string FractionFile = MarkerFolder + "/marker_fractions.txt";

    private static System.Collections.Generic.Dictionary<string, float> LoadFractions()
    {
        var map = new System.Collections.Generic.Dictionary<string, float>();
        if (!File.Exists(FractionFile)) return map;
        foreach (string line in File.ReadAllLines(FractionFile))
        {
            string l = line.Trim();
            if (l.Length == 0 || l.StartsWith("#")) continue;
            string[] kv = l.Split('=');
            if (kv.Length == 2 && float.TryParse(kv[1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float f))
                map[kv[0].Trim()] = f;
        }
        return map;
    }

    [MenuItem("SeaQuest/Isi Marker dari Folder")]
    public static void FillFromFolder()
    {
        var lib = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(LibraryPath);
        if (lib == null)
        {
            EditorUtility.DisplayDialog("SeaQuest", "ReferenceImageLibrary tidak ditemukan di " + LibraryPath, "OK");
            return;
        }

        while (lib.count > 0) lib.RemoveAt(0);

        int added = 0;
        var fractions = LoadFractions();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MarkerFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            // Marker harus diimpor apa adanya: tanpa diubah ke ukuran pangkat dua dan tanpa kompresi.
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.npotScale != TextureImporterNPOTScale.None ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.mipmapEnabled)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) continue;

            lib.Add();
            int i = lib.count - 1;
            string name = Path.GetFileNameWithoutExtension(path);
            float width = PageWidthMeters * (fractions.TryGetValue(name, out float f) ? f : 1f);
            lib.SetName(i, name);
            lib.SetTexture(i, tex, false);
            lib.SetSpecifySize(i, true);
            lib.SetSize(i, new Vector2(width, width * srcH / srcW));
            added++;
        }

        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SeaQuest] {added} marker dimasukkan ke Reference Image Library.");
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("SeaQuest", $"{added} marker dimasukkan.", "OK");
    }
}
