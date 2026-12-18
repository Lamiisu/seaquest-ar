using UnityEngine;

/// <summary>
/// Konfigurasi aplikasi (pola ApiConfig Modul 7): diubah di Inspector tanpa kompilasi ulang.
/// Aset harus berada di Assets/_Project/Resources/AppConfig.asset.
/// </summary>
[CreateAssetMenu(fileName = "AppConfig", menuName = "SeaQuest/App Config")]
public class AppConfig : ScriptableObject
{
    [Header("Audio")]
    public AudioClip backgroundMusic;

    [Header("Data")]
    public AnimalDatabase animals;

    [Header("Server web (API PWI 2)")]
    [Tooltip("Alamat API Laravel tanpa garis miring di akhir, contoh http://203.0.113.10/api. Kosong = hanya data bawaan.")]
    public string apiBaseUrl = "";

    [Tooltip("Batas waktu menunggu server (detik). Lewat dari ini aplikasi memakai data tersimpan.")]
    [Range(2f, 20f)] public float apiTimeoutSeconds = 6f;
}
