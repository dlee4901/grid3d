using System.Collections;
using UnityEngine;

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
    [SerializeField] private float _fallHeight = 2f;
    [SerializeField] private float _fallGravity = 30f;
    [SerializeField] private float _fallStagger = 0.01f;

    private PositionCube[] _positionCubes;
    private GameObject[] _terrainProps;
    private TerrainType[] _propTerrain;
    private float _gridGroundLevel;

    private GridState GridState => _gridManager.GridState;

    public Grid Grid => _grid;
    public PositionCube PositionCubePrefab => _positionCubePrefab;
    public HighlightRenderer Highlights => _highlights;
    public EntityRenderer Entities => _entityRenderer;
    public float TilesLandedAt { get; private set; }

    public Vector3 CellCenter(GridPosition position, float heightOffset = 0f)
        => _grid.CellToWorld(new Vector3Int(position.Dim2.x, position.Dim2.y, 0))
           + new Vector3(0.5f, _gridGroundLevel + heightOffset, 0.5f);

    private void Start()
    {
        _gridManager.GameStarted += OnGameStarted;
        if (_gridManager.IsGameStarted) OnGameStarted();
    }

    private void OnDestroy()
    {
        if (_gridManager == null) return;
        _gridManager.GameStarted -= OnGameStarted;
        _gridManager.DisplayChanged -= RefreshTerrain;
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
        RefreshTerrain();
        RefreshUnitEdges();
        _gridManager.DisplayChanged += RefreshTerrain;
        _gridManager.DisplayChanged += RefreshUnitEdges;
    }

    public void RefreshUnitEdges()
    {
        _highlights.SetUnitEdges(_gridManager.DisplayedState, _gridManager.ViewerSide, _gridManager.BoardPreview);
    }

    private void RefreshTerrain()
    {
        var state = _gridManager.DisplayedState;
        for (var i = 0; i < _positionCubes.Length; i++)
        {
            if (_positionCubes[i] == null) continue;
            var position = new GridPosition(state, i);
            state.TryGetTerrain(position, out var terrain);
            IdRegistry<TerrainAssets>.TryGet(terrain.ToString(), out var assets);
            if (_propTerrain[i] == terrain) continue;
            _propTerrain[i] = terrain;
            if (_terrainProps[i] != null) Destroy(_terrainProps[i]);
            _terrainProps[i] = assets != null && assets.Prop != null
                ? Instantiate(assets.Prop, CellCenter(position), Quaternion.identity, _positionCubes[i].transform)
                : null;
        }
    }

    public void Rebuild()
    {
        if (_positionCubes == null) return;
        DestroyBoard();
        InitRendering();
        _cameraRig.Retarget(BoardBounds());
        _highlights.Build(_positionCubes);
        RefreshTerrain();
        RefreshUnitEdges();
    }

    private void DestroyBoard()
    {
        StopAllCoroutines();
        foreach (var cube in _positionCubes)
            if (cube != null) Destroy(cube.gameObject);
        foreach (var prop in _terrainProps)
            if (prop != null) Destroy(prop);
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
        _terrainProps = new GameObject[GridState.Size];
        _propTerrain = new TerrainType[GridState.Size];
        for (var x = 0; x < GridState.X; x++)
        {
            for (var y = 0; y < GridState.Y; y++)
            {
                var gridPosition = new GridPosition(GridState, (x, y));
                if (!gridPosition.IsValid()) continue;
                var cube = Instantiate(_positionCubePrefab, CellCenter(gridPosition, -cubeHeight / 2f), Quaternion.identity, gameObject.transform);
                _positionCubes[gridPosition.Dim1] = cube;
                var definition = GridState.Definition;
                if (definition.HasPlayerCaptures)
                {
                    var capturePlayer = definition.GetCapturePlayer(gridPosition);
                    var captureSide = capturePlayer > 0 ? definition.SideOf(capturePlayer) : 0;
                    cube.SetCaptureSide(captureSide, _gridManager.ViewerSide);
                    cube.SetSpawnSquare(definition.IsSpawnSquare(gridPosition));
                }
                else
                {
                    cube.SetCaptureZone(definition.IsCaptureZone(gridPosition));
                }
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
