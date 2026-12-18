using UnityEngine;

/// <summary>
/// Gerak hewan 3D: melayang naik-turun, bergoyang seperti berenang, berputar pelan saat
/// didiamkan. Pengguna bisa memutarnya (geser, tetap meluncur setelah dilepas) dan
/// memperbesarnya (cubit). Dipasang AnimalModelSpawner pada akar model.
/// </summary>
public class FloatAndSpin : MonoBehaviour
{
    [SerializeField] private float floatHeight = 0.01f;
    [SerializeField] private float floatSpeed = 1.5f;
    [SerializeField] private float spinSpeed = 25f;

    private const float DegreesPerScreenWidth = 270f;
    private const float ResumeSpinAfter = 2.5f;
    public const float MinZoom = 0.6f;
    public const float MaxZoom = 2.2f;

    private Vector3 _basePos;
    private Vector3 _baseScale = Vector3.one;
    private Transform _body;
    private Camera _view;
    private Vector2 _velocity; // derajat per detik
    private float _idle = ResumeSpinAfter;
    private int _dragFrame = -1;

    public float Zoom { get; private set; } = 1f;

    private void Awake()
    {
        _baseScale = transform.localScale;
        if (transform.childCount > 0) _body = transform.GetChild(0);
        Rebase();
    }

    /// <summary>Dipanggil bila posisi diubah setelah komponen dipasang (mis. di penampil model).</summary>
    public void Rebase() => _basePos = transform.localPosition;

    /// <summary>Putar mengikuti geseran jari (piksel). view = kamera yang melihat model.</summary>
    public void Drag(Vector2 pixels, Camera view)
    {
        _view = view;
        Vector2 degrees = pixels * (DegreesPerScreenWidth / Mathf.Max(1, Screen.width));
        Turn(degrees);
        _velocity = Vector2.Lerp(_velocity, degrees / Mathf.Max(Time.deltaTime, 0.001f), 0.5f);
        _dragFrame = Time.frameCount;
        _idle = 0f;
    }

    /// <summary>Kalikan perbesaran (1.1 = 10% lebih besar).</summary>
    public void ZoomBy(float factor)
    {
        Zoom = Mathf.Clamp(Zoom * factor, MinZoom, MaxZoom);
        transform.localScale = _baseScale * Zoom;
        _idle = 0f;
    }

    private void Turn(Vector2 degrees)
    {
        Vector3 up = transform.parent != null ? transform.parent.up : Vector3.up;
        Vector3 right = _view != null ? _view.transform.right : Vector3.right;
        transform.Rotate(up, -degrees.x, Space.World);
        transform.Rotate(right, degrees.y, Space.World);
    }

    private void Update()
    {
        float t = Time.time;
        transform.localPosition = _basePos + Vector3.up * (Mathf.Sin(t * floatSpeed) * floatHeight);

        // goyang badan dan ekor seperti berenang
        if (_body != null)
            _body.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 3f, Mathf.Sin(t * 3.2f) * 7f, Mathf.Sin(t * 1.9f) * 4f);

        if (_dragFrame >= Time.frameCount - 1) return;

        _idle += Time.deltaTime;
        if (_velocity.sqrMagnitude > 25f)
        {
            Turn(_velocity * Time.deltaTime);
            _velocity *= Mathf.Exp(-3f * Time.deltaTime);
        }
        else if (_idle > ResumeSpinAfter)
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
        }
    }
}
