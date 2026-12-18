using System.Collections.Generic;
using UnityEditor;

/// <summary>
/// Teks kartu info hewan, diambil dari kotak "Tahukah Kamu?" di buku
/// "Mengenal Kehidupan di Terumbu Karang" (Figma, halaman 02-10).
/// Menu SeaQuest → Perbarui Teks Hewan dari Buku menulis ulang funFact di aset hewan.
/// </summary>
public static class SeaQuestBookText
{
    public static readonly Dictionary<string, string> Facts = new Dictionary<string, string>
    {
        { "ikan_badut", "Semua ikan badut lahir sebagai jantan. Kalau betina pemimpin kelompok mati, jantan terbesar berubah jadi betina!" },
        { "ikan_kakatua", "Beberapa ikan kakatua bikin \"kantong tidur\" dari lendir saat malam hari buat melindungi diri dari pemangsa." },
        { "ikan_kupu_kupu", "Bintik mirip mata di dekat ekornya mengelabui pemangsa supaya salah menyerang bagian tubuh yang tidak berbahaya." },
        { "penyu_hijau", "Penyu betina balik ke pantai tempat ia menetas untuk bertelur. Disebut \"hijau\" karena warna lemaknya, bukan tempurungnya." },
        { "bintang_laut", "Bintang laut nggak punya otak maupun darah, dan bisa menumbuhkan kembali lengannya yang putus!" },
        { "gurita", "Gurita bisa mengubah warna dan tekstur kulitnya dalam sekejap untuk bersembunyi, dan cerdas banget!" },
        { "kuda_laut", "Pada kuda laut, justru sang ayah yang mengandung telur dan melahirkan anak-anaknya!" },
        { "anemon_laut", "Ikan badut kebal sengatan anemon karena tubuhnya dilapisi lendir pelindung khusus." },
        { "kerang_raksasa", "Kerang raksasa bisa hidup lebih dari 100 tahun dan merupakan kerang terbesar di dunia!" },
    };

    [MenuItem("SeaQuest/Perbarui Teks Hewan dari Buku")]
    public static void Apply()
    {
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:AnimalInfo", new[] { "Assets/_Project/Data/Animals" }))
        {
            var a = AssetDatabase.LoadAssetAtPath<AnimalInfo>(AssetDatabase.GUIDToAssetPath(guid));
            if (a == null || !Facts.TryGetValue(a.id, out string fact)) continue;
            a.funFact = fact;
            EditorUtility.SetDirty(a);
            n++;
        }
        AssetDatabase.SaveAssets();
        UnityEngine.Debug.Log($"[SeaQuest] Teks {n} hewan diperbarui dari buku.");
    }
}
