using System;
using System.Collections.Generic;

public enum TerrainType { Plain, Water, Chasm }

public enum SeatTransform { Identity, Rotate180, MirrorX, MirrorY }

public class PositionConfig
{
    public List<int> PositionValues { get; init; } = new();
    public List<IntRange> PositionRanges { get; init; } = new();
}

public class TerrainPlacement : PositionConfig
{
    public string TerrainType { get; init; }
}

public class EntityStartConfig : PositionConfig
{
    public string EntityId { get; init; }
}

public sealed class GridDefinition : IDisplayNamed
{
    public string Id { get; init; }
    public string DisplayName { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public string[] Layout { get; init; }
    public int MaxTeamCost
    {
        get => _maxTeamCost ?? Math.Max(X, Y) * 2;
        init => _maxTeamCost = value;
    }
    public MatchFormat Format { get; init; } = MatchFormat.OneVsOne;
    public int PlayerCount => Format.PlayerCount();
    public int CaptureTurns { get; init; } = 3;
    public bool RosterMode { get; init; }
    public int ActiveRosterSize { get; init; } = 3;
    public IReadOnlyList<SeatTransform> SeatTransforms { get; init; }

    public List<TerrainPlacement> Terrain { get; init; }
    public List<PositionConfig> PlayerStartPositions { get; init; }
    public List<PositionConfig> PlayerCapturePositions { get; init; }
    public PositionConfig BonusActionPositions { get; init; }
    public List<EntityStartConfig> EntityStartPositions { get; init; }

    public GridShape Shape { get; private set; }
    public TerrainType[] TerrainMap { get; private set; }
    public IReadOnlyDictionary<int, int> SpawnPlayers => _spawnPlayers;
    public IReadOnlyDictionary<int, HashSet<int>> PlayerSpawns => _playerSpawns;
    public IReadOnlyDictionary<int, int> CapturePlayers => _capturePlayers;
    public IReadOnlyList<int> CaptureZone => _captureZone;
    public IReadOnlyCollection<int> BonusActionSquares => _bonusActionSquares;
    public bool HasPlayerCaptures => _capturePlayers.Count > 0;

    private static readonly SeatTransform[] DefaultTwoPlayerTransforms = { SeatTransform.Identity, SeatTransform.Rotate180 };

    private readonly Dictionary<int, int> _spawnPlayers = new();
    private readonly Dictionary<int, int> _capturePlayers = new();
    private readonly List<int> _captureZone = new();
    private readonly HashSet<int> _bonusActionSquares = new();
    private readonly int? _maxTeamCost;
    private readonly Dictionary<int, HashSet<int>> _playerSpawns = new();
    private GridDirectionFacing[] _facings;

    public int Size => X * Y;
    public bool IsSymmetric { get; private set; }

    public int SideOf(int player) => Format.SideOf(player);

    public GridDirectionFacing FacingOf(int player)
        => player >= 1 && player < _facings.Length ? _facings[player] : GridDirectionFacing.North;

    public Entity CreateEntity(EntityConfig config, int player)
    {
        var owner = config.IsObstacle ? 0 : player;
        return Entity.Create(config, owner, SideOf(owner), FacingOf(owner));
    }

    public Entity CreateEntity(EntityConfig config, int player, GridDirectionFacing facing)
    {
        var owner = config.IsObstacle ? 0 : player;
        return Entity.Create(config, owner, SideOf(owner), facing);
    }

    internal void Init()
    {
        Shape = new GridShape(X, Y, Layout);
        TerrainMap = new TerrainType[Size];
        if (Terrain != null)
        {
            foreach (var spec in Terrain)
            {
                if (!Enum.TryParse(spec.TerrainType, out TerrainType t) || t == TerrainType.Plain) continue;
                foreach (var pos in ResolvePositions(spec))
                {
                    if (TerrainMap[pos.Dim1] != TerrainType.Plain) continue;
                    TerrainMap[pos.Dim1] = t;
                }
            }
        }
        
        _spawnPlayers.Clear();
        _playerSpawns.Clear();
        if (PlayerStartPositions != null)
        {
            for (var i = 0; i < PlayerStartPositions.Count; i++)
            {
                var player = i + 1;
                foreach (var pos in ResolvePositions(PlayerStartPositions[i]))
                    SetSpawnPlayer(pos, player);
            }
        }
        _capturePlayers.Clear();
        _captureZone.Clear();
        if (PlayerCapturePositions != null)
        {
            for (var i = 0; i < PlayerCapturePositions.Count; i++)
            {
                var player = i + 1;
                foreach (var pos in ResolvePositions(PlayerCapturePositions[i]))
                {
                    if (!_capturePlayers.TryAdd(pos.Dim1, player)) continue;
                    _captureZone.Add(pos.Dim1);
                }
            }
        }
        else
        {
            BuildCaptureZone();
        }
        _bonusActionSquares.Clear();
        if (BonusActionPositions != null)
        {
            foreach (var pos in ResolvePositions(BonusActionPositions))
            {
                _bonusActionSquares.Add(pos.Dim1);
            }
        }
        ComputeFacings();
        IsSymmetric = ComputeSymmetric();
    }

    public bool IsCaptureZone(GridPosition position) => position.IsValid() && _captureZone.Contains(position.Dim1);

    public bool IsBonusActionSquare(GridPosition position) => position.IsValid() && _bonusActionSquares.Contains(position.Dim1);

    public TerrainType GetTerrain(GridPosition position)
    {
        if (!position.IsValid() || TerrainMap == null) return TerrainType.Plain;
        return TerrainMap[position.Dim1];
    }

    public bool IsChasm(GridPosition position) => GetTerrain(position) == TerrainType.Chasm;

    public bool IsSummonable(GridPosition position) => position.IsValid() && !IsCaptureZone(position) && GetTerrain(position) == TerrainType.Plain;

    public int GetCapturePlayer(GridPosition position) => position.IsValid() ? _capturePlayers.GetValueOrDefault(position.Dim1, 0) : 0;

    public bool IsSpawnSquare(GridPosition position) => position.IsValid() && _spawnPlayers.ContainsKey(position.Dim1);

    private void BuildCaptureZone()
    {
        var centerX = X / 2;
        var centerY = Y / 2;
        if (X % 2 == 0 && Y % 2 == 0)
        {
            AddCaptureCell(centerX - 1, centerY - 1);
            AddCaptureCell(centerX, centerY - 1);
            AddCaptureCell(centerX - 1, centerY);
            AddCaptureCell(centerX, centerY);
            return;
        }
        if (X % 2 == 1 && Y % 2 == 1)
        {
            AddCaptureCell(centerX, centerY - 1);
            AddCaptureCell(centerX - 1, centerY);
            AddCaptureCell(centerX, centerY);
            AddCaptureCell(centerX + 1, centerY);
            AddCaptureCell(centerX, centerY + 1);
        }
    }

    private void AddCaptureCell(int x, int y)
    {
        if (Shape.Contains((x, y))) _captureZone.Add(y * X + x);
    }
    
    private void ComputeFacings()
    {
        _facings = new GridDirectionFacing[PlayerCount + 1];
        var transforms = ResolvedSeatTransforms();
        if (transforms == null) return;
        for (var player = 1; player <= PlayerCount && player <= transforms.Count; player++)
            _facings[player] = FacingUnder(transforms[player - 1]);
    }

    private static GridDirectionFacing FacingUnder(SeatTransform transform)
    {
        switch (transform)
        {
            case SeatTransform.Rotate180:
                return GridDirectionFacing.South;
            case SeatTransform.MirrorY:
                return GridDirectionFacing.South;
            default:
                return GridDirectionFacing.North;
        }
    }

    private IReadOnlyList<SeatTransform> ResolvedSeatTransforms()
    {
        if (SeatTransforms != null) return SeatTransforms;
        if (PlayerCount != 2) return null;
        return DefaultTwoPlayerTransforms;
    }

    public int SeatPosition(int position, int fromSeat, int toSeat)
    {
        var transforms = ResolvedSeatTransforms();
        var (x, y) = Apply(transforms[fromSeat - 1], position % X, position / X);
        var (toX, toY) = Apply(transforms[toSeat - 1], x, y);
        return toY * X + toX;
    }

    private (int, int) Apply(SeatTransform transform, int x, int y)
    {
        switch (transform)
        {
            case SeatTransform.Rotate180:
                return (X - 1 - x, Y - 1 - y);
            case SeatTransform.MirrorX:
                return (X - 1 - x, y);
            case SeatTransform.MirrorY:
                return (x, Y - 1 - y);
            default:
                return (x, y);
        }
    }

    private bool ComputeSymmetric()
    {
        var transforms = ResolvedSeatTransforms();
        if (transforms == null || transforms.Count != PlayerCount) return false;
        for (var seat = 2; seat <= PlayerCount; seat++)
        {
            for (var position = 0; position < Size; position++)
            {
                var image = SeatPosition(position, 1, seat);
                if (Shape.Contains(position) != Shape.Contains(image)) return false;
                if (TerrainMap[position] != TerrainMap[image]) return false;
                var ownSpawn = _spawnPlayers.GetValueOrDefault(position, 0) == 1;
                var imageSpawn = _spawnPlayers.GetValueOrDefault(image, 0) == seat;
                if (ownSpawn != imageSpawn) return false;
                var ownCapture = _capturePlayers.GetValueOrDefault(position, 0) == 1;
                var imageCapture = _capturePlayers.GetValueOrDefault(image, 0) == seat;
                if (ownCapture != imageCapture) return false;
                if (_bonusActionSquares.Contains(position) != _bonusActionSquares.Contains(image)) return false;
            }
        }
        return true;
    }

    public HashSet<GridPosition> ResolvePositions(PositionConfig config)
    {
        var positions = new HashSet<GridPosition>();
        if (config.PositionValues != null)
        {
            foreach (var position in config.PositionValues)
            {
                var gridPosition = new GridPosition(Shape, position);
                if (gridPosition.IsValid()) positions.Add(gridPosition);
            }
        }
        if (config.PositionRanges != null)
        {
            foreach (var range in config.PositionRanges)
            {
                for (var i = range.Start; i <= range.End; i++)
                {
                    var gridPosition = new GridPosition(Shape, i);
                    if (gridPosition.IsValid()) positions.Add(gridPosition);
                }
            }
        }
        return positions;
    }

    public int GetSpawnPlayer(GridPosition position) => _spawnPlayers.GetValueOrDefault(position.Dim1, 0);
    public HashSet<int> GetPlayerSpawnsOrNull(int player) => _playerSpawns.GetValueOrDefault(player, null);

    private bool SetSpawnPlayer(GridPosition position, int player)
    {
        if (GetSpawnPlayer(position) != 0) return false;
        _spawnPlayers[position.Dim1] = player;
        if (!_playerSpawns.TryGetValue(player, out var set))
            _playerSpawns[player] = set = new HashSet<int>();
        set.Add(position.Dim1);
        return true;
    }

    private bool SetTileTerrain(GridPosition position, TerrainType terrain)
    {
        if (!position.IsValid() || TerrainMap == null) return false;
        TerrainMap[position.Dim1] = terrain;
        return true;
    }
}
