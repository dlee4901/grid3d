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
    [Header("Shared Colors")]
    [SerializeField] private SharedPalette _shared;

    [Header("Board Tiles & Capture Zone")]
    [SerializeField] private Color32 _tileFace = new(160, 160, 160, 255);
    [SerializeField] private Color32 _tileEdge = new(64, 64, 64, 255);
    [SerializeField, ColorUsage(false, true)] private Color _captureFace = new Color32(160, 160, 112, 255);
    [SerializeField, ColorUsage(false, true)] private Color _dangerFace = new(0.75f, 0.1f, 0.05f, 1f);

    [Header("Tile Selection & Ability Highlights")]
    [SerializeField] private HighlightGroup _positionSelected = new(new Color(4f, 4f, 4f, 1f));
    [SerializeField] private SelectableHighlights _selectable = new();
    [SerializeField] private HighlightGroup _confirmTarget = new(new Color(4f, 0f, 0f, 1f));
    [SerializeField] private HighlightGroup _effect = new(new Color(4f, 0.5f, 0.5f, 1f));
    [SerializeField] private float _effectRangeOffset = -2f;

    [Header("Team Edge Emission")]
    [SerializeField] private float _teamEdgeIntensity = 2f;

    [Header("Unit Markers, Arrows & Preview")]
    [SerializeField] private Color32 _facingOutline = new(255, 255, 255, 255);
    [SerializeField] private Color32 _directionChevronBody = new(0, 0, 0, 255);
    [SerializeField] private Color32 _directionChevronOutline = new(255, 255, 255, 255);
    [SerializeField] private Color32 _shieldBar = new(64, 224, 255, 255);
    [SerializeField] private Color32 _previewShadow = new(16, 16, 32, 128);

    public event Action Changed;

    public SharedPalette Shared => _shared;
    public Color32 TileFace => _tileFace;
    public Color32 TileEdge => _tileEdge;
    public Color CaptureFace => _captureFace;
    public Color32 CaptureOutline => _shared.Capture;
    public Color DangerFace => _dangerFace;
    public Color32 FacingOutline => _facingOutline;
    public Color32 DirectionChevronBody => _directionChevronBody;
    public Color32 DirectionChevronOutline => _directionChevronOutline;
    public Color32 ShieldBar => _shieldBar;
    public Color32 PreviewShadow => _previewShadow;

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
        => _shared.TeamColorForSide(side, viewerSide);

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

    private void OnEnable() => BindShared();

    private void OnDisable()
    {
        if (_shared != null) _shared.Changed -= NotifyChanged;
    }

    private void OnValidate()
    {
        BindShared();
        NotifyChanged();
    }

    private void BindShared()
    {
        if (_shared == null) return;
        _shared.Changed -= NotifyChanged;
        _shared.Changed += NotifyChanged;
    }

    private void NotifyChanged() => Changed?.Invoke();
}
