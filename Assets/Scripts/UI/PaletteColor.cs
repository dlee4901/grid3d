using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class PaletteColor : MonoBehaviour
{
    [SerializeField] private UIPalette _palette;
    [SerializeField] private UIColorRole _role;
    [SerializeField] private Graphic _graphic;

    private void OnEnable()
    {
        if (_graphic == null) _graphic = GetComponent<Graphic>();
        if (_palette == null) return;
        _palette.Changed += Apply;
        Apply();
    }

    private void OnDisable()
    {
        if (_palette != null) _palette.Changed -= Apply;
    }

    private void Apply()
    {
        if (_palette == null || _graphic == null) return;
        _graphic.color = _palette.ColorFor(_role);
    }
}
