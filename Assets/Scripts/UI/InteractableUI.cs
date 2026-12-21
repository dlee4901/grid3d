using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

public class InteractableUI : LoggableBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public event Action OnPressStarted;
    public event Action OnClickCompleted;
    public event Action OnHoldTriggered;
    public event Action OnHoldEnded;

    [Header("Hold Time")]
    [FormerlySerializedAs("_triggerTime")]
    [FormerlySerializedAs("_hoverTriggerTime")]
    [SerializeField] private float _holdTime = 0.5f;

    [Header("Visual Scales")]
    [SerializeField] private float _hoverScale = 1f;
    [SerializeField] private float _pressScale = 1f;
    [SerializeField] private List<GameObject> _scaleTargets;

    public float HoldTime
    {
        get => _holdTime;
        set => _holdTime = value;
    }

    private ButtonFrame _frame;
    private bool _started;
    private Vector3 _baseScale = Vector3.one;

    private bool _inside;
    private bool _pressed;
    private bool _held;
    private float _pressedFor;

    private void Start()
    {
        var frame = GetComponentInChildren<ButtonFrame>(true);
        if (frame != null && frame.GetComponentInParent<InteractableUI>(true) == this)
        {
            _frame = frame;
        }
        _baseScale = transform.localScale;
        _started = true;
        ApplyVisual();
    }

    private void Update()
    {
        if (!_pressed || _held) return;
        _pressedFor += Time.deltaTime;
        if (_pressedFor < _holdTime) return;
        _held = true;
        OnHoldTriggered?.Invoke();
    }

    private void OnDisable()
    {
        _inside = false;
        CancelPress();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _inside = true;
        ApplyVisual();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _inside = false;
        CancelPress();
        ApplyVisual();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _pressed = true;
        _held = false;
        _pressedFor = 0f;
        ApplyVisual();
        OnPressStarted?.Invoke();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_pressed) return;
        var held = _held;
        CancelPress();
        ApplyVisual();
        if (!held && !eventData.dragging) OnClickCompleted?.Invoke();
    }

    private void CancelPress()
    {
        _pressed = false;
        if (!_held) return;
        _held = false;
        OnHoldEnded?.Invoke();
    }

    private void ApplyVisual()
    {
        if (!_started) return;
        if (_frame != null) _frame.SetPressed(_pressed);
        ChangeScale(_pressed ? _pressScale : _inside ? _hoverScale : 1f);
    }

    private void ChangeScale(float scale)
    {
        if (_scaleTargets == null || _scaleTargets.Count == 0)
        {
            transform.localScale = _baseScale * scale;
            return;
        }
        foreach (var target in _scaleTargets) target.transform.localScale = _baseScale * scale;
    }
}
