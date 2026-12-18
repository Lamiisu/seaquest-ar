using UnityEngine;

/// <summary>
/// Setiap kali layar menu tampil, anak-anaknya (tombol) muncul satu per satu
/// dengan efek membesar lalu memantul sedikit.
/// Dijalankan di LateUpdate supaya menang atas ButtonScaleFeedback.
/// </summary>
public class PopInChildren : MonoBehaviour
{
    [SerializeField] private float firstDelay = 0.15f;
    [SerializeField] private float stagger = 0.12f;
    [SerializeField] private float duration = 0.4f;

    private float _t;
    private bool _running;

    private void OnEnable()
    {
        _t = 0f;
        _running = true;
        // Skala tidak diubah di sini: ButtonScaleFeedback menyimpan skala awalnya di Awake,
        // dan urutan Awake/OnEnable antar objek tidak pasti. LateUpdate pertama sudah
        // berjalan sebelum frame digambar, jadi tombol tidak sempat terlihat penuh.
    }

    private void LateUpdate()
    {
        if (!_running) return;
        _t += Time.unscaledDeltaTime;
        bool done = true;
        for (int i = 0; i < transform.childCount; i++)
        {
            float k = (_t - firstDelay - i * stagger) / duration;
            if (k < 1f) done = false;
            transform.GetChild(i).localScale = Vector3.one * BackOut(Mathf.Clamp01(k));
        }
        if (done) _running = false;
    }

    private static float BackOut(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
