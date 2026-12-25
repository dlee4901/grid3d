using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class HighlightRenderer : LoggableBehaviour
{
    private sealed class SquareDirectionSlot
    {
        public GameObject Hollow;
        public GameObject Filled;
        public MeshRenderer FillRenderer;
    }

    [SerializeField] private GridManager _gridManager;
    [SerializeField] private GridRenderer _gridRenderer;
    [SerializeField] private List<Sprite> _directionalArrowSprites;
    [SerializeField] private Material _directionalArrowMaterial;
    [SerializeField] private Material _gridLineMaterial;
    [SerializeField] private float _gridLineWidth = 0.08f;
    [SerializeField] private Material _projectileMaterial;
    [SerializeField] private float _projectileWidth = 0.08f;
    [SerializeField] private GridPalette _gridPalette;

    private PositionCube[] _positionCubes;
    private SpriteRenderer[] _directionalArrows;
    private GameObject _squareDirectionsRoot;
    private SquareDirectionSlot[] _squareDirectionSlots;
    private Mesh _hollowTriangleMesh;
    private Mesh _diagonalChevronMesh;
    private Mesh _filledOutlineMesh;
    private Mesh _filledInnerMesh;
    private MaterialPropertyBlock _fillBlock;
    private Material _runtimeArrowMaterial;
    private Material _squareDirectionMaterial;
    private LinePool _projectiles;
    private GridLineRenderer _gridLines;
    private GridLineRenderer _dangerLines;
    private GridLineRenderer _dangerLineOutlines;

    private readonly Dictionary<int, HighlightType> _highlights = new();
    private int? _selectedIndex;
    private readonly Dictionary<int, DangerHighlight> _danger = new();
    private readonly Dictionary<int, ThreatHighlight> _threat = new();
    private readonly Dictionary<int, ThreatHighlight> _allyThreat = new();

    private const float DirectionalArrowHeight = 0.02f;
    private const float GridLineHeight = 0.05f;
    private const float DangerLineOutlineHeight = 0.048f;
    private const float DangerLineOutlineExtraWidth = 0.032f;
    private const float ProjectileHeight = 0.05f;
    private const float PreviewLineAlpha = 0.65f;
    private const float PreviewLineWidthFactor = 0.65f;
    private const float BlockedPreviewLineAlpha = 0.28f;
    private const float BlockedPreviewLineWidthFactor = 0.42f;
    private static readonly Color32 DirectionOutlineColor = new Color32(16, 16, 16, 255);

    public GridPalette Palette => _gridPalette;

    public event Action HighlightsChanged;

    public void Build(PositionCube[] positionCubes)
    {
        _gridPalette.Changed -= RefreshUnitEdges;
        _gridPalette.Changed += RefreshUnitEdges;
        DestroyArrows();
        _highlights.Clear();
        _danger.Clear();
        _threat.Clear();
        _allyThreat.Clear();
        _selectedIndex = null;
        _positionCubes = positionCubes;
        var state = _gridManager.GridState;
        var arrowMaterial = DirectionalArrowMaterial();
        _directionalArrows = new SpriteRenderer[state.Size];
        for (var x = 0; x < state.X; x++)
        {
            for (var y = 0; y < state.Y; y++)
            {
                var position = new GridPosition(state, (x, y));
                if (!position.IsValid()) continue;
                var center = _gridRenderer.CellCenter(position, DirectionalArrowHeight);
                var arrow = new GameObject("DirectionalArrow").AddComponent<SpriteRenderer>();
                if (arrowMaterial != null) arrow.sharedMaterial = arrowMaterial;
                arrow.sortingOrder = 100;
                arrow.transform.SetParent(transform);
                arrow.transform.SetPositionAndRotation(center, Quaternion.Euler(90f, 0f, 0f));
                arrow.gameObject.SetActive(false);
                _directionalArrows[position.Dim1] = arrow;
            }
        }
        _projectiles ??= new LinePool(transform, _projectileMaterial);
        _projectiles.HideAll();
        var lineMaterial = _gridLineMaterial != null ? _gridLineMaterial : arrowMaterial;
        _gridLines ??= new GridLineRenderer(_gridRenderer, transform, lineMaterial, _gridLineWidth, GridLineHeight);
        _gridLines.Clear();
        _dangerLineOutlines ??= new GridLineRenderer(_gridRenderer, transform, lineMaterial, _gridLineWidth, DangerLineOutlineHeight, 94);
        _dangerLineOutlines.Clear();
        _dangerLines ??= new GridLineRenderer(_gridRenderer, transform, lineMaterial, _gridLineWidth, GridLineHeight);
        _dangerLines.Clear();
    }

    private void EnsureSquareDirections()
    {
        if (_squareDirectionsRoot != null) return;
        _squareDirectionsRoot = new GameObject("SquareDirections");
        _squareDirectionsRoot.transform.SetParent(transform, false);
        _squareDirectionSlots = new SquareDirectionSlot[8];
        var material = SquareDirectionMaterial();
        var hollowMesh = GetOrCreateHollowTriangleMesh();
        var diagonalMesh = GetOrCreateDiagonalChevronMesh();
        var outlineMesh = GetOrCreateFilledOutlineMesh();
        var fillMesh = GetOrCreateFilledInnerMesh();
        var diagonalOffset = 0.44f * Mathf.Sqrt(2f) - 0.5f;
        for (var dir = 0; dir < 8; dir++)
        {
            var isDiagonal = (dir & 1) == 1;
            var rotation = Quaternion.Euler(0f, 45f * dir, 0f);
            var offset = isDiagonal ? rotation * new Vector3(0f, 0f, diagonalOffset) : Vector3.zero;
            var hollow = CreateTriangleObject($"DirHollow_{dir}", _squareDirectionsRoot.transform, isDiagonal ? diagonalMesh : hollowMesh, material, out _);
            hollow.transform.localPosition = offset;
            hollow.transform.localRotation = rotation;
            hollow.SetActive(false);

            var filled = CreateTriangleObject($"DirFilled_{dir}", _squareDirectionsRoot.transform, outlineMesh, material, out _);
            filled.transform.localPosition = offset;
            filled.transform.localRotation = rotation;
            var inner = CreateTriangleObject("Fill", filled.transform, fillMesh, material, out var fillRenderer);
            inner.transform.localRotation = Quaternion.identity;
            filled.SetActive(false);

            _squareDirectionSlots[dir] = new SquareDirectionSlot
            {
                Hollow = hollow,
                Filled = filled,
                FillRenderer = fillRenderer
            };
        }
        _squareDirectionsRoot.SetActive(false);
    }

    private static GameObject CreateTriangleObject(string name, Transform parent, Mesh mesh, Material material, out MeshRenderer renderer)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var filter = obj.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        renderer = obj.AddComponent<MeshRenderer>();
        if (material != null) renderer.sharedMaterial = material;
        renderer.sortingOrder = 110;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return obj;
    }

    private Mesh GetOrCreateHollowTriangleMesh()
    {
        if (_hollowTriangleMesh != null) return _hollowTriangleMesh;
        var mesh = new Mesh();
        mesh.name = "SquareDirectionHollow";
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.058f, 0.50f),
            new Vector3(-0.169f, 0.058f, 0.319f),
            new Vector3(0.169f, 0.058f, 0.319f),
            new Vector3(0f, 0.058f, 0.476f),
            new Vector3(-0.131f, 0.058f, 0.335f),
            new Vector3(0.131f, 0.058f, 0.335f)
        };
        mesh.triangles = new[]
        {
            0, 2, 5, 0, 5, 3,
            2, 1, 4, 2, 4, 5,
            1, 0, 3, 1, 3, 4
        };
        Color outline = DirectionOutlineColor;
        mesh.colors = new[] { outline, outline, outline, outline, outline, outline };
        mesh.RecalculateBounds();
        _hollowTriangleMesh = mesh;
        return _hollowTriangleMesh;
    }

    private Mesh GetOrCreateDiagonalChevronMesh()
    {
        if (_diagonalChevronMesh != null) return _diagonalChevronMesh;
        var mesh = new Mesh();
        mesh.name = "SquareDirectionDiagonalChevron";
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.058f, 0.50f),
            new Vector3(-0.075f, 0.058f, 0.319f),
            new Vector3(0.075f, 0.058f, 0.319f),
            new Vector3(0f, 0.058f, 0.453f),
            new Vector3(-0.0555f, 0.058f, 0.319f),
            new Vector3(0.0555f, 0.058f, 0.319f)
        };
        mesh.triangles = new[]
        {
            0, 2, 5, 0, 5, 3,
            1, 0, 3, 1, 3, 4
        };
        Color outline = DirectionOutlineColor;
        mesh.colors = new[] { outline, outline, outline, outline, outline, outline };
        mesh.RecalculateBounds();
        _diagonalChevronMesh = mesh;
        return _diagonalChevronMesh;
    }

    private Mesh GetOrCreateFilledOutlineMesh()
    {
        if (_filledOutlineMesh != null) return _filledOutlineMesh;
        var mesh = new Mesh();
        mesh.name = "SquareDirectionFilledOutline";
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.058f, 0.50f),
            new Vector3(-0.169f, 0.058f, 0.319f),
            new Vector3(0.169f, 0.058f, 0.319f)
        };
        mesh.triangles = new[] { 0, 2, 1 };
        Color outline = DirectionOutlineColor;
        mesh.colors = new[] { outline, outline, outline };
        mesh.RecalculateBounds();
        _filledOutlineMesh = mesh;
        return _filledOutlineMesh;
    }

    private Mesh GetOrCreateFilledInnerMesh()
    {
        if (_filledInnerMesh != null) return _filledInnerMesh;
        var mesh = new Mesh();
        mesh.name = "SquareDirectionFilledInner";
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.060f, 0.476f),
            new Vector3(-0.131f, 0.060f, 0.335f),
            new Vector3(0.131f, 0.060f, 0.335f)
        };
        mesh.triangles = new[] { 0, 2, 1 };
        mesh.colors = new[] { Color.white, Color.white, Color.white };
        mesh.RecalculateBounds();
        _filledInnerMesh = mesh;
        return _filledInnerMesh;
    }

    private void HideSquareDirections()
    {
        if (_squareDirectionsRoot != null) _squareDirectionsRoot.SetActive(false);
    }

    private void DestroyArrows()
    {
        if (_directionalArrows != null)
            foreach (var arrow in _directionalArrows)
                if (arrow != null) Destroy(arrow.gameObject);
        HideSquareDirections();
    }

    public void SetDanger(
        IEnumerable<GridPosition> threats = null,
        IEnumerable<GridPosition> futureDelays = null,
        IEnumerable<GridPosition> imminentDelays = null,
        IEnumerable<GridPosition> focusedThreats = null,
        IEnumerable<GridPosition> focusedAllyThreats = null,
        IEnumerable<GridPosition> focusedFutureDelays = null,
        IEnumerable<GridPosition> focusedImminentDelays = null,
        IEnumerable<GridPosition> allyThreats = null)
    {
        _danger.Clear();
        _threat.Clear();
        _allyThreat.Clear();
        MarkThreat(threats, ThreatHighlight.Global);
        MarkThreat(focusedThreats, ThreatHighlight.Focused);
        MarkAllyThreat(allyThreats, ThreatHighlight.Global);
        MarkAllyThreat(focusedAllyThreats, ThreatHighlight.Focused);
        MarkDanger(futureDelays, DangerHighlight.DelayFuture);
        MarkDanger(imminentDelays, DangerHighlight.DelayImminent);
        MarkDanger(focusedFutureDelays, DangerHighlight.DelayFutureFocused);
        MarkDanger(focusedImminentDelays, DangerHighlight.DelayImminentFocused);
        for (var i = 0; i < _positionCubes.Length; i++)
        {
            if (_positionCubes[i] != null)
            {
                var mark = _danger.TryGetValue(i, out var value) ? value : DangerHighlight.None;
                var threat = _threat.TryGetValue(i, out var threatValue) ? threatValue : ThreatHighlight.None;
                var allyThreat = _allyThreat.TryGetValue(i, out var allyThreatValue) ? allyThreatValue : ThreatHighlight.None;
                _positionCubes[i].SetDanger(mark);
                _positionCubes[i].SetThreat(threat);
                _positionCubes[i].SetAllyThreat(allyThreat);
            }
        }
    }

    private void MarkDanger(IEnumerable<GridPosition> positions, DangerHighlight mark)
    {
        if (positions == null) return;
        foreach (var position in positions) _danger[position.Dim1] = mark;
    }

    private void MarkThreat(IEnumerable<GridPosition> positions, ThreatHighlight mark)
    {
        if (positions == null) return;
        foreach (var position in positions) _threat[position.Dim1] = mark;
    }

    private void MarkAllyThreat(IEnumerable<GridPosition> positions, ThreatHighlight mark)
    {
        if (positions == null) return;
        foreach (var position in positions) _allyThreat[position.Dim1] = mark;
    }

    public void SetDangerLines(IEnumerable<PreviewLine> lines, Color? lineColor = null)
    {
        if (_dangerLines == null) return;
        _dangerLineOutlines?.Clear();
        _dangerLines.Clear();
        if (lines == null) return;
        foreach (var line in lines)
        {
            if (_dangerLineOutlines != null)
            {
                var outlineColor = Color.white;
                var alphaFactor = line.Blocked ? BlockedPreviewLineAlpha : PreviewLineAlpha;
                var widthFactor = line.Blocked ? BlockedPreviewLineWidthFactor : PreviewLineWidthFactor;
                outlineColor.a = alphaFactor;
                _dangerLineOutlines.Draw(line.From, line.To, outlineColor, _gridLineWidth * widthFactor + DangerLineOutlineExtraWidth);
            }
            DrawPreviewLine(_dangerLines, line, lineColor);
        }
    }

    public void PreviewLine(PreviewLine line)
    {
        if (_gridLines == null) return;
        DrawPreviewLine(_gridLines, line);
    }

    private void DrawPreviewLine(GridLineRenderer renderer, PreviewLine line, Color? lineColor = null)
    {
        var color = lineColor ?? _gridPalette.UIColorFor(HighlightType.EffectArea);
        var alphaFactor = line.Blocked ? BlockedPreviewLineAlpha : PreviewLineAlpha;
        var widthFactor = line.Blocked ? BlockedPreviewLineWidthFactor : PreviewLineWidthFactor;
        color.a *= alphaFactor;
        renderer.Draw(line.From, line.To, color, _gridLineWidth * widthFactor);
    }

    public void SetSelected(GridPosition? position)
    {
        var previous = _selectedIndex;
        _selectedIndex = position?.Dim1;
        if (previous == _selectedIndex) return;
        RefreshCube(previous);
        RefreshCube(_selectedIndex);
    }

    private void RefreshCube(int? index)
    {
        if (!index.HasValue) return;
        var cube = _positionCubes[index.Value];
        if (cube == null) return;
        if (_highlights.TryGetValue(index.Value, out var type)) cube.SetHighlight(type);
        else if (index == _selectedIndex) cube.SetHighlight(HighlightType.PositionSelected);
        else cube.ClearHighlight();
    }

    public bool TryGetHighlight(GridPosition position, out HighlightType type)
        => _highlights.TryGetValue(position.Dim1, out type);

    public void Clear()
    {
        foreach (var cube in _positionCubes)
            if (cube != null) cube.ClearHighlight();
        foreach (var arrow in _directionalArrows)
            if (arrow != null) arrow.gameObject.SetActive(false);
        HideSquareDirections();
        _projectiles.HideAll();
        _gridLines?.Clear();
        _highlights.Clear();
        RefreshCube(_selectedIndex);
        HighlightsChanged?.Invoke();
    }

    private void OnDestroy()
    {
        if (_gridPalette != null) _gridPalette.Changed -= RefreshUnitEdges;
        if (_squareDirectionsRoot != null) Destroy(_squareDirectionsRoot);
        if (_hollowTriangleMesh != null) Destroy(_hollowTriangleMesh);
        if (_diagonalChevronMesh != null) Destroy(_diagonalChevronMesh);
        if (_filledOutlineMesh != null) Destroy(_filledOutlineMesh);
        if (_filledInnerMesh != null) Destroy(_filledInnerMesh);
        if (_runtimeArrowMaterial != null) Destroy(_runtimeArrowMaterial);
        if (_squareDirectionMaterial != null) Destroy(_squareDirectionMaterial);
    }

    private Material DirectionalArrowMaterial()
    {
        if (_directionalArrowMaterial != null) return _directionalArrowMaterial;
        if (_runtimeArrowMaterial != null) return _runtimeArrowMaterial;
        var shader = Shader.Find("Grid3D/Sprite Overlay") ?? Shader.Find("Sprites/Default");
        if (shader == null) return null;
        _runtimeArrowMaterial = new Material(shader);
        _runtimeArrowMaterial.color = Color.white;
        return _runtimeArrowMaterial;
    }

    private Material SquareDirectionMaterial()
    {
        if (_squareDirectionMaterial != null) return _squareDirectionMaterial;
        var baseMaterial = DirectionalArrowMaterial();
        if (baseMaterial == null) return null;
        _squareDirectionMaterial = new Material(baseMaterial);
        _squareDirectionMaterial.renderQueue = 4010;
        return _squareDirectionMaterial;
    }

    private void RefreshUnitEdges() => _gridRenderer.RefreshUnitEdges();

    public void SetUnitEdges(GridState state, int viewerSide, bool shown)
    {
        for (var i = 0; i < _positionCubes.Length; i++)
        {
            if (_positionCubes[i] == null) continue;
            _positionCubes[i].SetUnitEdge(shown ? UnitEdge(state.GetEntity(i), viewerSide) : null);
        }
    }

    private Color? UnitEdge(Entity entity, int viewerSide)
    {
        if (entity == null || !entity.TryGetComponent<ControlComponent>(out var control)) return null;
        return _gridPalette.TeamEdgeEmissionForSide(control.Side, viewerSide);
    }

    public void Highlight(HashSet<GridPosition> positions, HighlightType type)
    {
        foreach (var position in positions) SetHighlight(position, type);
        HighlightsChanged?.Invoke();
    }

    public void Highlight(GridSteps steps, HighlightType type)
    {
        if (_debug)
        {
            HighlightSteps(steps, type);
            return;
        }
        foreach (var position in steps.GetPositions()) SetHighlight(position, type);
        HighlightsChanged?.Invoke();
    }

    public void Projectile(GridPosition from, GridPosition to)
    {
        var points = new List<Vector3> { _gridRenderer.CellCenter(from, ProjectileHeight), _gridRenderer.CellCenter(to, ProjectileHeight) };
        _projectiles.Show(points, _projectileWidth);
    }

    public void Line(GridPosition from, GridPosition to, Color color, float? width = null)
        => _gridLines?.Draw(from, to, color, width);

    public void Line(GridPosition from, GridPosition to, Color startColor, Color endColor, float? width = null)
        => _gridLines?.Draw(from, to, startColor, endColor, width);

    public void Line(GridPosition from, GridPosition to, HighlightType highlightType, float? width = null)
        => _gridLines?.Draw(from, to, _gridPalette.UIColorFor(highlightType), width);

    public void ShowSquareDirections(GridPosition center, GridSteps selectableSteps, GridDirection? filledDirection = null, int? side = null)
    {
        EnsureSquareDirections();
        var enabledMask = 0;
        if (selectableSteps != null)
        {
            foreach (var step in selectableSteps.GetSteps())
            {
                var dir = (int)step.Direction;
                if (dir >= 0 && dir < 8) enabledMask |= 1 << dir;
            }
        }
        if (enabledMask == 0)
        {
            HideSquareDirections();
            return;
        }
        var rootPos = _gridRenderer.CellCenter(center);
        rootPos.y = _gridRenderer.SurfaceLevel(center);
        _squareDirectionsRoot.transform.position = rootPos;
        _fillBlock ??= new MaterialPropertyBlock();
        _fillBlock.SetColor("_Color", Color.white);
        var filledIndex = filledDirection.HasValue ? (int)filledDirection.Value : -1;
        for (var dir = 0; dir < 8; dir++)
        {
            var slot = _squareDirectionSlots[dir];
            var enabled = (enabledMask & (1 << dir)) != 0;
            var isFilled = enabled && dir == filledIndex;
            slot.Hollow.SetActive(enabled && !isFilled);
            slot.Filled.SetActive(isFilled);
            if (isFilled) slot.FillRenderer.SetPropertyBlock(_fillBlock);
        }
        _squareDirectionsRoot.SetActive(true);
    }

    private void HighlightSteps(GridSteps gridSteps, HighlightType type)
    {
        foreach (var step in gridSteps.GetSteps())
        {
            SetHighlight(step.Position, type);
            ShowDirectionalArrow(step, Color.white, 1f);
        }
        HighlightsChanged?.Invoke();
    }

    private void ShowDirectionalArrow(GridStep step, Color color, float scale = 1f)
    {
        var index = step.Position.Dim1;
        var arrow = _directionalArrows[index];
        arrow.sprite = _directionalArrowSprites[(int)step.Direction];
        arrow.color = color;
        arrow.transform.localScale = Vector3.one * scale;
        arrow.gameObject.SetActive(true);
    }

    private void SetHighlight(GridPosition position, HighlightType type)
    {
        var cube = _positionCubes[position.Dim1];
        if (cube != null) cube.SetHighlight(type);
        _highlights[position.Dim1] = type;
    }
}
