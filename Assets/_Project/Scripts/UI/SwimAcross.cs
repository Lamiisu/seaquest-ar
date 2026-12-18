using UnityEngine;

/// <summary>
/// Hiasan menu: hewan berenang menyeberangi layar sambil naik-turun pelan.
/// Sprite digambar menghadap kanan; kalau berenang ke kiri, sprite dibalik.
/// Setelah keluar layar, muncul lagi dari sisi seberang di ketinggian acak.
/// </summary>
public class SwimAcross : MonoBehaviour
{
    [SerializeField] private float speed = 120f;
    [SerializeField] private bool toRight = true;
    [SerializeField] private float bobAmount = 18f;
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private Vector2 yRange = new Vector2(-500f, 500f);
    [SerializeField] private float startDelay;
    [Tooltip("Centang bila gambar aslinya menghadap kiri (ilustrasi buku).")]
    [SerializeField] private bool facesLeft;

    private RectTransform _rect;
    private float _baseY;
    private float _phase;
    private float _wait;
    private Vector3 _scale;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _baseY = _rect.anchoredPosition.y;
        _phase = Random.Range(0f, 6.28f);
        _scale = _rect.localScale;
        _scale.x = Mathf.Abs(_scale.x) * (toRight != facesLeft ? 1f : -1f);
        _rect.localScale = _scale;
        _wait = startDelay;
    }

    private void Update()
    {
        if (_wait > 0f) { _wait -= Time.unscaledDeltaTime; return; }

        float half = ((RectTransform)_rect.parent).rect.width * 0.5f + _rect.rect.width;
        Vector2 p = _rect.anchoredPosition;
        p.x += (toRight ? speed : -speed) * Time.unscaledDeltaTime;
        p.y = _baseY + Mathf.Sin(Time.unscaledTime * bobSpeed + _phase) * bobAmount;

        // ekor sedikit bergoyang supaya terlihat berenang
        _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * bobSpeed * 2f + _phase) * 4f);

        if (toRight ? p.x > half : p.x < -half)
        {
            p.x = toRight ? -half : half;
            _baseY = Random.Range(yRange.x, yRange.y);
            _wait = Random.Range(0.5f, 3f);
        }
        _rect.anchoredPosition = p;
    }
}
