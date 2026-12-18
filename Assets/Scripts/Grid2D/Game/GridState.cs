using System;
using System.Collections.Generic;

public enum GameOutcome { InProgress, Draw, Victory }

public sealed class GridState
{
    public const int DefaultStartingTimeMs = 600_000;

    public GridDefinition Definition { get; }
    public int StartingTimeMs { get; }
    public int Turn { get; private set; } = 1;
    public int ActivePlayer { get; private set; } = 1;
    public int ActionPoints { get; private set; }
    public GameOutcome Outcome { get; private set; } = GameOutcome.InProgress;
    public int Winner { get; private set; }
    public bool IsGameOver => Outcome != GameOutcome.InProgress;
    public bool CanPlayerAct(int player) => !IsGameOver && ActivePlayer == player;
    public bool HasActed(Entity entity) => _acted.Contains(entity.Uid);
    public bool UsedAbilityThisTurn(Entity entity) => _usedAbilityThisTurn.Contains(entity.Uid);

    public int X => Definition.X;
    public int Y => Definition.Y;
    public int Size => Definition.Size;
    public ResolutionOrder ResolutionOrder { get; } = new();
    internal TriggerSystem Triggers { get; }
    
    private readonly Entity[] _entities;
    private readonly TerrainType[] _terrain;
    private readonly int[] _terrainTurns;
    private readonly bool[] _treasureMarks;
    private readonly int[] _timeMs;
    private readonly int[] _captureHolds;
    private readonly bool[] _eliminated;
    private int _consecutivePasses;
    private readonly List<int> _acted = new();
    private readonly List<int> _moveOnly = new();
    private readonly List<int> _usedAbilityThisTurn = new();
    private bool _turnUsedAbility;
    private int _nextUid;
    
    private readonly TeamData[] _loadedTeams;
    private readonly List<string>[] _rosters;
    private readonly List<EntityMove> _moves = new();
    private readonly Dictionary<int, GridDirection?> _hitDirections = new();

    public IReadOnlyList<EntityMove> Moves => _moves;
    public GridDirection? HitDirectionOf(int uid) => _hitDirections.TryGetValue(uid, out var direction) ? direction : null;

    private int PlayerSlots => Definition.PlayerCount + 1;

    public GridState(GridDefinition definition, int startingTimeMs = DefaultStartingTimeMs)
    {
        Definition = definition;
        StartingTimeMs = startingTimeMs;
        Triggers = new TriggerSystem(this);
        _entities = new Entity[definition.Size];
        _terrain = (TerrainType[])definition.TerrainMap.Clone();
        _terrainTurns = (int[])definition.TerrainTurns.Clone();
        _treasureMarks = new bool[definition.Size];
        _loadedTeams = new TeamData[PlayerSlots];
        _rosters = new List<string>[PlayerSlots];
        _captureHolds = new int[PlayerSlots];
        _eliminated = new bool[PlayerSlots];

        _timeMs = new int[PlayerSlots];
        for (var p = 1; p <= Definition.PlayerCount; p++)
        {
            _timeMs[p] = startingTimeMs;
            _rosters[p] = new List<string>();
        }
        SeedStartingEntities();
        ActionPoints = StartingActionPoints(ActivePlayer);
    }
    
    internal void MarkAbilityUsed(Entity entity)
    {
        if (!_usedAbilityThisTurn.Contains(entity.Uid)) _usedAbilityThisTurn.Add(entity.Uid);
    }

    internal void GrantMoveAction(Entity entity)
    {
        if (entity == null) return;
        _acted.Remove(entity.Uid);
        if (!_moveOnly.Contains(entity.Uid)) _moveOnly.Add(entity.Uid);
    }

    internal void SpendActionPoints(int amount)
    {
        if (amount <= 0) return;
        ActionPoints = System.Math.Max(0, ActionPoints - amount);
    }

    internal void GrantActionPoints(int amount)
    {
        if (amount <= 0) return;
        ActionPoints += amount;
    }

    public int StartingActionPoints(int player)
    {
        if (!Definition.RosterMode) return 0;
        var points = 1;
        foreach (var index in Definition.BonusActionSquares)
        {
            if (IsOwnedBy(_entities[index], player)) points++;
        }
        return points;
    }

    internal void MarkActed(Entity entity, bool opener)
    {
        if (Definition.RosterMode) return;
        var first = !_turnUsedAbility;
        _turnUsedAbility = true;
        if (_moveOnly.Remove(entity.Uid))
        {
            _acted.Add(entity.Uid);
            return;
        }
        if (opener && first) return;
        _acted.Add(entity.Uid);
    }

    internal void AdvanceTurn()
    {
        _consecutivePasses = 0;
        StartNextTurn();
        ResolveForcedPasses();
    }

    internal void ResolveForcedPasses()
    {
        while (!IsGameOver && GetAvailableEntityPositions().Count == 0 && !CanSummonAny(ActivePlayer))
        {
            _consecutivePasses++;
            if (_consecutivePasses >= RemainingPlayers())
            {
                Outcome = GameOutcome.Draw;
                return;
            }
            StartNextTurn();
        }
    }

    internal bool Forfeit(int player)
    {
        if (IsGameOver || player < 1 || player > Definition.PlayerCount || _eliminated[player]) return false;
        for (var i = 0; i < _entities.Length; i++)
        {
            var entity = _entities[i];
            if (!IsOwnedBy(entity, player)) continue;
            RemoveEntity(entity.Position);
        }
        _rosters[player].Clear();
        _eliminated[player] = true;
        CheckVictory();
        if (IsGameOver || player != ActivePlayer) return true;
        _consecutivePasses = 0;
        BeginTurn(NextPlayer(ActivePlayer));
        ResolveForcedPasses();
        return true;
    }

    public bool IsEliminated(int player) => player >= 1 && player <= Definition.PlayerCount && _eliminated[player];

    public bool IsWinner(int player) => Outcome == GameOutcome.Victory && Definition.SideOf(player) == Winner;

    public IReadOnlyList<string> GetRoster(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return Array.Empty<string>();
        return _rosters[player];
    }

    public bool HasRosterUnit(int player, string unitId)
    {
        if (player < 1 || player > Definition.PlayerCount || string.IsNullOrEmpty(unitId)) return false;
        return _rosters[player].Contains(unitId);
    }

    public bool CanSummon(int player, string unitId, GridPosition position)
    {
        if (!CanPlayerAct(player)) return false;
        if (Definition.RosterMode && ActionPoints < 1) return false;
        if (!HasRosterUnit(player, unitId)) return false;
        if (!Definition.IsSummonable(position)) return false;
        return IsTraversable(position);
    }

    public bool CanSummon(int player, string unitId, GridPosition position, GridDirectionFacing facing)
    {
        if (!CanSummon(player, unitId, position)) return false;
        return facing == Definition.FacingOf(player) || DirectionTargeting.IsValidFacing(position, facing);
    }

    public bool CanSummonAny(int player)
    {
        if (player < 1 || player > Definition.PlayerCount || _rosters[player].Count == 0) return false;
        if (Definition.RosterMode && ActionPoints < 1) return false;
        for (var i = 0; i < _entities.Length; i++)
        {
            var position = new GridPosition(this, i);
            if (Definition.IsSummonable(position) && IsTraversable(position)) return true;
        }
        return false;
    }

    public HashSet<GridPosition> GetSummonablePositions(int player)
    {
        var positions = new HashSet<GridPosition>();
        if (!CanPlayerAct(player) || _rosters[player].Count == 0) return positions;
        if (Definition.RosterMode && ActionPoints < 1) return positions;
        for (var i = 0; i < _entities.Length; i++)
        {
            var position = new GridPosition(this, i);
            if (Definition.IsSummonable(position) && IsTraversable(position)) positions.Add(position);
        }
        return positions;
    }

    internal bool SummonUnit(int player, string unitId, GridPosition position, GridDirectionFacing facing)
    {
        if (!CanSummon(player, unitId, position, facing)) return false;
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return false;
        var index = _rosters[player].IndexOf(unitId);
        if (index < 0) return false;
        _rosters[player].RemoveAt(index);
        var entity = Definition.CreateEntity(config, player, facing);
        if (!SetEntityPosition(position, entity))
        {
            _rosters[player].Insert(index, unitId);
            return false;
        }
        Triggers.Emit(new TriggerEvent(GameEvent.Summoned, entity));
        Triggers.Resolve();
        return true;
    }

    internal bool ReorderRoster(int player, int fromIndex, int toIndex)
    {
        if (!Definition.RosterMode || !CanPlayerAct(player)) return false;
        if (player < 1 || player > Definition.PlayerCount) return false;
        var roster = _rosters[player];
        if (fromIndex < 0 || fromIndex >= roster.Count) return false;
        if (toIndex < 0 || toIndex >= roster.Count) return false;
        if (fromIndex == toIndex) return false;
        var unitId = roster[fromIndex];
        roster.RemoveAt(fromIndex);
        roster.Insert(toIndex, unitId);
        return true;
    }

    public HashSet<GridPosition> GetTelegraphedPositions(bool includeTurnEnd)
    {
        var positions = new HashSet<GridPosition>();
        foreach (var entity in ResolutionOrder.Entities)
        {
            if (!IsOnBoard(entity)) continue;
            if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            var origin = new GridSource(this, entity.Position, entity);
            foreach (var ability in abilities.List)
            {
                var isWindup = ability.IsWindingUp;
                var isActiveTurnStart = ability.Trigger != null
                    && ability.Trigger.On == GameEvent.TurnStart
                    && !ability.Locked
                    && ability.Cooldown == 0;
                var isInactiveTurnStart = includeTurnEnd
                    && ability.Trigger != null
                    && ability.Trigger.On == GameEvent.TurnStart
                    && !ability.Locked
                    && ability.Cooldown > 0;
                var isTurnEnd = includeTurnEnd
                    && ability.Trigger != null
                    && ability.Trigger.On == GameEvent.TurnEnd
                    && !ability.Locked
                    && ability.Cooldown == 0;
                if (!isWindup && !isActiveTurnStart && !isInactiveTurnStart && !isTurnEnd) continue;
                if (ability.Steps is { Count: > 0 })
                {
                    EffectResolver.CollectStepPositions(origin, ability.Steps, 0, positions);
                    continue;
                }
                GridSteps steps;
                if (ability.EffectTarget != null) steps = ability.EffectTarget.Resolve(origin);
                else if (ability.Area != null) steps = ability.Area.GetGridSteps(origin);
                else continue;
                foreach (var pos in steps.GetPositions()) positions.Add(pos);
            }
        }
        return positions;
    }

    internal void CheckEliminations()
    {
        if (IsGameOver) return;
        for (var player = 1; player <= Definition.PlayerCount; player++)
            if (!_eliminated[player] && !HasUnits(player)) _eliminated[player] = true;
        CheckVictory();
    }

    private bool HasUnits(int player)
    {
        if (_rosters[player].Count > 0) return true;
        foreach (var entity in _entities)
            if (IsOwnedBy(entity, player)) return true;
        return false;
    }

    private void CheckVictory()
    {
        var side = 0;
        for (var player = 1; player <= Definition.PlayerCount; player++)
        {
            if (_eliminated[player]) continue;
            var playerSide = Definition.SideOf(player);
            if (side != 0 && playerSide != side) return;
            side = playerSide;
        }
        if (side == 0)
        {
            Outcome = GameOutcome.Draw;
            return;
        }
        Outcome = GameOutcome.Victory;
        Winner = side;
    }

    private int RemainingPlayers()
    {
        var count = 0;
        for (var player = 1; player <= Definition.PlayerCount; player++)
            if (!_eliminated[player]) count++;
        return count;
    }

    private int NextPlayer(int player)
    {
        for (var step = 1; step <= Definition.PlayerCount; step++)
        {
            var next = (player - 1 + step) % Definition.PlayerCount + 1;
            if (!_eliminated[next]) return next;
        }
        return player;
    }

    private void StartNextTurn()
    {
        TickCooldowns(ActivePlayer);
        TickWindups(ActivePlayer);
        foreach (var entity in ResolutionOrder.Entities)
            if (IsOwnedBy(entity, ActivePlayer))
                Triggers.Emit(new TriggerEvent(GameEvent.TurnEnd, entity));
        Triggers.Resolve();
        ApplyTurnEndTerrain(ActivePlayer);
        ClearTriggeredStatuses();
        TickTerrain();
        CheckEliminations();
        if (IsGameOver) return;
        PromoteCaptureZoneUnits(ActivePlayer);
        BeginTurn(NextPlayer(ActivePlayer));
    }

    private void TickWindups(int player)
    {
        var entities = new List<Entity>(ResolutionOrder.Entities);
        foreach (var entity in entities)
        {
            if (!IsOnBoard(entity)) continue;
            if (!IsOwnedBy(entity, player)) continue;
            if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            foreach (var ability in abilities.List)
            {
                if (!ability.IsWindingUp) continue;
                if (!ability.TickWindup()) continue;
                if (!IsOnBoard(entity)) break;
                var origin = new GridSource(this, entity.Position, entity);
                var ctx = new EffectContext(origin, null, ability, null);
                if (ability.Steps is { Count: > 0 })
                {
                    if (ability.Config.Cooldown > 0) ability.RecordCast();
                    EffectResolver.RunSteps(ctx, ability.Steps);
                    Triggers.Resolve();
                    continue;
                }
                GridSteps steps;
                if (ability.EffectTarget != null)
                    steps = ability.EffectTarget.ResolveSteps(ctx);
                else if (ability.Area != null)
                    steps = ability.Area.GetGridSteps(origin);
                else
                {
                    steps = new GridSteps();
                    steps.Add(new GridStep(entity.Position, GridDirection.All, 0));
                }
                if (ability.Config.Cooldown > 0) ability.RecordCast();
                if (ability.EffectTarget is SeekTargeting seek) seek.FaceTarget(origin);
                EffectResolver.Run(ctx, ability.EffectTarget, steps, ability.Effects);
                Triggers.Resolve();
            }
        }
    }

    private void ClearTriggeredStatuses()
    {
        foreach (var entity in new List<Entity>(ResolutionOrder.Entities))
        {
            if (!entity.TryGetComponent<StatusComponent>(out var statuses)) continue;
            for (var i = statuses.Statuses.Count - 1; i >= 0; i--)
            {
                var status = statuses.Statuses[i];
                if (!status.Config.ExpireAfterTriggered || status.Param == 0) continue;
                ApplyStatus(entity, status.Config, -status.Count);
            }
        }
    }

    private void PromoteCaptureZoneUnits(int player)
    {
        if (Definition.RosterMode || Definition.HasPlayerCaptures) return;
        var entities = new List<Entity>(ResolutionOrder.Entities);
        foreach (var entity in entities)
        {
            if (!Definition.IsCaptureZone(entity.Position)) continue;
            if (!IsOwnedBy(entity, player)) continue;
            ResolutionOrder.MoveToFront(entity);
        }
    }

    private void BeginTurn(int player)
    {
        ActivePlayer = player;
        Turn++;
        ActionPoints = StartingActionPoints(player);
        _acted.Clear();
        _moveOnly.Clear();
        _usedAbilityThisTurn.Clear();
        _turnUsedAbility = false;
        TickCapture();
        if (IsGameOver) return;
        foreach (var entity in ResolutionOrder.Entities)
            if (IsOwnedBy(entity, ActivePlayer))
                Triggers.Emit(new TriggerEvent(GameEvent.TurnStart, entity));
        Triggers.Resolve();
        CheckEliminations();
    }

    public int GetCaptureHold(int player) => player < 1 || player > Definition.PlayerCount ? 0 : _captureHolds[player];

    private void TickCapture()
    {
        if (Definition.HasPlayerCaptures) return;
        _captureHolds[ActivePlayer] = HoldsCaptureZone(ActivePlayer) ? _captureHolds[ActivePlayer] + 1 : 0;
        if (_captureHolds[ActivePlayer] < Definition.CaptureTurns) return;
        Outcome = GameOutcome.Victory;
        Winner = Definition.SideOf(ActivePlayer);
    }

    private void CheckPlayerCapture(Entity entity, GridPosition position)
    {
        if (IsGameOver || !Definition.HasPlayerCaptures || entity == null) return;
        var owner = Definition.GetCapturePlayer(position);
        if (owner == 0) return;
        if (!entity.TryGetComponent<ControlComponent>(out var control) || control.PlayerController == 0) return;
        if (control.Side == Definition.SideOf(owner)) return;
        Outcome = GameOutcome.Victory;
        Winner = control.Side;
    }

    private bool HoldsCaptureZone(int player)
    {
        var held = false;
        var side = Definition.SideOf(player);
        foreach (var position in Definition.CaptureZone)
        {
            var entity = _entities[position];
            if (entity == null) continue;
            if (!entity.TryGetComponent<ControlComponent>(out var control) || control.PlayerController == 0 || control.Side != side) return false;
            held = true;
        }
        return held;
    }

    public int GetTimeMs(int player) => player < 1 || player > Definition.PlayerCount ? 0 : _timeMs[player];

    internal void SpendTime(int player, int elapsedMs)
    {
        if (player < 1 || player > Definition.PlayerCount) return;
        _timeMs[player] = System.Math.Max(0, _timeMs[player] - System.Math.Max(0, elapsedMs));
    }

    public int GetSpawnPlayer(GridPosition position) => Definition.GetSpawnPlayer(position);

    public bool HasTreasureMark(GridPosition position) => position.IsValid() && _treasureMarks[position.Dim1];

    internal void SetTreasureMark(GridPosition position, bool marked)
    {
        if (!position.IsValid()) return;
        _treasureMarks[position.Dim1] = marked;
    }

    private void TryClaimTreasure(Entity entity, GridPosition position)
    {
        if (!position.IsValid() || !_treasureMarks[position.Dim1]) return;
        _treasureMarks[position.Dim1] = false;
        if (IdRegistry<StatusConfig>.TryGet("Strength", out var strength)) ApplyStatus(entity, strength, 5);
        if (IdRegistry<StatusConfig>.TryGet("Defense", out var defense)) ApplyStatus(entity, defense, 5);
    }

    public bool IsUnmovable(Entity entity)
    {
        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        foreach (var ability in abilities.List)
            if (ability.Config.Unmovable) return true;
        return false;
    }

    internal bool IgnoresFrost(Entity entity)
    {
        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        foreach (var ability in abilities.List)
            if (ability.Config.IgnoresFrost) return true;
        return false;
    }

    private static bool IgnoresTerrain(Entity entity, TerrainType terrain)
    {
        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        foreach (var ability in abilities.List)
            if (ability.Config.IgnoresTerrain || ability.Config.ImmuneTerrain == terrain) return true;
        return false;
    }

    private static bool PreventsRoot(Entity entity)
    {
        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        foreach (var ability in abilities.List)
            if (ability.Config.PreventRoot) return true;
        return false;
    }

    private static bool PreventsNegativeSpeed(Entity entity)
    {
        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        foreach (var ability in abilities.List)
            if (ability.Config.PreventNegativeSpeed) return true;
        return false;
    }

    private void ApplyTerrainAt(GridPosition position, bool flying = false)
    {
        var terrain = _terrain[position.Dim1];
        if (!IdRegistry<TerrainConfig>.TryGet(terrain.ToString(), out var config) || config.AppliesOnLeave || config.AppliesOnTurnEnd) return;
        if (flying && config.Grounded) return;
        ApplyTerrainEffects(config, position, terrain);
    }

    private void ApplyLeftTerrain(TerrainType left, GridPosition position, bool flying = false)
    {
        if (!IdRegistry<TerrainConfig>.TryGet(left.ToString(), out var config) || !config.AppliesOnLeave) return;
        if (flying && config.Grounded) return;
        ApplyTerrainEffects(config, position, left);
    }

    private void ApplyTurnEndTerrain(int player)
    {
        var entities = new List<Entity>(ResolutionOrder.Entities);
        foreach (var entity in entities)
        {
            if (!IsOnBoard(entity)) continue;
            if (!IsOwnedBy(entity, player)) continue;
            var terrain = _terrain[entity.Position.Dim1];
            if (!IdRegistry<TerrainConfig>.TryGet(terrain.ToString(), out var config) || !config.AppliesOnTurnEnd) continue;
            ApplyTerrainEffects(config, entity.Position, terrain);
        }
    }

    private void ApplyTerrainEffects(TerrainConfig config, GridPosition position, TerrainType terrain)
    {
        var entity = GetEntity(position);
        if (entity == null || IgnoresTerrain(entity, terrain)) return;
        var steps = new GridSteps();
        steps.Add(new GridStep(position, GridDirection.All, 0));
        EffectResolver.Run(new EffectContext(new GridSource(this, position, entity), null), steps, config.Effects);
    }

    private void TickTerrain()
    {
        var changed = false;
        for (var i = 0; i < _terrain.Length; i++)
        {
            if (_terrainTurns[i] <= 0) continue;
            if (--_terrainTurns[i] == 0)
            {
                _terrain[i] = TerrainType.Plain;
                changed = true;
            }
        }
        if (changed) RefreshAuras();
    }

    private void TickCooldowns(int player)
    {
        for (var i = 0; i < _entities.Length; i++)
        {
            var entity = _entities[i];
            if (!IsOwnedBy(entity, player)) continue;
            if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            foreach (var ability in abilities.List) ability.TurnUpdate();
        }
    }
    
    private void SeedStartingEntities()
    {
        if (Definition.EntityStartPositions == null) return;
        foreach (var spec in Definition.EntityStartPositions)
        {
            if (!IdRegistry<EntityConfig>.TryGet(spec.EntityId, out var entityConfig)) continue;
            foreach (var position in Definition.ResolvePositions(spec))
            {
                if (!IsTraversable(position)) continue;
                SetEntityPosition(position, Definition.CreateEntity(entityConfig, Definition.GetSpawnPlayer(position)));
            }
        }
    }
    
    internal void SpawnTeams(bool spawnPlaced = false)
    {
        if (Definition.RosterMode)
        {
            for (var player = 1; player <= Definition.PlayerCount; player++)
            {
                _rosters[player].Clear();
                var team = _loadedTeams[player];
                if (team == null) continue;
                foreach (var placement in team.UnitStartPositions)
                {
                    if (!IdRegistry<EntityConfig>.TryGet(placement.UnitId, out var config)) continue;
                    _rosters[player].Add(placement.UnitId);
                    if (!spawnPlaced) continue;
                    var pos = new GridPosition(this, placement.Position);
                    if (pos.IsValid()) SetEntityPosition(pos, Definition.CreateEntity(config, player));
                }
            }
            ActionPoints = StartingActionPoints(ActivePlayer);
            foreach (var entity in ResolutionOrder.Entities) Triggers.Emit(new TriggerEvent(GameEvent.GameStart, entity));
            Triggers.Resolve();
            return;
        }

        var maxUnits = 0;
        for (var player = 1; player <= Definition.PlayerCount; player++)
        {
            var team = _loadedTeams[player];
            if (team != null && team.UnitStartPositions.Count > maxUnits) maxUnits =
                team.UnitStartPositions.Count;
        }

        for (var unit = 0; unit < maxUnits; unit++)
        for (var player = Definition.PlayerCount; player >= 1; player--)
        {
            var team = _loadedTeams[player];
            if (team == null || unit >= team.UnitStartPositions.Count) continue;

            var placement = team.UnitStartPositions[unit];
            if (!IdRegistry<EntityConfig>.TryGet(placement.UnitId, out var config)) continue;
            SetEntityPosition(new GridPosition(this, placement.Position), Definition.CreateEntity(config, player));
        }
        foreach (var entity in ResolutionOrder.Entities) Triggers.Emit(new TriggerEvent(GameEvent.GameStart, entity));
        Triggers.Resolve();
    }
    
    internal void LoadPlayerTeam(int player, TeamData teamData)
    {
        if (player < 1 || player > Definition.PlayerCount) return;
        if (!ValidatePlayerTeam(player, teamData)) return;
        _loadedTeams[player] = teamData;
    }


    private bool ValidatePlayerTeam(int player, TeamData teamData)
    {
        if (teamData == null || teamData.MapId != Definition.Id) return false;
        if (Definition.RosterMode)
        {
            var totalCost = 0;
            foreach (var unit in teamData.UnitStartPositions)
            {
                if (!IdRegistry<EntityConfig>.TryGet(unit.UnitId, out var config)) return false;
                if (config.Cost <= 0) return false;
                totalCost += config.Cost;
            }
            return totalCost <= Definition.MaxTeamCost;
        }
        foreach (var unit in teamData.UnitStartPositions)
        {
            var gridPosition = new GridPosition(this, unit.Position);
            if (!gridPosition.IsValid()
                || Definition.GetSpawnPlayer(gridPosition) != player
                || _entities[gridPosition.Dim1] != null
                || !IdRegistry<EntityConfig>.TryGet(unit.UnitId, out _)) return false;
        }
        return true;
    }
    
    public Entity GetEntity(int position)
    {
        return position >= 0 && position < _entities.Length ? _entities[position] : null;
    }
    
    public Entity GetEntity(GridPosition position)
    {
        return position.IsValid() ? _entities[position.Dim1] : null;
    }

    public bool IsOnBoard(Entity entity)
    {
        return entity != null && GetEntity(entity.Position) == entity;
    }

    public bool IsOwnedBy(Entity entity, int player)
    {
        return entity != null
            && entity.TryGetComponent<ControlComponent>(out var control)
            && control.PlayerController == player;
    }

    public Entity GetEntityByUid(int uid)
    {
        foreach (var entity in _entities)
            if (entity != null && entity.Uid == uid) return entity;
        return null;
    }

    public bool TryGetEntity(GridPosition position, out Entity entity)
    {
        if (!position.IsValid() || _entities[position.Dim1] == null)
        {
            entity = null;
            return false;
        }
        entity = _entities[position.Dim1];
        return true;
    }

    public bool TryGetTerrain(GridPosition position, out TerrainType terrainType)
    {
        if (!position.IsValid())
        {
            terrainType = TerrainType.Plain;
            return false;
        }
        terrainType = _terrain[position.Dim1];
        return true;
    }

    internal void SetTerrain(GridPosition position, TerrainType terrain, int turns)
    {
        if (!position.IsValid()) return;
        var existing = _terrain[position.Dim1];
        var existingTurns = _terrainTurns[position.Dim1];
        var nextTurns = ResolveTerrain(existing, existingTurns, terrain, turns, Definition.PlayerCount, out var next);
        var hasConfig = IdRegistry<TerrainConfig>.TryGet(next.ToString(), out var config);
        if (hasConfig && config.EmptyOnly && _entities[position.Dim1] != null) return;
        var spreadThorns = MatchesPair(existing, terrain, TerrainType.Thorns, TerrainType.Burning);
        _terrain[position.Dim1] = next;
        _terrainTurns[position.Dim1] = nextTurns;
        var affected = new List<GridPosition> { position };
        if (spreadThorns)
        {
            SpreadBurningThorns(position, nextTurns, affected);
        }
        RefreshAuras();
        if (hasConfig && config.AppliesOnPlace)
        {
            foreach (var pos in affected) ApplyTerrainAt(pos);
        }
    }

    private void SpreadBurningThorns(GridPosition start, int turns, List<GridPosition> affected)
    {
        var queue = new Queue<GridPosition>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var (dx, dy) in GridUtil.OrthogonalOffsets)
            {
                var next = new GridPosition(this, (current.Dim2.x + dx, current.Dim2.y + dy));
                if (!next.IsValid() || _terrain[next.Dim1] != TerrainType.Thorns) continue;
                _terrain[next.Dim1] = TerrainType.Burning;
                _terrainTurns[next.Dim1] = turns;
                affected.Add(next);
                queue.Enqueue(next);
            }
        }
    }

    private static int ResolveTerrain(TerrainType existing, int existingTurns, TerrainType incoming, int incomingTurns, int roundTurns, out TerrainType result)
    {
        if (incoming == TerrainType.Plain)
        {
            result = TerrainType.Plain;
            return 0;
        }
        if (existing == TerrainType.Plain)
        {
            result = incoming;
            return incomingTurns;
        }
        if (existing == incoming)
        {
            result = incoming;
            return System.Math.Max(existingTurns, incomingTurns);
        }
        if (MatchesPair(existing, incoming, TerrainType.Wet, TerrainType.Burning))
        {
            result = TerrainType.Plain;
            return 0;
        }
        if (MatchesPair(existing, incoming, TerrainType.Thorns, TerrainType.Burning))
        {
            result = TerrainType.Burning;
            return incoming == TerrainType.Burning ? incomingTurns : existingTurns;
        }
        if (MatchesPair(existing, incoming, TerrainType.Freezing, TerrainType.Burning))
        {
            result = TerrainType.Wet;
            return incomingTurns;
        }
        if (MatchesPair(existing, incoming, TerrainType.Freezing, TerrainType.Wet))
        {
            result = TerrainType.Freezing;
            var baseTurns = existing == TerrainType.Freezing ? existingTurns : incomingTurns;
            return baseTurns > 0 ? baseTurns + roundTurns : 0;
        }
        if (MatchesPair(existing, incoming, TerrainType.Thorns, TerrainType.Wet))
        {
            result = TerrainType.Thorns;
            var baseTurns = existing == TerrainType.Thorns ? existingTurns : incomingTurns;
            return baseTurns > 0 ? baseTurns + roundTurns : 0;
        }
        if (MatchesPair(existing, incoming, TerrainType.Thorns, TerrainType.Freezing))
        {
            result = TerrainType.Freezing;
            return existing == TerrainType.Freezing ? existingTurns : incomingTurns;
        }
        result = incoming;
        return incomingTurns;
    }

    private static bool MatchesPair(TerrainType a, TerrainType b, TerrainType first, TerrainType second)
    {
        return (a == first && b == second) || (a == second && b == first);
    }

    public int GetTerrainTurns(GridPosition position) => position.IsValid() ? _terrainTurns[position.Dim1] : 0;
    
    public HashSet<GridPosition> GetControllableEntityPositions() => GetControllableEntityPositions(ActivePlayer);

    public HashSet<GridPosition> GetControllableEntityPositions(int player) => CollectPositions(p => IsControllable(p, player));

    public HashSet<GridPosition> GetAvailableEntityPositions() => GetAvailableEntityPositions(ActivePlayer);

    public HashSet<GridPosition> GetAvailableEntityPositions(int player) => CollectPositions(p => IsAvailable(p, player));

    private HashSet<GridPosition> CollectPositions(Func<GridPosition, bool> predicate)
    {
        var positions = new HashSet<GridPosition>();
        for (var i = 0; i < _entities.Length; i++)
        {
            var gridPosition = new GridPosition(this, i);
            if (gridPosition.IsValid() && predicate(gridPosition)) positions.Add(gridPosition);
        }
        return positions;
    }
    
    public HashSet<GridPosition> GetOccupiedEntityPositions()
    {
        var positions = new HashSet<GridPosition>();
        for (var i = 0; i < _entities.Length; i++) if (_entities[i] != null) positions.Add(new GridPosition(this, i));
        return positions;
    }

    public bool IsControllable(GridPosition position, int player)
    {
        if (!position.IsValid()) return false;
        return IsOwnedBy(_entities[position.Dim1], player);
    }

    public bool IsAvailable(GridPosition position, int player)
        => CanPlayerAct(player) && IsControllable(position, player) && HasCastableAbility(_entities[position.Dim1], player);

    public bool CanCastAt(GridPosition position, Ability ability, int player)
        => CanPlayerAct(player) && IsControllable(position, player) && CanCast(_entities[position.Dim1], ability, player);

    public bool CanCast(Entity entity, Ability ability, int player)
    {
        if (Definition.RosterMode && ActionPoints < 1) return false;
        if (_acted.Contains(entity.Uid)) return false;
        if (_moveOnly.Contains(entity.Uid) && !ability.HasMoveEffect) return false;
        var locked = ability.HasMoveEffect
            ? StatusComponent.IsMoveLocked(entity)
            : StatusComponent.IsActLocked(entity);
        if (locked) return false;
        if (!ability.IsCastable || ability.Locked || ability.Cooldown != 0) return false;
        return ability.HasTarget(new GridSource(this, entity.Position, entity));
    }

    public bool HasCastableAbility(Entity entity, int player)
    {
        if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        foreach (var ability in abilities.List)
            if (CanCast(entity, ability, player)) return true;
        return false;
    }
    
    public HashSet<int> GetOccupiedTilesPositionSet()
    {
        HashSet<int> indices = new();
        for (var i = 0; i < Definition.Size; i++)
        {
            if (_entities[i] != null) indices.Add(i);
        }
        return indices;
    }
    
    internal bool SetEntityPosition(GridPosition position, Entity entity)
    {
        if (entity == null || !IsTraversable(position)) return false;
        entity.Uid = ++_nextUid;
        _entities[position.Dim1] = entity;
        entity.SetPosition(position);
        ResolutionOrder.Add(entity);
        RefreshAuras();
        TryClaimTreasure(entity, position);
        if (GetEntity(position) == entity) ApplyTerrainAt(position);
        if (GetEntity(position) == entity) CheckPlayerCapture(entity, position);
        return true;
    }
    
    internal void ClearMoves()
    {
        _moves.Clear();
        _hitDirections.Clear();
    }

    internal void RecordHit(int uid, GridDirection? direction) => _hitDirections[uid] = direction;

    internal bool ChangeEntityPosition(GridPosition startPosition, GridPosition targetPosition, bool teleport = false, bool flying = false,
                                       IReadOnlyList<GridPosition> passedThrough = null, bool forced = false, GridPosition? forceSource = null)
    {
        if (!TryGetEntity(startPosition, out var entity) || !IsTraversable(targetPosition)) return false;
        var left = _terrain[startPosition.Dim1];
        _entities[targetPosition.Dim1] = entity;
        _entities[startPosition.Dim1] = null;
        entity.SetPosition(targetPosition);
        var from = startPosition;
        if (passedThrough != null)
        {
            foreach (var passed in passedThrough)
            {
                _moves.Add(new EntityMove(entity.Uid, from, passed, forced: forced, source: forceSource, flying: flying, passing: !flying));
                from = passed;
            }
        }
        _moves.Add(new EntityMove(entity.Uid, from, targetPosition, teleport, forced, forceSource, flying: flying));
        RefreshAuras();
        TryClaimTreasure(entity, targetPosition);
        if (GetEntity(targetPosition) == entity) ApplyLeftTerrain(left, targetPosition, flying);
        if (GetEntity(targetPosition) == entity) ApplyTerrainAt(targetPosition, flying);
        if (GetEntity(targetPosition) == entity) CheckPlayerCapture(entity, targetPosition);
        if (!forced) Triggers.Emit(new TriggerEvent(GameEvent.TileLeft, entity, position: startPosition));
        return true;
    }

    internal bool SwapEntities(GridPosition firstPosition, GridPosition secondPosition)
    {
        if (firstPosition.Equals(secondPosition)) return false;
        if (!TryGetEntity(firstPosition, out var first) || !TryGetEntity(secondPosition, out var second)) return false;
        _entities[firstPosition.Dim1] = second;
        _entities[secondPosition.Dim1] = first;
        first.SetPosition(secondPosition);
        second.SetPosition(firstPosition);
        _moves.Add(new EntityMove(first.Uid, firstPosition, secondPosition, teleport: true, forced: true, source: firstPosition));
        _moves.Add(new EntityMove(second.Uid, secondPosition, firstPosition, teleport: true, forced: true, source: firstPosition));
        RefreshAuras();
        return true;
    }

    internal void ChangeEntityControl(Entity target, int player, int side)
    {
        if (target == null || !target.TryGetComponent<ControlComponent>(out var control)) return;
        control.PlayerController = player;
        control.Side = side;
        MarkActed(target, false);
        RefreshAuras();
    }
    
    internal void ApplyStatus(Entity holder, StatusConfig config, int amount, int param = 0)
    {
        if (!holder.TryGetComponent<StatusComponent>(out var statuses)) return;
        if (config.Id == "Root" && amount > 0 && PreventsRoot(holder)) return;
        if (config.Id == "Speed" && amount < 0 && PreventsNegativeSpeed(holder))
        {
            var currentBase = statuses.Find(config)?.Base ?? 0;
            if (currentBase <= 0) return;
            if (currentBase + amount < 0) amount = -currentBase;
        }
        if (config.OnePerSource && amount > 0)
            foreach (var other in _entities)
            {
                if (other == null || other == holder || !other.TryGetComponent<StatusComponent>(out var otherStatuses)) continue;
                var existing = otherStatuses.Find(config);
                if (existing != null && existing.Param == param) otherStatuses.Remove(existing);
            }
        var expired = statuses.Apply(config, amount, param);
        RefreshAuras();
        if (!expired || config.OnExpire.Count == 0 || !IsOnBoard(holder)) return;
        var steps = new GridSteps();
        steps.Add(new GridStep(holder.Position, GridDirection.All, 0));
        EffectResolver.Run(new EffectContext(new GridSource(this, holder.Position, holder), null), steps, config.OnExpire);
    }

    internal void Kill(Entity target, Entity killer, int distance, DamageRoll hit = null)
    {
        RemoveEntity(target.Position);
        Triggers.Emit(new TriggerEvent(GameEvent.Died, target, killer, distance, hit));
    }

    internal bool RemoveEntity(GridPosition position)
    {
        if (!position.IsValid()) return false;
        var entity = _entities[position.Dim1];
        if (entity == null) return false;
        _entities[position.Dim1] = null;
        ResolutionOrder.Remove(entity);
        ClearSourceStatuses(entity.Uid);
        RefreshAuras();
        return true;
    }

    internal void RefreshAuras()
    {
        foreach (var entity in ResolutionOrder.Entities)
            if (entity.TryGetComponent<StatusComponent>(out var statuses)) statuses.ClearAuras();

        foreach (var source in ResolutionOrder.Entities)
        {
            if (source.TryGetComponent<AbilityComponent>(out var abilities))
            {
                foreach (var ability in abilities.List)
                {
                    if (ability.Config.Auras.Count == 0) continue;
                    foreach (var aura in ability.Config.Auras) ApplyAura(source, ability.Id, aura);
                }
            }
            if (source.TryGetComponent<StatusComponent>(out var statuses))
            {
                foreach (var status in statuses.Statuses)
                {
                    if (status.Config.Auras.Count == 0) continue;
                    foreach (var aura in status.Config.Auras) ApplyAura(source, status.Id, aura);
                }
            }
        }

        foreach (var entity in ResolutionOrder.Entities)
            if (entity.TryGetComponent<StatusComponent>(out var statuses)) statuses.PruneEmpty();
    }

    private void ApplyAura(Entity source, string sourceId, StatusAura aura)
    {
        if (!IdRegistry<StatusConfig>.TryGet(aura.Status, out var statusConfig)) return;
        var ctx = new EffectContext(new GridSource(this, source.Position, source), null);
        if (!aura.When.Eval(ctx)) return;
        var amount = aura.Amount.Eval(ctx);
        if (amount == 0) return;
        if (aura.EffectTarget == null && aura.Area == null)
        {
            if (statusConfig.Id == "Speed" && amount < 0 && PreventsNegativeSpeed(source)) return;
            if (source.TryGetComponent<StatusComponent>(out var sourceStatuses))
                sourceStatuses.AddAura(statusConfig, sourceId, amount);
            return;
        }
        var auraOrigin = new GridSource(this, source.Position, source);
        var steps = aura.EffectTarget != null
            ? aura.EffectTarget.Resolve(auraOrigin)
            : aura.Area.GetGridSteps(auraOrigin);
        foreach (var pos in steps.GetPositions())
        {
            var target = GetEntity(pos);
            if (target == null || (aura.Relation & Occupants.Of(source, target)) == 0) continue;
            if (statusConfig.Id == "Speed" && amount < 0 && PreventsNegativeSpeed(target)) continue;
            if (target.TryGetComponent<StatusComponent>(out var targetStatuses))
                targetStatuses.AddAura(statusConfig, sourceId, amount);
        }
    }

    private void ClearSourceStatuses(int sourceUid)
    {
        foreach (var other in _entities)
        {
            if (other == null || !other.TryGetComponent<StatusComponent>(out var statuses)) continue;
            for (var i = statuses.Statuses.Count - 1; i >= 0; i--)
            {
                var status = statuses.Statuses[i];
                if (status.Config.RemoveOnSourceDeath && status.Config.Param == StatusParam.SourceUid && status.Param == sourceUid)
                    statuses.Remove(status);
            }
        }
    }

    // TODO: Terrain check
    public bool IsTraversable(GridPosition position)
    {
        return position.IsValid() && _entities[position.Dim1] == null;
    }

    public ulong ComputeHash()
    {
        var hash = StateHasher.Create();
        hash.Add(Turn);
        hash.Add(ActivePlayer);
        hash.Add(ActionPoints);
        hash.Add((int)Outcome);
        hash.Add(Winner);
        hash.Add(_consecutivePasses);
        hash.Add(_acted.Count);
        foreach (var uid in _acted) hash.Add(uid);
        hash.Add(_moveOnly.Count);
        foreach (var uid in _moveOnly) hash.Add(uid);
        hash.Add(_usedAbilityThisTurn.Count);
        foreach (var uid in _usedAbilityThisTurn) hash.Add(uid);
        hash.Add(_turnUsedAbility);
        hash.Add(_nextUid);
        for (var player = 1; player <= Definition.PlayerCount; player++)
        {
            hash.Add(_timeMs[player]);
            hash.Add(_captureHolds[player]);
            hash.Add(_eliminated[player]);
            hash.Add(_rosters[player].Count);
            foreach (var unitId in _rosters[player]) hash.Add(unitId);
        }
        foreach (var entity in _entities) AddEntity(ref hash, entity);
        for (var i = 0; i < _terrain.Length; i++)
        {
            hash.Add((int)_terrain[i]);
            hash.Add(_terrainTurns[i]);
            hash.Add(_treasureMarks[i]);
        }
        hash.Add(ResolutionOrder.Entities.Count);
        foreach (var entity in ResolutionOrder.Entities) hash.Add(entity.Position.Dim1);
        return hash.Value;
    }

    private static void AddEntity(ref StateHasher hash, Entity entity)
    {
        hash.Add(entity != null);
        if (entity == null) return;
        hash.Add(entity.Id);
        hash.Add(entity.Uid);
        hash.Add(entity.Position.Dim1);
        hash.Add((int)entity.Facing);

        var hasHealth = entity.TryGetComponent<HealthComponent>(out var health);
        hash.Add(hasHealth);
        if (hasHealth)
        {
            hash.Add(health.Starting);
            hash.Add(health.Current);
        }

        var hasControl = entity.TryGetComponent<ControlComponent>(out var control);
        hash.Add(hasControl);
        if (hasControl)
        {
            hash.Add(control.PlayerController);
            hash.Add(control.Side);
        }

        var hasStatuses = entity.TryGetComponent<StatusComponent>(out var statuses);
        hash.Add(hasStatuses);
        if (hasStatuses)
        {
            hash.Add(statuses.Statuses.Count);
            foreach (var status in statuses.Statuses)
            {
                hash.Add(status.Id);
                hash.Add(status.Base);
                hash.Add(status.Count);
                hash.Add(status.Param);
                hash.Add(status.Auras.Count);
                foreach (var (src, delta) in status.Auras)
                {
                    hash.Add(src ?? "");
                    hash.Add(delta);
                }
            }
        }

        var hasAbilities = entity.TryGetComponent<AbilityComponent>(out var abilities);
        hash.Add(hasAbilities);
        if (!hasAbilities) return;
        hash.Add(abilities.List.Count);
        foreach (var ability in abilities.List)
        {
            hash.Add(ability.Id);
            hash.Add(ability.Count);
            hash.Add(ability.Cooldown);
            hash.Add(ability.Delay);
            hash.Add(ability.WindupRemaining);
            hash.Add(ability.Locked);
        }
    }

    public string PrintGrid()
    {
        var grid = "";

        grid += "START POSITIONS\n";
        foreach (var kvp in Definition.SpawnPlayers)
            grid += "(" + kvp.Key + "-" + kvp.Value + ") ";
        grid += "\n";

        grid += "ENTITIES\n";
        for (var i = 0; i < Definition.Size; i++)
            if (_entities[i] != null)
                grid += "(" + i + " " + _entities[i].Id + ") ";
        grid += "\n";

        return grid;
    }
}
