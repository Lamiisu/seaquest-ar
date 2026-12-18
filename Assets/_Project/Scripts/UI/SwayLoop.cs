using UnityEngine;

/// <summary>
/// Gerak bolak-balik sederhana untuk hiasan: rumput laut bergoyang (putar),
/// judul mengapung (geser naik-turun), atau bintang laut berdenyut (skala).
/// </summary>
public class SwayLoop : MonoBehaviour
{
    [SerializeField] private float angle = 6f;
    [SerializeField] private float moveY;
    [SerializeField] private float pulse;
    [SerializeField] private float speed = 1.2f;
    [SerializeField] private bool randomPhase = true;

    private RectTransform _rect;
    private Vector2 _basePos;
    private Vector3 _baseScale;
    private float _phase;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _basePos = _rect.anchoredPosition;
        _baseScale = _rect.localScale;
        _phase = randomPhase ? Random.Range(0f, 6.28f) : 0f;
    }

    private void Update()
    {
        float s = Mathf.Sin(Time.unscaledTime * speed + _phase);
        if (angle != 0f) _rect.localRotation = Quaternion.Euler(0f, 0f, s * angle);
        if (moveY != 0f) _rect.anchoredPosition = _basePos + new Vector2(0f, s * moveY);
        if (pulse != 0f) _rect.localScale = _baseScale * (1f + s * pulse);
    }
}
