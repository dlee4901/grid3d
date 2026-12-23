using System;
using System.Collections.Generic;

public enum TerrainType { Plain, Water, Chasm, Capture }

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
    public int Player { get; init; }
}

public sealed class GridDefinition : IDisplayNamed
{
    public int CaptureWinPoints { get; init; } = 20;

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
    public bool RosterMode { get; init; }
    public bool CardManaMode { get; init; }
    public int MaxCardCopies { get; init; } = 2;
    public int DeckSize { get; init; }
    public int MaxManaCap { get; init; } = 10;
    public int MaxHandSize { get; init; } = 10;
    public bool RequireSummonSource { get; init; }
    public int ActiveRosterSize { get; init; } = 3;
    public IReadOnlyList<SeatTransform> SeatTransforms { get; init; }

    public List<TerrainPlacement> Terrain { get; init; }
    public List<PositionConfig> PlayerStartPositions { get; init; }
    public List<EntityStartConfig> EntityStartPositions { get; init; }

    public GridShape Shape { get; private set; }
    public TerrainType[] TerrainMap { get; private set; }
    public IReadOnlyDictionary<int, int> SpawnPlayers => _spawnPlayers;
    public IReadOnlyDictionary<int, HashSet<int>> PlayerSpawns => _playerSpawns;
    public bool HasCaptureTiles { get; private set; }

    private static readonly SeatTransform[] DefaultTwoPlayerTransforms = { SeatTransform.Identity, SeatTransform.Rotate180 };

    private readonly Dictionary<int, int> _spawnPlayers = new();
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
        return Entity.Create(config, player, SideOf(player), FacingOf(player));
    }

    public Entity CreateEntity(EntityConfig config, int player, GridDirectionFacing facing)
    {
        return Entity.Create(config, player, SideOf(player), facing);
    }

    public GridDefinition WithCardManaMode(int openingHandSize = 4, int maxManaCap = 10, int maxCardCopies = 2)
    {
        var copy = new GridDefinition
        {
            CaptureWinPoints = CaptureWinPoints,
            Id = Id,
            DisplayName = DisplayName,
            X = X,
            Y = Y,
            Layout = Layout,
            MaxTeamCost = MaxTeamCost,
            Format = Format,
            RosterMode = true,
            CardManaMode = true,
            MaxCardCopies = maxCardCopies,
            DeckSize = DeckSize,
            MaxManaCap = maxManaCap,
            MaxHandSize = MaxHandSize,
            RequireSummonSource = RequireSummonSource,
            ActiveRosterSize = openingHandSize,
            SeatTransforms = SeatTransforms,
            Terrain = Terrain,
            PlayerStartPositions = PlayerStartPositions,
            EntityStartPositions = EntityStartPositions
        };
        copy.Init();
        return copy;
    }

    public GridDefinition WithDeckSize(int deckSize)
    {
        var copy = new GridDefinition
        {
            CaptureWinPoints = CaptureWinPoints,
            Id = Id,
            DisplayName = DisplayName,
            X = X,
            Y = Y,
            Layout = Layout,
            MaxTeamCost = MaxTeamCost,
            Format = Format,
            RosterMode = RosterMode,
            CardManaMode = CardManaMode,
            MaxCardCopies = MaxCardCopies,
            DeckSize = deckSize,
            MaxManaCap = MaxManaCap,
            MaxHandSize = MaxHandSize,
            RequireSummonSource = RequireSummonSource,
            ActiveRosterSize = ActiveRosterSize,
            SeatTransforms = SeatTransforms,
            Terrain = Terrain,
            PlayerStartPositions = PlayerStartPositions,
            EntityStartPositions = EntityStartPositions
        };
        copy.Init();
        return copy;
    }

    internal void Init()
    {
        Shape = new GridShape(X, Y, Layout);
        TerrainMap = new TerrainType[Size];
        HasCaptureTiles = false;
        if (Terrain != null)
        {
            foreach (var spec in Terrain)
            {
                if (!Enum.TryParse(spec.TerrainType, out TerrainType t) || t == TerrainType.Plain) continue;
                foreach (var pos in ResolvePositions(spec))
                {
                    if (TerrainMap[pos.Dim1] != TerrainType.Plain) continue;
                    TerrainMap[pos.Dim1] = t;
                    if (t == TerrainType.Capture) HasCaptureTiles = true;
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
        ComputeFacings();
        IsSymmetric = ComputeSymmetric();
    }

    public TerrainType GetTerrain(GridPosition position)
    {
        if (!position.IsValid() || TerrainMap == null) return TerrainType.Plain;
        return TerrainMap[position.Dim1];
    }

    public bool IsChasm(GridPosition position) => GetTerrain(position) == TerrainType.Chasm;

    public bool IsSummonable(GridPosition position) => position.IsValid() && GetTerrain(position) == TerrainType.Plain;

    public bool IsSpawnSquare(GridPosition position) => position.IsValid() && _spawnPlayers.ContainsKey(position.Dim1);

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
}
