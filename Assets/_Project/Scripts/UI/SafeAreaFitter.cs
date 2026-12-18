using UnityEngine;

/// <summary>
/// Menyesuaikan RectTransform agar berada di dalam safe area perangkat (Modul 4).
/// Ada jarak minimum atas/bawah karena di banyak HP Android (layar penuh, kamera berlubang,
/// sudut membulat, status bar yang muncul saat diusap) safe area yang dilaporkan masih 0,
/// sehingga header menempel ke tepi atas layar.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    [Tooltip("Jarak minimum dari tepi atas, sebagai bagian dari tinggi layar.")]
    [SerializeField] private float minTop = 0.035f;
    [Tooltip("Jarak minimum dari tepi bawah (garis navigasi gestur), sebagai bagian dari tinggi layar.")]
    [SerializeField] private float minBottom = 0.015f;

    private RectTransform _rect;
    private Rect _lastSafeArea;
    private ScreenOrientation _lastOrientation;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        Apply();
    }

    private void Update()
    {
        if (Screen.safeArea != _lastSafeArea || Screen.orientation != _lastOrientation)
            Apply();
    }

    private void Apply()
    {
        _lastSafeArea = Screen.safeArea;
        _lastOrientation = Screen.orientation;
        if (Screen.width <= 0 || Screen.height <= 0) return;

        Vector2 min = _lastSafeArea.position;
        Vector2 max = _lastSafeArea.position + _lastSafeArea.size;
        min.x /= Screen.width; min.y /= Screen.height;
        max.x /= Screen.width; max.y /= Screen.height;
        min.y = Mathf.Max(min.y, minBottom);
        max.y = Mathf.Min(max.y, 1f - minTop);

        _rect.anchorMin = min;
        _rect.anchorMax = max;
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
    }
}
