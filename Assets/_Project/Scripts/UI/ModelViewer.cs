using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Penampil model 3D di dalam UI: kamera khusus merender model ke RenderTexture.
/// Geser untuk memutar, cubit (atau roda mouse) untuk memperbesar.
/// </summary>
public class ModelViewer : MonoBehaviour, IDragHandler, IScrollHandler
{
    private Camera _cam;
    private RenderTexture _rt;
    private Transform _stage;
    private RectTransform _area;

    public FloatAndSpin Motion { get; private set; }

    public static ModelViewer Create(RawImage target, AnimalInfo animal)
    {
        var viewer = target.gameObject.AddComponent<ModelViewer>();
        viewer.Setup(target, animal);
        return viewer;
    }

    private void Setup(RawImage target, AnimalInfo animal)
    {
        _area = target.rectTransform;
        var origin = new Vector3(1000f, 0f, 0f); // jauh dari kamera utama

        _stage = new GameObject("ViewerStage").transform;
        _stage.position = origin;

        var holder = new GameObject("Holder").transform;
        holder.SetParent(_stage, false);
        GameObject model = AnimalModelSpawner.SpawnFitted(animal, holder);
        // SpawnFitted menaikkan model untuk AR; di penampil model dipusatkan.
        model.transform.localPosition = Vector3.zero;
        Motion = model.GetComponent<FloatAndSpin>();
        Motion.Rebase();
        holder.localScale = Vector3.one / Mathf.Max(0.001f, animal.modelScale);

        var camGo = new GameObject("ViewerCamera", typeof(Camera));
        camGo.transform.SetParent(_stage, false);
        camGo.transform.localPosition = new Vector3(0f, 0.25f, -2.3f);
        camGo.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
        _cam = camGo.GetComponent<Camera>();
        _cam.clearFlags = CameraClearFlags.SolidColor;
        _cam.backgroundColor = new Color(1f, 1f, 1f, 0f);
        _cam.fieldOfView = 32f;
        _cam.nearClipPlane = 0.1f;
        _cam.farClipPlane = 10f;

        // 640 px dan antialias 2x sudah halus di layar HP, tapi jauh lebih ringan dari 768 px 4x
        _rt = new RenderTexture(640, 640, 16, RenderTextureFormat.ARGB32);
        _rt.antiAliasing = 2;
        _cam.targetTexture = _rt;
        target.texture = _rt;
        target.color = Color.white;
        if (!Application.isPlaying) _cam.Render();
    }

    private void Update()
    {
        // cubitan dua jari; geseran satu jari ditangani OnDrag supaya halaman tidak ikut tergulir
        Gestures.Read(Inside, out _, out float zoom);
        if (Motion != null && !Mathf.Approximately(zoom, 1f) && UnityEngine.InputSystem.Touchscreen.current != null
            && TouchCount() >= 2)
            Motion.ZoomBy(zoom);
    }

    private bool Inside(Vector2 screenPoint) =>
        _area != null && RectTransformUtility.RectangleContainsScreenPoint(_area, screenPoint, null);

    private static int TouchCount()
    {
        int n = 0;
        var screen = UnityEngine.InputSystem.Touchscreen.current;
        if (screen != null)
            foreach (var touch in screen.touches)
                if (touch.press.isPressed) n++;
        return n;
    }

    public void OnDrag(PointerEventData e)
    {
        if (Motion != null && TouchCount() < 2) Motion.Drag(e.delta, _cam);
    }

    public void OnScroll(PointerEventData e)
    {
        if (Motion != null && Mathf.Abs(e.scrollDelta.y) > 0.01f)
            Motion.ZoomBy(e.scrollDelta.y > 0f ? 1.1f : 1f / 1.1f);
    }

    private void OnDestroy()
    {
        if (_stage != null) Kill(_stage.gameObject);
        if (_cam != null) _cam.targetTexture = null;
        if (_rt != null) { _rt.Release(); Kill(_rt); }
    }

    private static void Kill(Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
