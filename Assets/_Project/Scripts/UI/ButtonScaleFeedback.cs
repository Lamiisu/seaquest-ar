using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Tombol membal: gepeng saat ditekan, lalu memantul seperti jelly saat dilepas.</summary>
public class ButtonScaleFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private const float Stiffness = 320f;
    private const float Damping = 14f;

    private Vector3 _baseScale;
    private Vector2 _value = Vector2.one;
    private Vector2 _velocity;
    private Vector2 _target = Vector2.one;
    private bool _active;

    private void Awake() => _baseScale = transform.localScale;

    private void Update()
    {
        if (!_active) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
        _velocity += ((_target - _value) * Stiffness - _velocity * Damping) * dt;
        _value += _velocity * dt;
        transform.localScale = new Vector3(_baseScale.x * _value.x, _baseScale.y * _value.y, _baseScale.z);

        if (_target == Vector2.one && _velocity.sqrMagnitude < 0.0004f && (_value - Vector2.one).sqrMagnitude < 0.00001f)
        {
            transform.localScale = _baseScale;
            _active = false; // diam: jangan menimpa animasi lain (mis. PopInChildren)
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _target = new Vector2(0.97f, 0.9f);
        _active = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _target = Vector2.one;
        _velocity += new Vector2(-0.4f, 1.6f);
        _active = true;
    }
}
