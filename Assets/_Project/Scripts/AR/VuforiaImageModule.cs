using System;
using System.Collections.Generic;
using UnityEngine;
using Vuforia;

/// <summary>
/// Modul pemindai halaman buku memakai Vuforia Engine.
/// Image target dibuat saat aplikasi berjalan dari gambar marker di AnimalInfo.markerTexture,
/// jadi tidak perlu database dari Target Manager. Saat target terlacak, model 3D hewan muncul
/// di atasnya dan OnAnimalFound dipicu agar UI menampilkan kartu informasi.
/// License key diisi di Assets/Resources/VuforiaConfiguration (Window → Vuforia Configuration).
/// </summary>
public class VuforiaImageModule : ScanModuleBase
{
    [SerializeField] private AnimalDatabase database;
    [Tooltip("Database device dari Vuforia Target Manager, relatif ke StreamingAssets.")]
    [SerializeField] private string databasePath = "Vuforia/SeaQuestV3.xml";
    [Tooltip("Lama marker harus terlacak sebelum kartu info muncul.")]
    [SerializeField] private float requiredTrackingSeconds = 0.5f;
    [SerializeField] private int pointsPerAnimal = 10;

    public override event Action<string, int> OnObjectiveCompleted;
    public override event Action<string> OnSessionError;
    public override event Action<AnimalInfo> OnAnimalFound;
    public override event Action<AnimalInfo> OnAnimalLost;

    private bool _running;
    private bool _targetsCreated;
    private string _lastReported;
    private readonly Dictionary<string, AnimalInfo> _byTarget = new Dictionary<string, AnimalInfo>();
    private readonly Dictionary<string, bool> _tracked = new Dictionary<string, bool>();
    private readonly Dictionary<string, float> _dwell = new Dictionary<string, float>();
    private readonly Dictionary<string, GameObject> _models = new Dictionary<string, GameObject>();
    private readonly List<ObserverBehaviour> _targets = new List<ObserverBehaviour>();
    private readonly HashSet<string> _completed = new HashSet<string>();

    public override void Initialize(string storyId)
    {
        _completed.Clear();
        _dwell.Clear();
        _lastReported = null;
    }

    public override void StartSession()
    {
        if (_running) return;
        if (database == null || database.animals.Count == 0)
        {
            Fail("Data hewan belum diisi.");
            return;
        }
        _running = true;
        VuforiaApplication.Instance.OnVuforiaInitialized += HandleInitialized;
        // Vuforia memakai "Delayed Initialization": kamera dan mesin AR baru dinyalakan di layar scan,
        // tidak sejak menu dibuka, supaya menu dan Jelajah tidak terbebani kamera.
        if (!VuforiaApplication.Instance.IsInitialized) VuforiaApplication.Instance.Initialize();
        if (VuforiaApplication.Instance.IsRunning) CreateTargets();
        else VuforiaApplication.Instance.OnVuforiaStarted += CreateTargets;
    }

    public override void StopSession()
    {
        _running = false;
        if (VuforiaApplication.Instance != null)
        {
            VuforiaApplication.Instance.OnVuforiaStarted -= CreateTargets;
            VuforiaApplication.Instance.OnVuforiaInitialized -= HandleInitialized;
        }
        foreach (ObserverBehaviour t in _targets)
            if (t != null) t.OnTargetStatusChanged -= HandleStatus;
    }

    private void OnDestroy() => StopSession();

    private void HandleInitialized(VuforiaInitError error)
    {
        if (error == VuforiaInitError.NONE) return;
        string msg = error.ToString().Contains("LICENSE")
            ? "License key Vuforia belum diisi atau tidak valid."
            : "Vuforia gagal berjalan: " + error;
        Fail(msg);
    }

    private void CreateTargets()
    {
        if (_targetsCreated || !_running) return;
        _targetsCreated = true;

        int made = 0;
        foreach (AnimalInfo animal in database.animals)
        {
            if (animal == null) continue;
            try
            {
                ImageTargetBehaviour target = CreateTarget(animal);
                if (target == null) continue;
                target.OnTargetStatusChanged += HandleStatus;
                _targets.Add(target);
                _byTarget[animal.referenceImageName] = animal;

                GameObject model = AnimalModelSpawner.SpawnFitted(animal, target.transform, faceCamera: true);
                model.SetActive(false);
                _models[animal.referenceImageName] = model;
                made++;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[VuforiaScan] Marker {animal.referenceImageName} gagal dibuat: {e.Message}");
            }
        }

        if (made == 0) Fail("Tidak ada marker yang bisa dipakai.");
        else Debug.Log($"[VuforiaScan] {made} marker siap dipindai.");
    }

    /// <summary>
    /// Utamakan target dari database Target Manager (StreamingAssets/Vuforia/SeaQuestV3.xml);
    /// kalau database belum diimpor, buat target langsung dari gambar marker.
    /// </summary>
    private ImageTargetBehaviour CreateTarget(AnimalInfo animal)
    {
        if (!string.IsNullOrEmpty(databasePath))
        {
            try
            {
                var t = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(databasePath, animal.referenceImageName);
                if (t != null) return t;
            }
            catch (Exception e)
            {
                Debug.Log($"[VuforiaScan] {animal.referenceImageName} tidak ada di {databasePath} ({e.Message}), pakai gambar marker.");
            }
        }
        if (animal.markerTexture == null) return null;
        return VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(
            animal.markerTexture, animal.markerWidth, animal.referenceImageName);
    }

    private void HandleStatus(ObserverBehaviour behaviour, TargetStatus status)
    {
        string key = behaviour.TargetName;
        // Hanya TRACKED (gambar benar-benar terlihat kamera). EXTENDED_TRACKED tidak dihitung,
        // supaya model hilang saat marker tidak di-scan lagi dan tidak menumpuk di posisi lama.
        bool tracked = status.Status == Status.TRACKED;
        _tracked[key] = tracked;
        if (tracked)
        {
            _lostAt.Remove(key);
            if (_models.TryGetValue(key, out GameObject model) && model != null) model.SetActive(true);
        }
        else
        {
            if (!_lostAt.ContainsKey(key)) _lostAt[key] = Time.unscaledTime;
            _dwell[key] = 0f;
        }
    }

    // jeda singkat sebelum model disembunyikan, supaya tidak berkedip saat tracking goyang sesaat
    private const float HideAfterLost = 0.3f;
    private readonly System.Collections.Generic.Dictionary<string, float> _lostAt = new System.Collections.Generic.Dictionary<string, float>();
    private readonly System.Collections.Generic.List<string> _hideNow = new System.Collections.Generic.List<string>();

    private void HideLostModels()
    {
        _hideNow.Clear();
        foreach (var kv in _lostAt)
            if (Time.unscaledTime - kv.Value >= HideAfterLost) _hideNow.Add(kv.Key);
        foreach (string key in _hideNow)
        {
            _lostAt.Remove(key);
            if (_models.TryGetValue(key, out GameObject model) && model != null) model.SetActive(false);
        }
    }

    private void Update()
    {
        if (!_running) return;
        HideLostModels();

        foreach (var kv in _tracked)
        {
            string key = kv.Key;
            if (!kv.Value)
            {
                if (_lastReported == key)
                {
                    _lastReported = null;
                    _byTarget.TryGetValue(key, out AnimalInfo lost);
                    OnAnimalLost?.Invoke(lost);
                }
                continue;
            }

            _dwell.TryGetValue(key, out float t);
            t += Time.deltaTime;
            _dwell[key] = t;
            if (t >= requiredTrackingSeconds && _lastReported != key) Report(key);
        }
    }

    private void Report(string key)
    {
        if (!_byTarget.TryGetValue(key, out AnimalInfo animal)) return;
        _lastReported = key;
        OnAnimalFound?.Invoke(animal);
        if (_completed.Add(animal.id))
            OnObjectiveCompleted?.Invoke(animal.id, pointsPerAnimal);
    }

    private void Fail(string message)
    {
        Debug.LogWarning($"[VuforiaScan] {message}");
        OnSessionError?.Invoke(message);
    }
}
