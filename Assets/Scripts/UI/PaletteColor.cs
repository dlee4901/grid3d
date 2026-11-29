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
        _palette.Changed += Apply;
        Apply();
    }

    private void OnDisable() => _palette.Changed -= Apply;

    private void Apply() => _graphic.color = _palette.ColorFor(_role);
}
