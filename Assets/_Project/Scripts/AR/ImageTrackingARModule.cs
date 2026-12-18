using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

/// <summary>
/// Modul AR image tracking (AR Foundation + ARCore), mengimplementasikan IARModule.
/// Saat halaman buku terdeteksi, model 3D hewan muncul di atasnya dan
/// OnAnimalFound dipicu agar UI menampilkan kartu informasi.
/// </summary>
public class ImageTrackingARModule : ScanModuleBase
{
    [Header("AR Foundation")]
    [SerializeField] private ARSession arSession;
    [SerializeField] private ARTrackedImageManager imageManager;

    [Header("Data")]
    [SerializeField] private AnimalDatabase database;

    [Header("Deteksi")]
    [Tooltip("Lama marker harus terlacak stabil sebelum kartu info muncul.")]
    [SerializeField] private float requiredTrackingSeconds = 0.8f;
    [SerializeField] private int pointsPerAnimal = 10;

    public override event Action<string, int> OnObjectiveCompleted;
    public override event Action<string> OnSessionError;
    /// <summary>Dipicu saat seekor hewan terdeteksi stabil.</summary>
    public override event Action<AnimalInfo> OnAnimalFound;
    /// <summary>Dipicu saat marker hewan terakhir hilang dari kamera.</summary>
    public override event Action<AnimalInfo> OnAnimalLost;

    private bool _running;
    private bool _subscribed;
    private Coroutine _startRoutine;
    private string _lastReported;

    private readonly Dictionary<string, float> _dwell = new Dictionary<string, float>();
    private readonly Dictionary<string, GameObject> _spawned = new Dictionary<string, GameObject>();
    private readonly HashSet<string> _completed = new HashSet<string>();

    private void Awake()
    {
        if (imageManager != null) imageManager.enabled = false;
        if (arSession != null) arSession.enabled = false;
    }

    private void OnDestroy() => Unsubscribe();

    public override void Initialize(string storyId)
    {
        _dwell.Clear();
        _completed.Clear();
        _lastReported = null;
    }

    public override void StartSession()
    {
        if (_running || _startRoutine != null) return;
        if (arSession == null || imageManager == null)
        {
            Fail("Konfigurasi AR belum lengkap.");
            return;
        }
        if (imageManager.referenceLibrary == null || imageManager.referenceLibrary.count == 0)
        {
            Fail("Belum ada gambar marker. Isi Reference Image Library lebih dulu.");
            return;
        }
        _startRoutine = StartCoroutine(StartRoutine());
    }

    public override void StopSession()
    {
        if (_startRoutine != null) { StopCoroutine(_startRoutine); _startRoutine = null; }
        _running = false;
        Unsubscribe();
        foreach (var kv in _spawned) if (kv.Value != null) Destroy(kv.Value);
        _spawned.Clear();
        _dwell.Clear();
        if (imageManager != null) imageManager.enabled = false;
        if (arSession != null) arSession.enabled = false;
    }

    private IEnumerator StartRoutine()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            bool done = false, granted = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => { granted = true; done = true; };
            callbacks.PermissionDenied += _ => done = true;
            callbacks.PermissionDeniedAndDontAskAgain += _ => done = true;
            Permission.RequestUserPermission(Permission.Camera, callbacks);
            while (!done) yield return null;
            if (!granted)
            {
                _startRoutine = null;
                Fail("Izin kamera ditolak. Aktifkan lewat Pengaturan aplikasi.");
                yield break;
            }
        }
#endif
        if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
            yield return ARSession.CheckAvailability();

        if (ARSession.state == ARSessionState.Unsupported)
        {
            _startRoutine = null;
            Fail("Perangkat ini tidak mendukung AR (ARCore).");
            yield break;
        }
        if (ARSession.state == ARSessionState.NeedsInstall)
        {
            yield return ARSession.Install();
            if (ARSession.state == ARSessionState.NeedsInstall || ARSession.state == ARSessionState.Unsupported)
            {
                _startRoutine = null;
                Fail("Google Play Services for AR belum terpasang.");
                yield break;
            }
        }

        arSession.enabled = true;
        imageManager.enabled = true;
        imageManager.trackablesChanged.AddListener(OnTrackablesChanged);
        _subscribed = true;
        _running = true;
        _startRoutine = null;
        Debug.Log("[ImageTrackingAR] Sesi dimulai, memindai halaman buku...");
        StartCoroutine(UseSharperCameraImage());
    }

    /// <summary>
    /// ARCore mencari marker di gambar kamera untuk CPU, yang bawaannya hanya 640x480.
    /// Ilustrasi buku bergaya halus dan punya sedikit titik tajam, jadi resolusi lebih
    /// tinggi (maks. 1920 px) membuat marker lebih mudah dikenali dari jarak normal.
    /// </summary>
    private IEnumerator UseSharperCameraImage()
    {
        ARCameraManager cam = FindFirstObjectByType<ARCameraManager>();
        if (cam == null) yield break;

        float waited = 0f;
        while (cam.subsystem == null || !cam.subsystem.running || ARSession.state < ARSessionState.SessionInitializing)
        {
            waited += Time.unscaledDeltaTime;
            if (waited > 10f || !_running) yield break;
            yield return null;
        }
        yield return null;

        var configs = cam.GetConfigurations(Unity.Collections.Allocator.Temp);
        try
        {
            XRCameraConfiguration best = default;
            bool found = false;
            if (configs.IsCreated)
            foreach (XRCameraConfiguration c in configs)
            {
                if (c.width > 1920) continue;
                if (c.framerate.HasValue && c.framerate.Value > 30) continue;
                if (!found || c.width * c.height > best.width * best.height) { best = c; found = true; }
            }
            if (found)
            {
                cam.currentConfiguration = best;
                Debug.Log($"[ImageTrackingAR] Resolusi kamera untuk deteksi: {best.width}x{best.height}");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[ImageTrackingAR] Gagal mengganti resolusi kamera: {e.Message}");
        }
        finally
        {
            if (configs.IsCreated) configs.Dispose();
        }
    }

    private void Update()
    {
        if (!_running) return;

        foreach (ARTrackedImage img in imageManager.trackables)
        {
            string key = img.referenceImage.name;
            bool tracking = img.trackingState == TrackingState.Tracking;

            if (!tracking)
            {
                _dwell[key] = 0f;
                if (_lastReported == key)
                {
                    _lastReported = null;
                    OnAnimalLost?.Invoke(database != null ? database.FindByImageName(key) : null);
                }
                continue;
            }

            _dwell.TryGetValue(key, out float t);
            t += Time.deltaTime;
            _dwell[key] = t;

            if (t >= requiredTrackingSeconds && _lastReported != key)
                Report(key);
        }
    }

    private void Report(string imageName)
    {
        AnimalInfo animal = database != null ? database.FindByImageName(imageName) : null;
        if (animal == null) return;

        _lastReported = imageName;
        OnAnimalFound?.Invoke(animal);

        if (_completed.Add(animal.id))
            OnObjectiveCompleted?.Invoke(animal.id, pointsPerAnimal);
    }

    private void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (ARTrackedImage img in args.added) ShowModel(img);
        foreach (ARTrackedImage img in args.updated) ShowModel(img);
        foreach (var removed in args.removed)
        {
            string key = removed.Value != null ? removed.Value.referenceImage.name : null;
            if (key != null && _spawned.TryGetValue(key, out GameObject go) && go != null)
                go.SetActive(false);
        }
    }

    private void ShowModel(ARTrackedImage img)
    {
        string key = img.referenceImage.name;
        AnimalInfo animal = database != null ? database.FindByImageName(key) : null;
        if (animal == null) return;

        if (!_spawned.TryGetValue(key, out GameObject go) || go == null)
        {
            go = AnimalModelSpawner.SpawnFitted(animal, img.transform, faceCamera: true);
            _spawned[key] = go;
        }
        go.SetActive(img.trackingState == TrackingState.Tracking);
    }

    private void Fail(string message)
    {
        _running = false;
        Debug.LogWarning($"[ImageTrackingAR] {message}");
        OnSessionError?.Invoke(message);
    }

    private void Unsubscribe()
    {
        if (_subscribed && imageManager != null)
            imageManager.trackablesChanged.RemoveListener(OnTrackablesChanged);
        _subscribed = false;
    }
}
