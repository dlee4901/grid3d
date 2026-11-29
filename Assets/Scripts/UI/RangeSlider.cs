using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class RangeSlider : LoggableBehaviour, IPointerDownHandler, IDragHandler
{
    [SerializeField] private RectTransform _track;
    [SerializeField] private RectTransform _fill;
    [SerializeField] private RectTransform _lowHandle;
    [SerializeField] private RectTransform _highHandle;
    [SerializeField] private int _minValue = 1;
    [SerializeField] private int _maxValue = 12;

    private int _low;
    private int _high;
    private bool _draggingLow;
    private bool _single;

    public int Low => _low;
    public int High => _high;

    public event Action Changed;

    public bool Single
    {
        get => _single;
        set
        {
            _single = value;
            _lowHandle.gameObject.SetActive(!value);
            _fill.gameObject.SetActive(!value);
            if (value) _low = _high;
            Layout();
        }
    }

    public void SetValues(int low, int high)
    {
        _high = Mathf.Clamp(high, _minValue, _maxValue);
        _low = _single ? _high : Mathf.Clamp(low, _minValue, _high);
        Layout();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        var value = ValueAt(eventData);
        _draggingLow = PicksLow(value);
        MoveTo(value);
    }

    public void OnDrag(PointerEventData eventData)
    {
        MoveTo(ValueAt(eventData));
    }

    private bool PicksLow(int value)
    {
        if (value < _low) return true;
        if (value > _high) return false;
        if (_low == _high) return value == _maxValue;
        return value - _low <= _high - value;
    }

    private void MoveTo(int value)
    {
        var low = _single ? value : _draggingLow ? Mathf.Min(value, _high) : _low;
        var high = _single ? value : _draggingLow ? _high : Mathf.Max(value, _low);
        if (low == _low && high == _high) return;
        _low = low;
        _high = high;
        Layout();
        Changed?.Invoke();
    }

    private int ValueAt(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_track, eventData.position, eventData.pressEventCamera, out var local);
        var rect = _track.rect;
        var t = Mathf.InverseLerp(rect.xMin, rect.xMax, local.x);
        return Mathf.RoundToInt(Mathf.Lerp(_minValue, _maxValue, t));
    }

    private float Normalized(int value) => (float)(value - _minValue) / (_maxValue - _minValue);

    private void Layout()
    {
        var low = Normalized(_low);
        var high = Normalized(_high);
        Place(_lowHandle, low, low);
        Place(_highHandle, high, high);
        Place(_fill, low, high);
    }

    private static void Place(RectTransform rect, float min, float max)
    {
        rect.anchorMin = new Vector2(min, 0);
        rect.anchorMax = new Vector2(max, 1);
    }
}
