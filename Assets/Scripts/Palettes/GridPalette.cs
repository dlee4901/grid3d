using System;
using UnityEngine;

[Serializable]
public class HighlightGroup
{
    [ColorUsage(false, true)] public Color Color;

    public HighlightGroup(Color color)
    {
        Color = color;
    }
}

[Serializable]
public class SelectableHighlights
{
    [ColorUsage(false, true)] public Color Color = new(4f, 4f, 0f, 1f);
    public float PossibleTargetsOffset = -2f;
}

[CreateAssetMenu(fileName = "GridPalette", menuName = "Grid3D/Grid Palette")]
public class GridPalette : ScriptableObject
{
    [Header("Tiles")]
    [SerializeField] private Color32 _tileFace = new(160, 160, 160, 255);
    [SerializeField] private Color32 _tileEdge = new(64, 64, 64, 255);
    [SerializeField, ColorUsage(false, true)] private Color _captureFace = new Color32(160, 160, 112, 255);
    [SerializeField, ColorUsage(false, true)] private Color _dangerFace = new(0.75f, 0.1f, 0.05f, 1f);

    [Header("Highlights")]
    [SerializeField] private HighlightGroup _positionSelected = new(new Color(4f, 4f, 4f, 1f));
    [SerializeField] private SelectableHighlights _selectable = new();
    [SerializeField] private HighlightGroup _confirmTarget = new(new Color(4f, 0f, 0f, 1f));
    [SerializeField] private HighlightGroup _effect = new(new Color(4f, 0.5f, 0.5f, 1f));
    [SerializeField] private float _effectRangeOffset = -2f;

    [Header("Teams")]
    [SerializeField] private Color _ally = new Color32(48, 144, 255, 255);
    [SerializeField] private Color _neutral = new Color32(176, 96, 255, 255);
    [SerializeField] private Color _enemy = new Color32(230, 50, 60, 255);
    [SerializeField] private float _teamEdgeIntensity = 2f;

    public event Action Changed;

    public Color32 TileFace => _tileFace;
    public Color32 TileEdge => _tileEdge;
    public Color CaptureFace => _captureFace;
    public Color DangerFace => _dangerFace;

    public Color EdgeEmissionFor(HighlightType type)
    {
        var color = HighlightColor(type);
        color.a = 1f;
        return color;
    }

    public Color UIColorFor(HighlightType type)
    {
        return Unglowed(HighlightColor(type));
    }

    private static Color Unglowed(Color color)
    {
        var brightest = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
        if (brightest > 1f) color /= brightest;
        color.a = 1f;
        return color;
    }

    private Color HighlightColor(HighlightType type) => type switch
    {
        HighlightType.EffectArea => _effect.Color,
        HighlightType.EffectRange => _effect.Color * Mathf.Pow(2f, _effectRangeOffset),
        HighlightType.ConfirmTarget => _confirmTarget.Color,
        HighlightType.PositionSelected => _positionSelected.Color,
        HighlightType.PossibleTargets => _selectable.Color * Mathf.Pow(2f, _selectable.PossibleTargetsOffset),
        _ => _selectable.Color
    };

    public Color TeamColorForSide(int side, int viewerSide)
        => side == 0 ? _neutral : side == viewerSide ? _ally : _enemy;

    public Color TeamEdgeEmissionForSide(int side, int viewerSide)
    {
        var color = TeamColorForSide(side, viewerSide);
        return Emission(color, _teamEdgeIntensity);
    }

    private static Color Emission(Color color, float intensity)
    {
        var scale = Mathf.Pow(2f, intensity);
        return new Color(color.r * scale, color.g * scale, color.b * scale, 1f);
    }

    private void OnValidate() => Changed?.Invoke();
}
