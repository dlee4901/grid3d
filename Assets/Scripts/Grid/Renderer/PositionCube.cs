using UnityEngine;

public enum CubeFace { Top, Side, Bottom }
public enum HighlightType { AvailableSources, AvailableTargets, SelectionArea, EffectArea, PositionSelected, StartingPositions, PossibleTargets, ConfirmTarget, EffectRange }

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
    private bool _danger;
    private bool _dangerFocused;
    private bool _spawnSquare;
    private TerrainType _terrain = TerrainType.Plain;
    private Color? _captureColor;
    private Color? _unitEdge;
    private HighlightType? _highlight;

    private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
    private static readonly int SideColorId = Shader.PropertyToID("_SideColor");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int EdgeEmissionId = Shader.PropertyToID("_EdgeEmission");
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

    public void SetDanger(bool danger, bool focused = false)
    {
        if (_danger == danger && _dangerFocused == focused) return;
        _danger = danger;
        _dangerFocused = focused;
        ApplyFaceColors();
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
        var inDanger = _danger || _dangerFocused;
        if (_terrain == TerrainType.Chasm)
        {
            _face.SetColor(TopColorId, inDanger ? _palette.TileFace : Color.black);
            _face.SetColor(SideColorId, Color.black);
            return;
        }
        var captureFace = _captureColor ?? _palette.CaptureFace;
        var topColor = _palette.TileFace;
        if (!inDanger)
        {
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
        var top = _topEmission;
        if (_dangerFocused)
        {
            top += _palette.DangerSelectedFace;
        }
        else if (_danger)
        {
            top += _palette.DangerFace;
        }
        _overlay.SetColor(FaceEmissionIds[(int)CubeFace.Top], top);
        _overlay.SetColor(FaceEmissionIds[(int)CubeFace.Side], _sideEmission);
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
