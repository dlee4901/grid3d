using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum CounterStyle
{
    Default = 0,
    Cost = 2,
    Clock = 3,
    Ring = 4,
    Square = 5,
    Delay = 6,
    StartCooldown = 7
}

public class Counter : MonoBehaviour
{
    [SerializeField] private TMP_Text _text;
    [SerializeField] private Image _icon;
    [SerializeField] private CounterStyle _style;

    [SerializeField] private Sprite _circleSprite;
    [SerializeField] private Sprite _clockSprite;
    [SerializeField] private Sprite _ringSprite;
    [SerializeField] private Sprite _squareSprite;
    [SerializeField] private Sprite _delaySprite;
    [SerializeField] private Sprite _lockSprite;

    private readonly List<Graphic> _graphics = new();

#if UNITY_EDITOR
    private void OnValidate() => ApplyStyle();
#endif

    public void SetStyle(CounterStyle style)
    {
        _style = style;
        ApplyStyle();
    }

    public void SetText(string text)
    {
        _text.text = text;
    }

    public void SetValue(int value)
    {
        _text.text = value.ToString();
    }

    public void SetIconColor(Color color) => _icon.color = color;

    public void SetDimmed(bool dimmed)
    {
        var palette = UIPalette.Active;
        Color tint = Color.white;
        if (dimmed && palette != null) tint = palette.CounterDimmed;
        GetComponentsInChildren(_graphics);
        for (var i = 0; i < _graphics.Count; i++) _graphics[i].canvasRenderer.SetColor(tint);
    }

    private void ApplyStyle()
    {
        Sprite sprite = _circleSprite;
        if (_style == CounterStyle.Clock) sprite = _clockSprite;
        else if (_style == CounterStyle.Ring) sprite = _ringSprite;
        else if (_style == CounterStyle.Square) sprite = _squareSprite;
        else if (_style == CounterStyle.Delay) sprite = _delaySprite;
        else if (_style == CounterStyle.StartCooldown) sprite = _lockSprite;
        _icon.sprite = sprite;

        var palette = UIPalette.Active;
        if (palette == null) return;
        if (_style == CounterStyle.Cost) _icon.color = palette.CounterCost;
        else if (_style == CounterStyle.Clock) _icon.color = palette.CooldownBadge;
        else if (_style == CounterStyle.Ring) _icon.color = palette.CounterCooldown;
        else if (_style == CounterStyle.Delay) _icon.color = palette.DelayBadge;
        else if (_style == CounterStyle.StartCooldown) _icon.color = palette.StartCooldownBadge;
        else _icon.color = palette.CounterDefault;
    }
}
