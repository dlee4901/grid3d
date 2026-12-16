using UnityEngine;

public class VfxInstance : LoggableBehaviour
{
    [SerializeField] private float _duration = 1f;
    [SerializeField] private bool _loop;

    public float Duration => _duration;
    public bool Loop => _loop;

    private float _destroyAt;

    private void OnEnable()
    {
        if (_loop) return;
        var lifetime = _duration > 0f ? _duration : 1f;
        _destroyAt = Time.time + lifetime;
    }

    private void Update()
    {
        if (_loop) return;
        if (Time.time < _destroyAt) return;
        Destroy(gameObject);
    }
}
