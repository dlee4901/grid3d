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
    [SerializeField] private float _fallHeight = 2f;
    [SerializeField] private float _fallGravity = 30f;
    [SerializeField] private float _fallStagger = 0.01f;
    [SerializeField] private float _captureOutlineWidth = 0.036f;

    private PositionCube[] _positionCubes;
    private GameObject[] _terrainProps;
    private TerrainType[] _propTerrain;
    private GameObject _captureZoneOutline;
    private Mesh _captureZoneMesh;
    private Material _captureZoneMaterial;
    private float _gridGroundLevel;

    private GridState GridState => _gridManager.GridState;

    public Grid Grid => _grid;
    public PositionCube PositionCubePrefab => _positionCubePrefab;
    public HighlightRenderer Highlights => _highlights;
    public EntityRenderer Entities => _entityRenderer;
    public GridPalette Palette => _highlights.Palette;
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
        if (_captureZoneMesh != null) Destroy(_captureZoneMesh);
        if (_captureZoneMaterial != null) Destroy(_captureZoneMaterial);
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
            if (_propTerrain[i] != terrain)
            {
                IdRegistry<TerrainAssets>.TryGet(terrain.ToString(), out var assets);
                _propTerrain[i] = terrain;
                if (_terrainProps[i] != null) Destroy(_terrainProps[i]);
                _terrainProps[i] = assets != null && assets.Prop != null
                    ? Instantiate(assets.Prop, CellCenter(position), Quaternion.identity, _positionCubes[i].transform)
                    : null;
            }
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
        if (_captureZoneOutline != null) Destroy(_captureZoneOutline);
        if (_captureZoneMesh != null) Destroy(_captureZoneMesh);
        _captureZoneOutline = null;
        _captureZoneMesh = null;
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
        BuildCaptureZoneOutline();
        TilesLandedAt = Time.time;
        if (_gridManager.BoardPreview) StartCoroutine(FallTiles());
    }

    private void BuildCaptureZoneOutline()
    {
        var definition = GridState.Definition;
        if (definition.HasPlayerCaptures || definition.CaptureZone.Count == 0) return;
        var captureSet = new HashSet<int>(definition.CaptureZone);
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();
        var half = 0.5f;
        var halfWidth = Mathf.Clamp(_captureOutlineWidth, 0.008f, 0.25f) * 0.5f;
        var color = (Color)Palette.CaptureOutline;
        foreach (var index in definition.CaptureZone)
        {
            var pos = new GridPosition(GridState, index);
            if (!pos.IsValid()) continue;
            var center = CellCenter(pos, 0.003f);
            var (x, y) = pos.Dim2;
            if (!IsCaptureCell(captureSet, x, y + 1))
                AddOutlineQuad(vertices, colors, triangles, center.x - half - halfWidth, center.x + half + halfWidth, center.z + half - halfWidth, center.z + half + halfWidth, center.y, color);
            if (!IsCaptureCell(captureSet, x, y - 1))
                AddOutlineQuad(vertices, colors, triangles, center.x - half - halfWidth, center.x + half + halfWidth, center.z - half - halfWidth, center.z - half + halfWidth, center.y, color);
            if (!IsCaptureCell(captureSet, x + 1, y))
                AddOutlineQuad(vertices, colors, triangles, center.x + half - halfWidth, center.x + half + halfWidth, center.z - half - halfWidth, center.z + half + halfWidth, center.y, color);
            if (!IsCaptureCell(captureSet, x - 1, y))
                AddOutlineQuad(vertices, colors, triangles, center.x - half - halfWidth, center.x - half + halfWidth, center.z - half - halfWidth, center.z + half + halfWidth, center.y, color);
        }
        if (vertices.Count == 0) return;
        _captureZoneMesh = new Mesh();
        _captureZoneMesh.name = "CaptureZoneOutline";
        _captureZoneMesh.SetVertices(vertices);
        _captureZoneMesh.SetColors(colors);
        _captureZoneMesh.SetTriangles(triangles, 0);
        _captureZoneMesh.RecalculateBounds();
        _captureZoneOutline = new GameObject("CaptureZoneOutline");
        _captureZoneOutline.transform.SetParent(transform, false);
        var filter = _captureZoneOutline.AddComponent<MeshFilter>();
        filter.sharedMesh = _captureZoneMesh;
        var renderer = _captureZoneOutline.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = GetOrCreateCaptureZoneMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private bool IsCaptureCell(HashSet<int> captureSet, int x, int y)
    {
        if (x < 0 || x >= GridState.X || y < 0 || y >= GridState.Y) return false;
        return captureSet.Contains(y * GridState.X + x);
    }

    private static void AddOutlineQuad(List<Vector3> vertices, List<Color> colors, List<int> triangles, float minX, float maxX, float minZ, float maxZ, float y, Color color)
    {
        var v = vertices.Count;
        vertices.Add(new Vector3(minX, y, minZ));
        vertices.Add(new Vector3(minX, y, maxZ));
        vertices.Add(new Vector3(maxX, y, maxZ));
        vertices.Add(new Vector3(maxX, y, minZ));
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
        triangles.Add(v);
        triangles.Add(v + 1);
        triangles.Add(v + 2);
        triangles.Add(v);
        triangles.Add(v + 2);
        triangles.Add(v + 3);
    }

    private Material GetOrCreateCaptureZoneMaterial()
    {
        if (_captureZoneMaterial != null) return _captureZoneMaterial;
        var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        _captureZoneMaterial = new Material(shader);
        _captureZoneMaterial.color = Color.white;
        _captureZoneMaterial.renderQueue = 2999;
        return _captureZoneMaterial;
    }

    private IEnumerator FallTiles()
    {
        if (_captureZoneOutline != null) _captureZoneOutline.SetActive(false);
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
        if (_captureZoneOutline != null) _captureZoneOutline.SetActive(true);
    }
}
