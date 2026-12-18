using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bingkai bidik di layar scan: empat sudut putih yang berdenyut pelan.
/// Bentuknya melebar seperti marker (ilustrasi hewan + kolom kotak pertama),
/// supaya pengguna tahu bagian halaman mana yang harus masuk ke kamera.
/// </summary>
public class ScanGuide : MonoBehaviour
{
    private const float Width = 900f;
    private const float Height = 710f;   // rasio marker ~0,21 x 0,166 m
    private const float Arm = 110f;
    private const float Thick = 14f;

    private Vector3 _baseScale;

    public static GameObject Create(Transform parent)
    {
        var go = new GameObject("AimFrame", typeof(RectTransform), typeof(ScanGuide));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.SetAsFirstSibling(); // di belakang tombol, panel petunjuk, dan kartu info
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 120f);
        rt.sizeDelta = new Vector2(Width, Height);

        for (int sx = -1; sx <= 1; sx += 2)
        for (int sy = -1; sy <= 1; sy += 2)
        {
            Vector2 corner = new Vector2(sx * Width * 0.5f, sy * Height * 0.5f);
            Bar(rt, corner + new Vector2(-sx * Arm * 0.5f, -sy * Thick * 0.5f), new Vector2(Arm, Thick));
            Bar(rt, corner + new Vector2(-sx * Thick * 0.5f, -sy * Arm * 0.5f), new Vector2(Thick, Arm));
        }
        return go;
    }

    private static void Bar(RectTransform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Bar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.9f);
        img.raycastTarget = false;
    }

    private void Awake() => _baseScale = transform.localScale;

    private void Update()
    {
        float s = 1f + Mathf.Sin(Time.unscaledTime * 2.4f) * 0.025f;
        transform.localScale = _baseScale * s;
    }
}
