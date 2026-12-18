using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Isi aplikasi: Resources/WebContent.json (bawaan, termasuk soal kuis), lalu teks hewannya ditimpa data dari
/// API web Laravel lewat ServerContent bila tersedia.
/// </summary>
[Serializable]
public class WebContent
{
    [Serializable]
    public class Info { public string ciri, rumah, makanan, peran, tahukah; }

    [Serializable]
    public class Quiz { public string q; public string[] options; public int answer; }

    [Serializable]
    public class Animal
    {
        public string id, slug, name, latin, color, tagline;
        public int page;
        public Info info;
        public Quiz quiz;
    }

    [Serializable]
    public class Food { public string id, food; }

    public List<Animal> animals = new List<Animal>();
    public List<Food> food = new List<Food>();

    public static WebContent Load()
    {
        var text = Resources.Load<TextAsset>("WebContent");
        WebContent content = text != null ? JsonUtility.FromJson<WebContent>(text.text) : new WebContent();
        ServerContent.Apply(content); // teks terbaru dari web Laravel kalau pernah tersambung
        return content;
    }

    public Animal Find(string id) => animals.Find(a => a.id == id);

    // ---- koleksi "sudah kenal" = hewan yang sudah terbuka (kuis setelah scan dijawab benar) ----
    private const string KeyKnown = "seaquest.kenal";

    public static bool IsKnown(string id) => ("," + PlayerPrefs.GetString(KeyKnown, "") + ",").Contains("," + id + ",");

    public static void MarkKnown(string id)
    {
        if (IsKnown(id)) return;
        string all = PlayerPrefs.GetString(KeyKnown, "");
        PlayerPrefs.SetString(KeyKnown, string.IsNullOrEmpty(all) ? id : all + "," + id);
        PlayerPrefs.Save();
    }

    /// <summary>Mengunci lagi semua hewan (untuk demo dari awal).</summary>
    public static void ResetKnown()
    {
        PlayerPrefs.DeleteKey(KeyKnown);
        PlayerPrefs.Save();
    }

    /// <summary>Membuka semua hewan sekaligus (untuk demo).</summary>
    public void UnlockAll()
    {
        foreach (Animal a in animals) MarkKnown(a.id);
    }

    /// <summary>
    /// Unlock berurutan mengikuti urutan halaman buku: hewan pertama selalu boleh dibuka,
    /// hewan berikutnya baru boleh dibuka setelah hewan sebelumnya terbuka.
    /// </summary>
    public bool CanUnlock(string id)
    {
        int i = animals.FindIndex(a => a.id == id);
        if (i <= 0) return true;
        return IsKnown(animals[i - 1].id);
    }

    /// <summary>Hewan sebelumnya yang harus dibuka dulu (null bila tidak ada).</summary>
    public Animal Previous(string id)
    {
        int i = animals.FindIndex(a => a.id == id);
        return i > 0 ? animals[i - 1] : null;
    }

    /// <summary>Hewan terkunci pertama menurut urutan (yang harus dikerjakan sekarang).</summary>
    public Animal NextToUnlock() => animals.Find(a => !IsKnown(a.id));

    public int KnownCount()
    {
        int n = 0;
        foreach (Animal a in animals) if (IsKnown(a.id)) n++;
        return n;
    }
}
