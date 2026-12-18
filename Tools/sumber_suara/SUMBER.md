# Sumber efek suara

Semua dari Pixabay (Pixabay Content License: gratis, boleh dipakai di aplikasi, tanpa atribusi wajib).
File asli disimpan di sini; versi yang dipakai aplikasi sudah dipotong (jeda hening di depan dibuang)
dan disimpan sebagai WAV di `Assets/_Project/Resources/Audio`.

| Dipakai sebagai | Judul di Pixabay | Pembuat | Halaman |
|---|---|---|---|
| `sfx_pop.wav` (tiap tombol dipencet) | Bubble Pop 06 | Universfield | https://pixabay.com/sound-effects/film-special-effects-bubble-pop-06-351337/ |
| `musik_giggly_bubbles.mp3` (musik latar, di `Assets/_Project/Audio`) | Giggly Bubbles | GoldenSoundLabs | https://pixabay.com/music/happy-childrens-tunes-giggly-bubbles-222533/ |
| `sfx_blub.wav` (transisi gelembung) | Bubbles Rise | freesound_community | https://pixabay.com/sound-effects/film-special-effects-bubbles-rise-43293/ |

Potong ulang (ffmpeg):

    ffmpeg -i pixabay_universfield-bubble-pop-06-351337.mp3 -ss 0.1 -t 0.3 -af "afade=t=out:st=0.22:d=0.08" -ac 1 ../../Assets/_Project/Resources/Audio/sfx_pop.wav
    ffmpeg -i pixabay_freesound_community-bubbles-rise-43293.mp3 -ss 0.085 -af "afade=t=out:st=0.78:d=0.09" -ac 1 ../../Assets/_Project/Resources/Audio/sfx_blub.wav
    ffmpeg -i pixabay_goldensoundlabs-giggly-bubbles-222533.mp3 -b:a 160k -ar 44100 ../../Assets/_Project/Audio/musik_giggly_bubbles.mp3

Musik latar dipilih yang TIDAK terdaftar Content ID dan bukan buatan AI (dicek 14 Des 2026), supaya video demo
yang diunggah ke YouTube tidak kena klaim otomatis.
