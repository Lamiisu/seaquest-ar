using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Objek tunggal lintas scene (pola GameManager Modul 3): menyimpan pengaturan
/// musik, memutar musik latar, dan mencatat hewan yang sudah ditemukan.
/// </summary>
public class AppState : MonoBehaviour
{
    public static AppState Instance { get; private set; }

    private const string KeyMusicOn = "music_on";
    private const string KeyMusicVolume = "music_volume";
    private const string KeyFound = "found_animals";

    private AudioSource _music;
    private float _musicFade = 1f; // naik dari 0 ke 1 saat musik pertama kali mulai

    public AppConfig Config { get; private set; }
    public bool MusicOn { get; private set; }
    public float MusicVolume { get; private set; }

    public event Action OnSettingsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Config = Resources.Load<AppConfig>("AppConfig");
        if (Config == null)
            Debug.LogWarning("[AppState] Resources/AppConfig tidak ditemukan.");

        MusicOn = PlayerPrefs.GetInt(KeyMusicOn, 1) == 1;
        MusicVolume = PlayerPrefs.GetFloat(KeyMusicVolume, 0.6f);

        _music = gameObject.AddComponent<AudioSource>();
        _music.loop = true;
        _music.playOnAwake = false;
        _music.clip = Config != null ? Config.backgroundMusic : null;
        ApplyMusic();
        if (_music.clip != null) StartCoroutine(StartMusicAfterTelkom());
    }

    /// <summary>
    /// Musik baru mulai setelah logo Telkom selesai (saat splash SeaQuest muncul), lalu naik pelan.
    /// Logo Telkom dibuat sesudah scene pertama dimuat, jadi tunggu satu frame dulu sebelum mengecek.
    /// </summary>
    private IEnumerator StartMusicAfterTelkom()
    {
        yield return null;
        while (TelkomSplash.Showing) yield return null;
        _musicFade = 0f;
        ApplyMusic();
        _music.Play();
        while (_musicFade < 1f)
        {
            _musicFade = Mathf.Min(1f, _musicFade + Time.unscaledDeltaTime / 1.2f);
            _music.volume = MusicVolume * _musicFade;
            yield return null;
        }
    }

    public void SetMusicOn(bool on)
    {
        MusicOn = on;
        PlayerPrefs.SetInt(KeyMusicOn, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMusic();
    }

    public void SetMusicVolume(float volume)
    {
        MusicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(KeyMusicVolume, MusicVolume);
        PlayerPrefs.Save();
        ApplyMusic();
    }

    private void ApplyMusic()
    {
        if (_music != null)
        {
            _music.volume = MusicVolume * _musicFade;
            _music.mute = !MusicOn;
        }
        OnSettingsChanged?.Invoke();
    }

    /// <summary>Mencatat hewan yang pernah dipindai, bertahan setelah aplikasi ditutup.</summary>
    public void MarkFound(string animalId)
    {
        string all = PlayerPrefs.GetString(KeyFound, string.Empty);
        if (("," + all + ",").Contains("," + animalId + ",")) return;
        all = string.IsNullOrEmpty(all) ? animalId : all + "," + animalId;
        PlayerPrefs.SetString(KeyFound, all);
        PlayerPrefs.Save();
    }

    public int FoundCount
    {
        get
        {
            string all = PlayerPrefs.GetString(KeyFound, string.Empty);
            return string.IsNullOrEmpty(all) ? 0 : all.Split(',').Length;
        }
    }
}
