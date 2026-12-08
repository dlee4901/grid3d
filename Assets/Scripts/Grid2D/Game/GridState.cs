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
    public GameOutcome Outcome { get; private set; } = GameOutcome.InProgress;
    public int Winner { get; private set; }
    public bool IsGameOver => Outcome != GameOutcome.InProgress;
    public bool CanPlayerAct(int player) => !IsGameOver && ActivePlayer == player;
    public bool HasActed(Entity entity) => _acted.Contains(entity.Uid);

    public int X => Definition.X;
    public int Y => Definition.Y;
    public int Size => Definition.Size;
    public ResolutionOrder ResolutionOrder { get; } = new();
    internal TriggerSystem Triggers { get; }
    
    private readonly Entity[] _entities;
    private readonly TerrainType[] _terrain;
    private readonly int[] _terrainTurns;
    private readonly int[] _timeMs;
    private readonly int[] _captureHolds;
    private readonly bool[] _eliminated;
    private int _consecutivePasses;
    private readonly List<int> _acted = new();
    private bool _turnUsedAbility;
    private int _nextUid;
    
    private readonly TeamData[] _loadedTeams;
    private readonly List<EntityMove> _moves = new();

    public IReadOnlyList<EntityMove> Moves => _moves;
    
    private int PlayerSlots => Definition.PlayerCount + 1;
    
    public GridState(GridDefinition definition, int startingTimeMs = DefaultStartingTimeMs)
    {
        Definition = definition;
        StartingTimeMs = startingTimeMs;
        Triggers = new TriggerSystem(this);
        _entities = new Entity[definition.Size];
        _terrain = (TerrainType[])definition.TerrainMap.Clone();
        _terrainTurns = (int[])definition.TerrainTurns.Clone();
        _loadedTeams = new TeamData[PlayerSlots];
        _captureHolds = new int[PlayerSlots];
        _eliminated = new bool[PlayerSlots];
        
        _timeMs = new int[PlayerSlots];
        for (var p = 1; p <= Definition.PlayerCount; p++) _timeMs[p] = startingTimeMs;
        SeedStartingEntities();
    }
    
    internal void MarkActed(Entity entity, bool opener)
    {
        var first = !_turnUsedAbility;
        _turnUsedAbility = true;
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
        while (!IsGameOver && GetAvailableEntityPositions().Count == 0)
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
            if (entity == null) continue;
            if (!entity.TryGetComponent<ControlComponent>(out var control) || control.PlayerController != player) continue;
            RemoveEntity(entity.Position);
        }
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

    internal void CheckEliminations()
    {
        if (IsGameOver) return;
        for (var player = 1; player <= Definition.PlayerCount; player++)
            if (!_eliminated[player] && !HasUnits(player)) _eliminated[player] = true;
        CheckVictory();
    }

    private bool HasUnits(int player)
    {
        foreach (var entity in _entities)
            if (entity != null && entity.TryGetComponent<ControlComponent>(out var control) && control.PlayerController == player) return true;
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
        foreach (var entity in ResolutionOrder.Entities)
            if (entity.TryGetComponent<ControlComponent>(out var control) && control.PlayerController == ActivePlayer)
                Triggers.Emit(new TriggerEvent(GameEvent.TurnEnd, entity));
        Triggers.Resolve();
        TickTerrain();
        CheckEliminations();
        if (IsGameOver) return;
        PromoteCaptureZoneUnits(ActivePlayer);
        BeginTurn(NextPlayer(ActivePlayer));
    }

    private void PromoteCaptureZoneUnits(int player)
    {
        var entities = new List<Entity>(ResolutionOrder.Entities);
        foreach (var entity in entities)
        {
            if (!Definition.IsCaptureZone(entity.Position)) continue;
            if (!entity.TryGetComponent<ControlComponent>(out var control) || control.PlayerController != player) continue;
            ResolutionOrder.MoveToFront(entity);
        }
    }

    private void BeginTurn(int player)
    {
        ActivePlayer = player;
        Turn++;
        _acted.Clear();
        _turnUsedAbility = false;
        TickCapture();
    }

    public int GetCaptureHold(int player) => player < 1 || player > Definition.PlayerCount ? 0 : _captureHolds[player];

    private void TickCapture()
    {
        _captureHolds[ActivePlayer] = HoldsCaptureZone(ActivePlayer) ? _captureHolds[ActivePlayer] + 1 : 0;
        if (_captureHolds[ActivePlayer] < Definition.CaptureTurns) return;
        Outcome = GameOutcome.Victory;
        Winner = Definition.SideOf(ActivePlayer);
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

    private void ApplyTerrainAt(GridPosition position, bool flying = false)
    {
        if (!IdRegistry<TerrainConfig>.TryGet(_terrain[position.Dim1].ToString(), out var config) || config.AppliesOnLeave) return;
        if (flying && config.Grounded) return;
        ApplyTerrainEffects(config, position);
    }

    private void ApplyLeftTerrain(TerrainType left, GridPosition position, bool flying = false)
    {
        if (!IdRegistry<TerrainConfig>.TryGet(left.ToString(), out var config) || !config.AppliesOnLeave) return;
        if (flying && config.Grounded) return;
        ApplyTerrainEffects(config, position);
    }

    private void ApplyTerrainEffects(TerrainConfig config, GridPosition position)
    {
        var entity = GetEntity(position);
        if (entity == null) return;
        var steps = new GridSteps();
        steps.Add(new GridStep(position, GridDirection.All, 0));
        EffectResolver.Run(new EffectContext(new GridSource(this, position, entity), null), steps, config.Effects);
    }

    private void TickTerrain()
    {
        for (var i = 0; i < _terrain.Length; i++)
        {
            if (_terrainTurns[i] <= 0) continue;
            if (--_terrainTurns[i] == 0) _terrain[i] = TerrainType.Plain;
        }
    }

    private void TickCooldowns(int player)
    {
        for (var i = 0; i < _entities.Length; i++)
        {
            var entity = _entities[i];
            if (entity == null) continue;
            if (!entity.TryGetComponent<ControlComponent>(out var control) 
                || control.PlayerController != player) continue;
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
    
    internal void SpawnTeams()
    {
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
        var hasConfig = IdRegistry<TerrainConfig>.TryGet(terrain.ToString(), out var config);
        if (hasConfig && config.EmptyOnly && _entities[position.Dim1] != null) return;
        var refresh = _terrain[position.Dim1] == terrain;
        _terrain[position.Dim1] = terrain;
        _terrainTurns[position.Dim1] = terrain == TerrainType.Plain ? 0
            : refresh ? System.Math.Max(_terrainTurns[position.Dim1], turns) : turns;
        if (hasConfig && config.AppliesOnPlace) ApplyTerrainAt(position);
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
        var entity = _entities[position.Dim1];
        if (entity == null) return false;
        if (!entity.TryGetComponent<ControlComponent>(out var control)) return false;
        return control.PlayerController == player;
    }

    public bool IsAvailable(GridPosition position, int player)
        => CanPlayerAct(player) && IsControllable(position, player) && HasCastableAbility(_entities[position.Dim1], player);

    public bool CanCastAt(GridPosition position, Ability ability, int player)
        => CanPlayerAct(player) && IsControllable(position, player) && CanCast(_entities[position.Dim1], ability, player);

    public bool CanCast(Entity entity, Ability ability, int player)
        => !_acted.Contains(entity.Uid)
           && !HasLockingStatus(entity, ability)
           && ability.IsCastable && !ability.Locked && ability.Cooldown == 0
           && ability.HasTarget(new GridSource(this, entity.Position, entity));

    private static bool HasLockingStatus(Entity entity, Ability ability)
    {
        if (!entity.TryGetComponent<StatusComponent>(out var statuses)) return false;
        var moves = ability.HasMoveEffect;
        foreach (var status in statuses.Statuses)
        {
            if (status.Config.PreventsAct) return true;
            if (moves && status.Config.PreventsMove) return true;
        }
        return false;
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
        ApplyTerrainAt(position);
        return true;
    }
    
    internal void ClearMoves() => _moves.Clear();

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
                _moves.Add(new EntityMove(entity.Uid, from, passed, forced: forced, source: forceSource));
                from = passed;
            }
        }
        _moves.Add(new EntityMove(entity.Uid, from, targetPosition, teleport, forced, forceSource));
        RefreshAuras();
        ApplyLeftTerrain(left, targetPosition, flying);
        if (GetEntity(targetPosition) == entity) ApplyTerrainAt(targetPosition, flying);
        if (!forced) Triggers.Emit(new TriggerEvent(GameEvent.TileLeft, entity, position: startPosition));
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
        if (config.OnePerSource && amount > 0)
            foreach (var other in _entities)
            {
                if (other == null || other == holder || !other.TryGetComponent<StatusComponent>(out var otherStatuses)) continue;
                var existing = otherStatuses.Find(config);
                if (existing != null && existing.Param == param) otherStatuses.Remove(existing);
            }
        if (!statuses.Apply(config, amount, param) || config.OnExpire.Count == 0 || GetEntity(holder.Position) != holder) return;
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

    private void RefreshAuras()
    {
        foreach (var entity in ResolutionOrder.Entities)
            if (entity.TryGetComponent<StatusComponent>(out var statuses)) statuses.ClearAuras();

        foreach (var source in ResolutionOrder.Entities)
        {
            if (!source.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            foreach (var ability in abilities.List)
            {
                if (ability.Config.Auras.Count == 0) continue;
                foreach (var aura in ability.Config.Auras)
                {
                    if (aura.Area == null || !IdRegistry<StatusConfig>.TryGet(aura.Status, out var statusConfig)) continue;
                    var steps = aura.Area.GetGridSteps(new GridSource(this, source.Position, source));
                    foreach (var pos in steps.GetPositions())
                    {
                        var target = GetEntity(pos);
                        if (target == null || (aura.Relation & Occupants.Of(source, target)) == 0) continue;
                        if (target.TryGetComponent<StatusComponent>(out var targetStatuses))
                            targetStatuses.AddAura(statusConfig, ability.Id, aura.Amount);
                    }
                }
            }
        }

        foreach (var entity in ResolutionOrder.Entities)
            if (entity.TryGetComponent<StatusComponent>(out var statuses)) statuses.PruneEmpty();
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
        hash.Add((int)Outcome);
        hash.Add(Winner);
        hash.Add(_consecutivePasses);
        hash.Add(_acted.Count);
        foreach (var uid in _acted) hash.Add(uid);
        hash.Add(_turnUsedAbility);
        hash.Add(_nextUid);
        for (var player = 1; player <= Definition.PlayerCount; player++)
        {
            hash.Add(_timeMs[player]);
            hash.Add(_captureHolds[player]);
            hash.Add(_eliminated[player]);
        }
        foreach (var entity in _entities) AddEntity(ref hash, entity);
        for (var i = 0; i < _terrain.Length; i++)
        {
            hash.Add((int)_terrain[i]);
            hash.Add(_terrainTurns[i]);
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
