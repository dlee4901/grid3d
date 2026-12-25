using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class GridRenderer : LoggableBehaviour
{
    [SerializeField] private GridManager _gridManager;

    [SerializeField] private CameraRig _cameraRig;
    [SerializeField] private Grid _grid;
    [SerializeField] private PositionCube _positionCubePrefab;
    [SerializeField] private EntityRenderer _entityRenderer;
    [SerializeField] private HighlightRenderer _highlights;
    [SerializeField] private MovePathRenderer _movePaths;
    [SerializeField] private float _boardHeight;
    [SerializeField] private float _waterDepth = 0.14f;
    [SerializeField] private float _chasmFloorThickness = 0.02f;
    [SerializeField] private float _fallHeight = 2f;
    [SerializeField] private float _fallGravity = 30f;
    [SerializeField] private float _fallStagger = 0.01f;

    private PositionCube[] _positionCubes;
    private TerrainType[] _renderedTerrain;
    private float _gridGroundLevel;

    private GridState GridState => _gridManager.GridState;

    public Grid Grid => _grid;
    public CameraRig CameraRig => _cameraRig;
    public PositionCube PositionCubePrefab => _positionCubePrefab;
    public HighlightRenderer Highlights => _highlights;
    public EntityRenderer Entities => _entityRenderer;
    public GridPalette Palette => _highlights.Palette;
    public float GroundLevel => _gridGroundLevel;
    public float WaterDepth => _waterDepth;
    public float TilesLandedAt { get; private set; }

    public Vector3 CellCenter(GridPosition position, float heightOffset = 0f)
        => _grid.CellToWorld(new Vector3Int(position.Dim2.x, position.Dim2.y, 0))
           + new Vector3(0.5f, _gridGroundLevel + heightOffset, 0.5f);

    public float SurfaceLevel(GridPosition position)
    {
        if (_gridManager != null
            && _gridManager.IsGameStarted
            && _gridManager.DisplayedState.TryGetTerrain(position, out var terrain)
            && terrain == TerrainType.Water)
        {
            return _gridGroundLevel - _waterDepth;
        }
        return _gridGroundLevel;
    }

    private void Start()
    {
        _gridManager.GameStarted += OnGameStarted;
        if (_gridManager.IsGameStarted) OnGameStarted();
    }

    private void OnDestroy()
    {
        if (_gridManager == null) return;
        _gridManager.GameStarted -= OnGameStarted;
        _gridManager.DisplayChanged -= RefreshUnitEdges;
    }

    private void OnGameStarted() => Build();

    public void Build()
    {
        if (_positionCubes != null) return;
        _grid.gameObject.SetActive(true);
        InitRendering();
        InitCamera();
        _highlights.Build(_positionCubes);
        _movePaths.Build();
        _entityRenderer.Build();
        RefreshUnitEdges();
        _gridManager.DisplayChanged += RefreshUnitEdges;
    }

    public void RefreshUnitEdges()
    {
        _highlights.SetUnitEdges(_gridManager.DisplayedState, _gridManager.ViewerSide, _gridManager.BoardPreview);
        RefreshTerrainTiles();
        RefreshCaptureTiles();
    }

    private void RefreshTerrainTiles()
    {
        if (_positionCubes == null || _renderedTerrain == null) return;
        var state = _gridManager.DisplayedState;
        var cubeHeight = _positionCubePrefab.transform.localScale.y;
        for (var i = 0; i < _positionCubes.Length; i++)
        {
            var cube = _positionCubes[i];
            if (cube == null) continue;
            var pos = new GridPosition(state, i);
            if (!state.TryGetTerrain(pos, out var terrain)) continue;
            if (_renderedTerrain[i] == terrain) continue;
            _renderedTerrain[i] = terrain;
            cube.SetTerrain(terrain);
            ApplyTerrainTransform(cube, pos, terrain, cubeHeight);
        }
    }

    private void ApplyTerrainTransform(PositionCube cube, GridPosition gridPosition, TerrainType terrain, float cubeHeight)
    {
        var baseScale = _positionCubePrefab.transform.localScale;
        var heightOffset = -cubeHeight / 2f;
        var height = cubeHeight;
        if (terrain == TerrainType.Water)
        {
            height = Mathf.Max(0.01f, cubeHeight - _waterDepth);
            heightOffset = -cubeHeight + height * 0.5f;
        }
        else if (terrain == TerrainType.Chasm)
        {
            height = _chasmFloorThickness;
            heightOffset = -cubeHeight + _chasmFloorThickness * 0.5f;
        }
        cube.transform.localScale = new Vector3(baseScale.x, height, baseScale.z);
        cube.transform.position = CellCenter(gridPosition, heightOffset);
    }

    private void RefreshCaptureTiles()
    {
        if (_positionCubes == null) return;
        var state = _gridManager.DisplayedState;
        var viewerSide = _gridManager.ViewerSide;
        for (var i = 0; i < _positionCubes.Length; i++)
        {
            var cube = _positionCubes[i];
            if (cube == null) continue;
            var pos = new GridPosition(state, i);
            if (!state.TryGetTerrain(pos, out var terrain) || terrain != TerrainType.Capture) continue;
            var ownerSide = state.GetCaptureOwnerSide(pos);
            Color? color = ownerSide > 0 ? Palette.CaptureColorForSide(ownerSide, viewerSide) : null;
            cube.SetCaptureColor(color);
        }
    }

    public void Rebuild()
    {
        if (_positionCubes == null) return;
        DestroyBoard();
        InitRendering();
        _cameraRig.Retarget(BoardBounds());
        _highlights.Build(_positionCubes);
        RefreshUnitEdges();
    }

    private void DestroyBoard()
    {
        StopAllCoroutines();
        foreach (var cube in _positionCubes)
            if (cube != null) Destroy(cube.gameObject);
    }

    private void InitCamera()
    {
        _cameraRig.Build(BoardBounds());
    }

    private Bounds BoardBounds()
    {
        var min = _grid.CellToWorld(Vector3Int.zero) + new Vector3(0f, _gridGroundLevel, 0f);
        var max = _grid.CellToWorld(new Vector3Int(GridState.X, GridState.Y, 0)) + new Vector3(0f, _gridGroundLevel, 0f);
        var bounds = new Bounds();
        bounds.SetMinMax(min, max);
        return bounds;
    }

    private void InitRendering()
    {
        _gridGroundLevel = _boardHeight;
        var cubeHeight = _positionCubePrefab.transform.localScale.y;
        _positionCubes = new PositionCube[GridState.Size];
        _renderedTerrain = new TerrainType[GridState.Size];
        var definition = GridState.Definition;
        var state = _gridManager.DisplayedState;
        for (var x = 0; x < GridState.X; x++)
        {
            for (var y = 0; y < GridState.Y; y++)
            {
                var gridPosition = new GridPosition(GridState, (x, y));
                if (!gridPosition.IsValid()) continue;
                var terrain = state.TryGetTerrain(gridPosition, out var liveTerrain) ? liveTerrain : definition.GetTerrain(gridPosition);
                var cube = Instantiate(_positionCubePrefab, CellCenter(gridPosition), Quaternion.identity, gameObject.transform);
                ApplyTerrainTransform(cube, gridPosition, terrain, cubeHeight);
                _positionCubes[gridPosition.Dim1] = cube;
                _renderedTerrain[gridPosition.Dim1] = terrain;
                cube.SetTerrain(terrain);
                cube.SetSpawnSquare(definition.IsSpawnSquare(gridPosition));
            }
        }
        TilesLandedAt = Time.time;
        if (_gridManager.BoardPreview) StartCoroutine(FallTiles());
    }

    private IEnumerator FallTiles()
    {
        var targets = new Vector3[_positionCubes.Length];
        var delays = new float[_positionCubes.Length];
        var order = 0;
        for (var i = 0; i < _positionCubes.Length; i++)
        {
            var cube = _positionCubes[i];
            if (cube == null) continue;
            targets[i] = cube.transform.position;
            delays[i] = _fallStagger * order;
            order++;
            cube.transform.position = targets[i] + Vector3.up * _fallHeight;
            cube.gameObject.SetActive(false);
        }
        var start = Time.time;
        var lastDelay = _fallStagger * Mathf.Max(0, order - 1);
        TilesLandedAt = start + lastDelay + Mathf.Sqrt(2f * _fallHeight / _fallGravity);
        var falling = true;
        while (falling)
        {
            falling = false;
            for (var i = 0; i < _positionCubes.Length; i++)
            {
                var cube = _positionCubes[i];
                if (cube == null) continue;
                var elapsed = Time.time - start - delays[i];
                if (elapsed < 0f)
                {
                    falling = true;
                    continue;
                }
                cube.gameObject.SetActive(true);
                var height = Mathf.Max(0f, _fallHeight - 0.5f * _fallGravity * elapsed * elapsed);
                if (height > 0f) falling = true;
                cube.transform.position = targets[i] + Vector3.up * height;
            }
            if (falling) yield return null;
        }
    }
}
