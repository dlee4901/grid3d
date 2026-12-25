using UnityEngine;

public enum CubeFace { Top, Side, Bottom }
public enum HighlightType { AvailableSources, AvailableTargets, SelectionArea, EffectArea, PositionSelected, StartingPositions, PossibleTargets, ConfirmTarget, EffectRange }
public enum DangerHighlight { None, DelayFuture, DelayImminent, DelayFutureFocused, DelayImminentFocused }
public enum ThreatHighlight { None, Global, Focused }

public class PositionCube : LoggableBehaviour
{
    [SerializeField] private MeshRenderer _meshRenderer;
    [SerializeField] private GridPalette _palette;
    [SerializeField] private int _faceSlot = 0;
    [SerializeField] private int _overlaySlot = 1;

    [SerializeField, ColorUsage(false, true)] private Color _edgeEmission = Color.black;
    [SerializeField, ColorUsage(false, true)] private Color _topEmission = Color.black;
    [SerializeField, ColorUsage(false, true)] private Color _sideEmission = Color.black;
    [SerializeField, ColorUsage(false, true)] private Color _bottomEmission = Color.black;

    private Material _face;
    private Material _overlay;
    private DangerHighlight _danger;
    private ThreatHighlight _threat;
    private ThreatHighlight _allyThreat;
    private bool _spawnSquare;
    private TerrainType _terrain = TerrainType.Plain;
    private Color? _captureColor;
    private Color? _unitEdge;
    private HighlightType? _highlight;

    private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
    private static readonly int SideColorId = Shader.PropertyToID("_SideColor");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int EdgeEmissionId = Shader.PropertyToID("_EdgeEmission");
    private static readonly int BracketColorId = Shader.PropertyToID("_BracketColor");
    private static readonly int BracketOutlineColorId = Shader.PropertyToID("_BracketOutlineColor");
    private static readonly int StripeColorId = Shader.PropertyToID("_StripeColor");
    private static readonly int StripeOutlineColorId = Shader.PropertyToID("_StripeOutlineColor");
    private static readonly int AllyStripeColorId = Shader.PropertyToID("_AllyStripeColor");
    private static readonly int AllyStripeOutlineColorId = Shader.PropertyToID("_AllyStripeOutlineColor");

    private const float ThreatGlobalStripeAlpha = 0.88f;
    private const float ThreatGlobalOutlineAlpha = 0.85f;
    private const float ThreatFocusedStripeAlpha = 0.95f;
    private const float ThreatFocusedOutlineAlpha = 0.90f;
    private static readonly int[] FaceEmissionIds =
    {
        Shader.PropertyToID("_TopEmission"),
        Shader.PropertyToID("_SideEmission"),
        Shader.PropertyToID("_BottomEmission"),
    };

    private void Awake()
    {
        var materials = _meshRenderer.sharedMaterials;
        _face = new Material(materials[_faceSlot]);
        _overlay = new Material(materials[_overlaySlot]);
        materials[_faceSlot] = _face;
        materials[_overlaySlot] = _overlay;
        _meshRenderer.sharedMaterials = materials;
        _palette.Changed += Apply;
        Apply();
    }

    private void OnDestroy()
    {
        _palette.Changed -= Apply;
        if (_face != null) Destroy(_face);
        if (_overlay != null) Destroy(_overlay);
    }

    private void OnValidate()
    {
        if (Application.isPlaying && _overlay != null) Apply();
    }

    public void SetHighlight(HighlightType highlightType)
    {
        _highlight = highlightType;
        ApplyEdge();
    }

    public void ClearHighlight()
    {
        _highlight = null;
        ApplyEdge();
    }

    private void ApplyEdge()
    {
        var emission = _highlight.HasValue ? _palette.EdgeEmissionFor(_highlight.Value) : _unitEdge ?? _edgeEmission;
        _overlay.SetColor(EdgeEmissionId, emission);
    }

    public void SetDanger(DangerHighlight danger)
    {
        if (_danger == danger) return;
        _danger = danger;
        ApplyFaces();
    }

    public void SetThreat(ThreatHighlight threat)
    {
        if (_threat == threat) return;
        _threat = threat;
        ApplyFaces();
    }

    public void SetAllyThreat(ThreatHighlight allyThreat)
    {
        if (_allyThreat == allyThreat) return;
        _allyThreat = allyThreat;
        ApplyFaces();
    }

    public void SetUnitEdge(Color? edge)
    {
        if (_unitEdge == edge) return;
        _unitEdge = edge;
        ApplyEdge();
    }

    public void SetSpawnSquare(bool spawnSquare)
    {
        if (_spawnSquare == spawnSquare) return;
        _spawnSquare = spawnSquare;
        ApplyFaceColors();
    }

    public void SetTerrain(TerrainType terrain)
    {
        if (_terrain == terrain) return;
        _terrain = terrain;
        Apply();
    }

    public void SetCaptureColor(Color? color)
    {
        if (_captureColor == color) return;
        _captureColor = color;
        ApplyFaceColors();
    }

    private void ApplyFaceColors()
    {
        if (_terrain == TerrainType.Chasm)
        {
            _face.SetColor(TopColorId, Color.black);
            _face.SetColor(SideColorId, Color.black);
            return;
        }
        var captureFace = _captureColor ?? _palette.CaptureFace;
        var topColor = _palette.TileFace;
        if (_terrain == TerrainType.Water)
        {
            topColor = _palette.WaterFace;
        }
        else if (_terrain == TerrainType.Capture)
        {
            topColor = captureFace;
        }
        else if (_spawnSquare)
        {
            topColor = _palette.CaptureFace;
        }
        var sideColor = _palette.TileFace;
        if (_terrain == TerrainType.Water)
        {
            sideColor = _palette.WaterFace;
        }
        else if (_terrain == TerrainType.Capture)
        {
            sideColor = captureFace;
        }
        _face.SetColor(TopColorId, topColor);
        _face.SetColor(SideColorId, sideColor);
    }

    private void ApplyFaces()
    {
        var bracketColor = _danger switch
        {
            DangerHighlight.DelayImminentFocused => _palette.DangerSelectedFace,
            DangerHighlight.DelayFutureFocused => _palette.DelayWarningSelectedFace,
            DangerHighlight.DelayImminent => _palette.DangerFace,
            DangerHighlight.DelayFuture => _palette.DelayWarningFace,
            _ => Color.clear
        };
        var focused = _danger is DangerHighlight.DelayImminentFocused or DangerHighlight.DelayFutureFocused;
        var stripeColor = _threat switch
        {
            ThreatHighlight.Focused => new Color(_palette.ThreatSelectedFace.r, _palette.ThreatSelectedFace.g, _palette.ThreatSelectedFace.b, ThreatFocusedStripeAlpha),
            ThreatHighlight.Global => new Color(_palette.ThreatFace.r, _palette.ThreatFace.g, _palette.ThreatFace.b, ThreatGlobalStripeAlpha),
            _ => Color.clear
        };
        var stripeOutlineColor = _threat switch
        {
            ThreatHighlight.Focused => new Color(1f, 1f, 1f, ThreatFocusedOutlineAlpha),
            ThreatHighlight.Global => new Color(0f, 0f, 0f, ThreatGlobalOutlineAlpha),
            _ => Color.clear
        };
        var allyStripeColor = _allyThreat switch
        {
            ThreatHighlight.Focused => new Color(_palette.AllyThreatFace.r, _palette.AllyThreatFace.g, _palette.AllyThreatFace.b, ThreatFocusedStripeAlpha),
            ThreatHighlight.Global => new Color(_palette.AllyThreatFace.r, _palette.AllyThreatFace.g, _palette.AllyThreatFace.b, ThreatGlobalStripeAlpha),
            _ => Color.clear
        };
        var allyStripeOutlineColor = _allyThreat switch
        {
            ThreatHighlight.Focused => new Color(1f, 1f, 1f, ThreatFocusedOutlineAlpha),
            ThreatHighlight.Global => new Color(0f, 0f, 0f, ThreatGlobalOutlineAlpha),
            _ => Color.clear
        };
        _overlay.SetColor(FaceEmissionIds[(int)CubeFace.Top], _topEmission);
        _overlay.SetColor(FaceEmissionIds[(int)CubeFace.Side], _sideEmission);
        _overlay.SetColor(BracketColorId, bracketColor);
        _overlay.SetColor(BracketOutlineColorId, focused ? Color.white : Color.black);
        _overlay.SetColor(StripeColorId, stripeColor);
        _overlay.SetColor(StripeOutlineColorId, stripeOutlineColor);
        _overlay.SetColor(AllyStripeColorId, allyStripeColor);
        _overlay.SetColor(AllyStripeOutlineColorId, allyStripeOutlineColor);
    }

    private void Apply()
    {
        _overlay.SetColor(OutlineColorId, _terrain == TerrainType.Chasm ? Color.black : _palette.TileEdge);
        ApplyEdge();
        _overlay.SetColor(FaceEmissionIds[(int)CubeFace.Bottom], _bottomEmission);
        ApplyFaceColors();
        ApplyFaces();
    }
}
