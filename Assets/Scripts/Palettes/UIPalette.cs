using System;
using UnityEngine;

public enum UIColorRole { PanelFace, TooltipFace }

[CreateAssetMenu(fileName = "UIPalette", menuName = "Grid3D/UI Palette")]
public class UIPalette : ScriptableObject
{
    [Header("Panels")]
    [SerializeField] private Color32 _panelFace = new(128, 128, 128, 128);
    [SerializeField] private Color32 _tooltipFace = new(128, 128, 128, 255);

    [Header("Buttons")]
    [SerializeField] private Color32 _buttonFill = new(64, 64, 64, 255);
    [SerializeField] private Color32 _buttonBorder = new(160, 160, 160, 255);
    [SerializeField] private Color32 _lit = new(255, 255, 255, 255);

    [SerializeField] private Color32 _controlsLit = new(255, 255, 255, 255);

    [Header("Teams")]
    [SerializeField] private Color32 _ally = new(48, 144, 255, 255);
    [SerializeField] private Color32 _neutral = new(176, 96, 255, 255);
    [SerializeField] private Color32 _enemy = new(230, 50, 60, 255);

    [Header("Counters")]
    [SerializeField] private Color32 _captureCounter = new(160, 160, 112, 255);

    public event Action Changed;

    public Color32 ButtonFill => _buttonFill;
    public Color32 ButtonBorder => _buttonBorder;
    public Color32 Lit => _lit;
    public Color32 ControlsLit => _controlsLit;
    public Color32 CaptureCounter => _captureCounter;

    public Color32 ColorFor(UIColorRole role) => role switch
    {
        UIColorRole.PanelFace => _panelFace,
        UIColorRole.TooltipFace => _tooltipFace,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    public Color32 TeamColorFor(Entity entity, int viewerSide)
        => entity.TryGetComponent<ControlComponent>(out var control) && control.PlayerController != 0
            ? TeamColorForSide(control.Side, viewerSide)
            : _neutral;

    public Color32 TeamColorForSide(int side, int viewerSide)
        => side == 0 ? _neutral : side == viewerSide ? _ally : _enemy;

    private void OnValidate() => Changed?.Invoke();
}
