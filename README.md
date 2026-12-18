# SeaQuest AR

Aplikasi Android *SeaQuest – Mengenal Kehidupan di Terumbu Karang* untuk tugas Pemrograman Perangkat Bergerak Multimedia, Telkom University. Halaman buku SeaQuest menjadi marker: saat dipindai, model 3D hewan muncul di atasnya. Setelah itu anak bisa membaca info hewan, mengerjakan kuis, dan bermain mencocokkan makanan di menu **Jelajah**.

License key Vuforia sengaja dikosongkan di repo ini. Isi dengan key milik sendiri (lihat langkah 4).

## Teknologi

- Unity 6000.0.84f1 (Built-in Render Pipeline, UGUI, TextMeshPro, Input System, glTFast)
- Vuforia Engine 11.4.4, database marker `Assets/StreamingAssets/Vuforia/SeaQuestV3.xml`
- Android minimal API 29 (Android 10)

## Membuka proyek

1. Clone atau unduh repo ini (Code → Download ZIP).
2. Ambil Vuforia Engine 11.4.4 dari https://developer.vuforia.com (Downloads → Vuforia Engine for Unity). Taruh `com.ptc.vuforia.engine-11.4.4.tgz` di folder `Packages/`. File ini tidak ikut di repo karena ukurannya di atas batas GitHub.
3. Buka dengan Unity 6000.0.84f1 (modul Android).
4. Buat license key gratis di https://developer.vuforia.com (License Manager), lalu isi di `Assets/Resources/VuforiaConfiguration.asset` (Window → Vuforia Configuration). Jangan commit key itu ke repo publik.
5. Tekan Play dari scene `MainMenu`. Di Editor, pemindaian memakai webcam laptop.

## Isi utama

- `Assets/_Project/Scenes`: MainMenu, ARScan, Explore, Pameran3D (etalase model, tidak ikut build)
- `Assets/_Project/Scripts`: navigasi (`Core`), pemindaian dan model (`AR`), tampilan (`UI`), data server (`Data`)
- `Assets/Editor`: alat bantu di menu **SeaQuest** di Editor
- `Assets/_Project/Resources/WebContent.json`: teks hewan dan soal kuis
- `Tools/`: skrip Python/Node untuk marker, sprite, avatar tim, dan tekstur model (foto asli tim tidak ikut)

## Menu SeaQuest di Editor

| Menu | Fungsi |
|---|---|
| Coba Scan pakai Webcam | Buka scene scan dengan kamera laptop |
| Pasang Vuforia (marker + scene scan) | Pasang ulang marker dan scene scan |
| Pasang Gaya Buku | Terapkan gaya visual buku ke semua layar |
| Optimasi Model 3D | Pakai versi model ringan dengan tekstur terkompresi |
| Server Web / Uji Koneksi API | Cek koneksi ke API hewan (Laravel) |
| Bukti Semua Halaman (screenshot) | Simpan tangkapan semua layar ke `Builds/Bukti/` |
| Bangun Ulang Proyek | Membuat ulang scene (menimpa perubahan manual) |

## Build APK

Tutup Unity, lalu jalankan:

```
Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod SeaQuestBuilder.BuildApkBatch
```

Hasilnya ada di `Builds/SeaQuestAR.apk`.
