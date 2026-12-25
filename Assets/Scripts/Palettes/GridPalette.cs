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
    public float PossibleTargetsOffset = -1f;
}

[CreateAssetMenu(fileName = "GridPalette", menuName = "Grid3D/Grid Palette")]
public class GridPalette : ScriptableObject
{
    [Header("Global Colors")]
    [SerializeField] private GlobalPalette _global;

    [Header("Board Tiles & Capture Zone")]
    [SerializeField] private Color _tileFace = new(112f / 255f, 112f / 255f, 112f / 255f, 1f);
    [SerializeField] private Color _waterFace = new(46f / 255f, 118f / 255f, 178f / 255f, 1f);
    [SerializeField] private Color _energyFace = new(192f / 255f, 152f / 255f, 56f / 255f, 1f);
    [SerializeField] private Color _tileEdge = new(48f / 255f, 48f / 255f, 48f / 255f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _captureFace = new(112f / 255f, 112f / 255f, 78f / 255f, 1f);
    [SerializeField, Range(0f, 1f)] private float _captureTeamOpacity = 0.5f;
    [SerializeField, ColorUsage(false, true)] private Color _dangerFace = new(0.9f, 0.16f, 0.12f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _dangerSelectedFace = new(2.2f, 0.28f, 0.12f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _delayWarningFace = new(0.78f, 0.62f, 0.05f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _delayWarningSelectedFace = new(1.35f, 1.05f, 0.08f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _threatFace = new(0.85f, 0.28f, 0.05f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _threatSelectedFace = new(1.55f, 0.46f, 0.08f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color _allyThreatFace = new(0.06f, 0.72f, 0.28f, 1f);

    [Header("Tile Selection & Ability Highlights")]
    [SerializeField] private HighlightGroup _positionSelected = new(new Color(4f, 4f, 4f, 1f));
    [SerializeField] private SelectableHighlights _selectable = new();
    [SerializeField] private HighlightGroup _confirmTarget = new(new Color(4f, 0f, 0f, 1f));
    [SerializeField] private HighlightGroup _effect = new(new Color(4f, 0.5f, 0.5f, 1f));
    [SerializeField] private float _effectRangeOffset = -2f;

    [Header("Team Edge Emission")]
    [SerializeField] private float _teamEdgeIntensity = 2f;

    [Header("Unit Markers, Arrows & Preview")]
    [SerializeField] private Color _facingOutline = Color.white;
    [SerializeField] private Color _directionChevronBody = Color.black;
    [SerializeField] private Color _directionChevronOutline = Color.white;
    [SerializeField] private Color _shieldBar = new(64f / 255f, 224f / 255f, 1f, 1f);
    [SerializeField] private Color _previewShadow = new(16f / 255f, 16f / 255f, 32f / 255f, 128f / 255f);

    public event Action Changed;

    public GlobalPalette Global => _global;
    public Color TileFace => _tileFace;
    public Color WaterFace => _waterFace;
    public Color EnergyFace => _energyFace;
    public Color TileEdge => _tileEdge;
    public Color CaptureFace => _captureFace;
    public Color DangerFace => _dangerFace;
    public Color DangerSelectedFace => _dangerSelectedFace;
    public Color DelayWarningFace => _delayWarningFace;
    public Color DelayWarningSelectedFace => _delayWarningSelectedFace;
    public Color ThreatFace => _threatFace;
    public Color ThreatSelectedFace => _threatSelectedFace;
    public Color AllyThreatFace => _allyThreatFace;
    public Color DangerSelectedUIColor => Unglowed(_dangerSelectedFace);
    public Color DelayWarningSelectedUIColor => Unglowed(_delayWarningSelectedFace);
    public Color ThreatSelectedUIColor => Unglowed(_threatSelectedFace);
    public Color AllyThreatUIColor => Unglowed(_allyThreatFace);
    public Color DelayWarningLineColor => new(_delayWarningFace.r, _delayWarningFace.g, _delayWarningFace.b, 1f);
    public Color FacingOutline => _facingOutline;
    public Color DirectionChevronBody => _directionChevronBody;
    public Color DirectionChevronOutline => _directionChevronOutline;
    public Color ShieldBar => _shieldBar;
    public Color PreviewShadow => _previewShadow;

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
        => _global.TeamColorForSide(side, viewerSide);

    public Color CaptureColorForSide(int side, int viewerSide)
    {
        return Color.Lerp(_tileFace, TeamColorForSide(side, viewerSide), _captureTeamOpacity);
    }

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

    private void OnEnable() => BindGlobal();

    private void OnDisable()
    {
        if (_global != null) _global.Changed -= NotifyChanged;
    }

    private void OnValidate()
    {
        BindGlobal();
        NotifyChanged();
    }

    private void BindGlobal()
    {
        if (_global == null) return;
        _global.Changed -= NotifyChanged;
        _global.Changed += NotifyChanged;
    }

    private void NotifyChanged() => Changed?.Invoke();
}
