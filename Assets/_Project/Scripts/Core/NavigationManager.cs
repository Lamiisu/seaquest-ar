using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Navigasi asinkron dengan riwayat (Modul 3 dan 6): Push, Replace, Back,
/// dan tombol kembali Android yang diteruskan ke IBackHandler lebih dulu.
/// </summary>
public class NavigationManager : MonoBehaviour
{
    public static NavigationManager Instance { get; private set; }

    [SerializeField] private float minimumLoadingTime = 0.3f;

    private readonly Stack<string> _history = new Stack<string>();
    private bool _isLoading;
    private BubbleTransition _transition;

    public string CurrentScene => SceneManager.GetActiveScene().name;
    public bool CanGoBack => _history.Count > 0;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        // Tombol kembali fisik Android terbaca sebagai Escape pada Input System.
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            HandleBackButton();
    }

    public void Push(string sceneName)
    {
        if (_isLoading) return;
        _history.Push(CurrentScene);
        StartCoroutine(LoadRoutine(sceneName));
    }

    public void Replace(string sceneName)
    {
        if (_isLoading) return;
        _history.Clear();
        StartCoroutine(LoadRoutine(sceneName));
    }

    public bool Back()
    {
        if (_isLoading || _history.Count == 0) return false;
        StartCoroutine(LoadRoutine(_history.Pop()));
        return true;
    }

    private void HandleBackButton()
    {
        foreach (IBackHandler handler in GetBackHandlers())
        {
            if (handler.OnBackPressed()) return;
        }
        if (!Back())
        {
            Debug.Log("[Navigation] Riwayat kosong, keluar aplikasi.");
            Application.Quit();
        }
    }

    private IEnumerable<IBackHandler> GetBackHandlers()
    {
        MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (MonoBehaviour mb in all)
            if (mb is IBackHandler handler) yield return handler;
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        _isLoading = true;
        float start = Time.unscaledTime;
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;
        if (_transition == null) _transition = BubbleTransition.Create(transform);
        yield return _transition.Cover();
        while (op.progress < 0.9f) yield return null;

        float elapsed = Time.unscaledTime - start;
        if (elapsed < minimumLoadingTime)
            yield return new WaitForSecondsRealtime(minimumLoadingTime - elapsed);

        op.allowSceneActivation = true;
        yield return op;
        _isLoading = false;
        Debug.Log($"[Navigation] {sceneName} aktif. Riwayat: {_history.Count} entri.");
        yield return _transition.Reveal();
    }
}
