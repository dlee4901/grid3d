using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class ButtonFrame : MonoBehaviour
{
    [SerializeField] private UIPalette _palette;
    [SerializeField] private Image _fill;
    [SerializeField] private Image _border;
    [SerializeField] private bool _controlsPanel;

    private bool _pressed;
    private bool _on;
    private Color? _borderOverride;

    private void OnEnable()
    {
        if (_palette == null) return;
        _palette.Changed += Apply;
        Apply();
    }

    private void OnDisable()
    {
        if (_palette != null) _palette.Changed -= Apply;
    }

    public void SetPressed(bool pressed)
    {
        _pressed = pressed;
        Apply();
    }

    public void SetOn(bool on)
    {
        _on = on;
        Apply();
    }

    public void SetBorderOverride(Color? color)
    {
        _borderOverride = color;
        Apply();
    }

    private Color LitColor => _controlsPanel ? _palette.ControlsLit : _palette.Lit;

    private void Apply()
    {
        if (_palette == null) return;
        if (_fill != null) _fill.color = _palette.ButtonFill;
        if (_border != null) _border.color = BorderColor();
    }

    private Color BorderColor()
    {
        if (_pressed) return LitColor;
        if (_borderOverride.HasValue) return _borderOverride.Value;
        if (_on) return LitColor;
        return _palette.ButtonBorder;
    }
}
