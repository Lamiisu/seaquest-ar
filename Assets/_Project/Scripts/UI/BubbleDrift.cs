using UnityEngine;

/// <summary>Gelembung hiasan yang naik pelan lalu muncul lagi dari bawah.</summary>
public class BubbleDrift : MonoBehaviour
{
    [SerializeField] private float speed = 40f;
    [SerializeField] private float wobble = 12f;

    private RectTransform _rect;
    private float _baseX;
    private float _phase;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _baseX = _rect.anchoredPosition.x;
        _phase = Random.Range(0f, 6.28f);
    }

    private void Update()
    {
        Vector2 p = _rect.anchoredPosition;
        p.y += speed * Time.unscaledDeltaTime;
        p.x = _baseX + Mathf.Sin(Time.unscaledTime + _phase) * wobble;

        RectTransform parent = (RectTransform)_rect.parent;
        float top = parent.rect.height * 0.5f + 80f;
        if (p.y > top) p.y = -parent.rect.height * 0.5f - 80f;
        _rect.anchoredPosition = p;
    }
}
