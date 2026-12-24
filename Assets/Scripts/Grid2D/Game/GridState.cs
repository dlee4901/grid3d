using System;
using System.Collections.Generic;

public enum GameOutcome { InProgress, Draw, Victory }

public sealed partial class GridState
{
    public const int DefaultStartingTimeMs = 90_000;
    public GridDefinition Definition { get; }
    public int StartingTimeMs { get; }
    public int Turn { get; private set; } = 1;
    public int ActivePlayer { get; private set; } = 1;
    public int SummonsRemaining { get; private set; }
    public int MovesRemaining { get; private set; }
    public GameOutcome Outcome { get; private set; } = GameOutcome.InProgress;
    public int Winner { get; private set; }
    public bool IsGameOver => Outcome != GameOutcome.InProgress;
    public bool HasPendingDraw => _pendingDraws.Count > 0;
    public PendingDraw? NextPendingDraw => _pendingDraws.Count > 0 ? _pendingDraws[0] : null;
    public IReadOnlyList<PendingDraw> PendingDraws => _pendingDraws;
    public bool IsMulliganPhase => Definition.CardManaMode && !IsGameOver && !HasPendingDraw && HasPendingMulligan();
    public bool CanPlayerAct(int player) => !IsGameOver && !HasPendingDraw && !IsMulliganPhase && ActivePlayer == player;
    public bool HasActed(Entity entity) => _acted.Contains(entity.Uid);
    public bool UsedAbilityThisTurn(Entity entity) => _usedAbilityThisTurn.Contains(entity.Uid);
    public int X => Definition.X;
    public int Y => Definition.Y;
    public int Size => Definition.Size;
    public ResolutionOrder ResolutionOrder { get; } = new();
    internal TriggerSystem Triggers { get; }
    private readonly Entity[] _entities;
    private readonly TerrainType[] _terrain;
    private readonly bool[] _treasureMarks;
    private readonly int[] _timeMs;
    private readonly int[] _capturePoints;
    private readonly int[] _captureOwners;
    private readonly bool[] _eliminated;
    private int _consecutivePasses;
    private readonly List<int> _acted = new();
    private readonly List<int> _moveOnly = new();
    private readonly List<int> _usedAbilityThisTurn = new();
    private readonly List<int> _summonedThisTurn = new();
    private readonly List<(int EntityUid, string AbilityId)> _resolvedDelayAbilities = new();
    private bool _turnUsedAbility;
    private int _nextUid;
    private readonly TeamData[] _loadedTeams;
    private readonly List<string>[] _hands;
    private readonly List<string>[] _reserves;
    private readonly bool[] _freeRefreshUsed;
    private readonly int[] _maxMana;
    private readonly int[] _currentMana;
    private readonly bool[] _mulliganDone;
    public sealed class PendingSpell
    {
        public int Player { get; }
        public string SpellId { get; }
        public int Position { get; }
        public GridDirectionFacing Facing { get; }
        public int RemainingTurns { get; set; }

        public PendingSpell(int player, string spellId, int position, GridDirectionFacing facing, int remainingTurns)
        {
            Player = player;
            SpellId = spellId;
            Position = position;
            Facing = facing;
            RemainingTurns = remainingTurns;
        }
    }

    private readonly List<PendingDraw> _pendingDraws = new();
    private readonly List<PendingSpell> _pendingSpells = new();
    public IReadOnlyList<PendingSpell> PendingSpells => _pendingSpells;
    private readonly List<EntityMove> _moves = new();
    private readonly Dictionary<int, GridDirection?> _hitDirections = new();
    private readonly Dictionary<int, GridDirection> _fallDirections = new();
    public IReadOnlyList<EntityMove> Moves => _moves;
    public IReadOnlyDictionary<int, GridDirection> FallDirections => _fallDirections;
    public GridDirection? HitDirectionOf(int uid) => _hitDirections.TryGetValue(uid, out var direction) ? direction : null;
    public GridDirection? FallDirectionOf(int uid) => _fallDirections.TryGetValue(uid, out var direction) ? direction : null;
    private int PlayerSlots => Definition.PlayerCount + 1;
    public GridState(GridDefinition definition, int startingTimeMs = DefaultStartingTimeMs)
    {
        Definition = definition;
        StartingTimeMs = startingTimeMs;
        Triggers = new TriggerSystem(this);
        _entities = new Entity[definition.Size];
        _terrain = (TerrainType[])definition.TerrainMap.Clone();
        _treasureMarks = new bool[definition.Size];
        _loadedTeams = new TeamData[PlayerSlots];
        _hands = new List<string>[PlayerSlots];
        _reserves = new List<string>[PlayerSlots];
        _freeRefreshUsed = new bool[PlayerSlots];
        _maxMana = new int[PlayerSlots];
        _currentMana = new int[PlayerSlots];
        _mulliganDone = new bool[PlayerSlots];
        _capturePoints = new int[PlayerSlots];
        _captureOwners = new int[definition.Size];
        _eliminated = new bool[PlayerSlots];

        _timeMs = new int[PlayerSlots];
        for (var p = 1; p <= Definition.PlayerCount; p++)
        {
            _timeMs[p] = startingTimeMs;
            _hands[p] = new List<string>();
            _reserves[p] = new List<string>();
            _mulliganDone[p] = !definition.CardManaMode;
        }
        SeedStartingEntities();
        ResetTurnActions();
    }

    public GridState Clone()
    {
        return new GridState(this);
    }

    private GridState(GridState source)
    {
        Definition = source.Definition;
        StartingTimeMs = source.StartingTimeMs;
        Turn = source.Turn;
        ActivePlayer = source.ActivePlayer;
        SummonsRemaining = source.SummonsRemaining;
        MovesRemaining = source.MovesRemaining;
        Outcome = source.Outcome;
        Winner = source.Winner;
        _consecutivePasses = source._consecutivePasses;
        _turnUsedAbility = source._turnUsedAbility;
        _nextUid = source._nextUid;
        Triggers = new TriggerSystem(this);
        _entities = new Entity[source._entities.Length];
        _terrain = (TerrainType[])source._terrain.Clone();
        _treasureMarks = (bool[])source._treasureMarks.Clone();
        _timeMs = (int[])source._timeMs.Clone();
        _capturePoints = (int[])source._capturePoints.Clone();
        _captureOwners = (int[])source._captureOwners.Clone();
        _eliminated = (bool[])source._eliminated.Clone();
        _loadedTeams = (TeamData[])source._loadedTeams.Clone();
        _hands = new List<string>[PlayerSlots];
        _reserves = new List<string>[PlayerSlots];
        _freeRefreshUsed = (bool[])source._freeRefreshUsed.Clone();
        _maxMana = (int[])source._maxMana.Clone();
        _currentMana = (int[])source._currentMana.Clone();
        _mulliganDone = (bool[])source._mulliganDone.Clone();

        for (var p = 1; p <= Definition.PlayerCount; p++)
        {
            _hands[p] = new List<string>(source._hands[p]);
            _reserves[p] = new List<string>(source._reserves[p]);
        }

        _acted.AddRange(source._acted);
        _moveOnly.AddRange(source._moveOnly);
        _usedAbilityThisTurn.AddRange(source._usedAbilityThisTurn);
        _summonedThisTurn.AddRange(source._summonedThisTurn);
        _resolvedDelayAbilities.AddRange(source._resolvedDelayAbilities);
        _pendingDraws.AddRange(source._pendingDraws);

        for (var i = 0; i < source._pendingSpells.Count; i++)
        {
            var spell = source._pendingSpells[i];
            _pendingSpells.Add(new PendingSpell(spell.Player, spell.SpellId, spell.Position, spell.Facing, spell.RemainingTurns));
        }

        foreach (var entity in source.ResolutionOrder.Entities)
        {
            var copy = entity.Copy();
            copy.Uid = entity.Uid;
            copy.SetPosition(entity.Position);
            _entities[entity.Position.Dim1] = copy;
            ResolutionOrder.Add(copy);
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
                var owner = spec.Player > 0 ? spec.Player : Definition.GetSpawnPlayer(position);
                SetEntityPosition(position, Definition.CreateEntity(entityConfig, owner));
            }
        }
    }
    internal void SpawnTeams(bool spawnPlaced = false)
    {
        if (Definition.RosterMode)
        {
            _pendingDraws.Clear();
            _pendingSpells.Clear();
            for (var player = 1; player <= Definition.PlayerCount; player++)
            {
                _hands[player].Clear();
                _reserves[player].Clear();
                _freeRefreshUsed[player] = false;
                _maxMana[player] = 0;
                _currentMana[player] = 0;
                _mulliganDone[player] = !Definition.CardManaMode;
                var team = _loadedTeams[player];
                if (team == null) continue;
                var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                var maxCopies = Definition.CardManaMode || Definition.DeckSize > 0 ? Definition.MaxCardCopies : 1;
                foreach (var placement in team.UnitStartPositions)
                {
                    if (!IdRegistry<EntityConfig>.TryGet(placement.UnitId, out var config)) continue;
                    var nextCount = counts.GetValueOrDefault(placement.UnitId, 0) + 1;
                    if (nextCount > maxCopies) continue;
                    counts[placement.UnitId] = nextCount;
                    _reserves[player].Add(placement.UnitId);
                    if (!spawnPlaced) continue;
                    var pos = new GridPosition(this, placement.Position);
                    if (pos.IsValid()) SetEntityPosition(pos, Definition.CreateEntity(config, player));
                }
                DeckRng.SortCanonical(_reserves[player]);
                if (!MoveOpeningHandUnits(player)) RequestFillHand(player);
            }
            ResetTurnActions();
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
            var usesDeckRules = Definition.CardManaMode || Definition.DeckSize > 0;
            if (usesDeckRules && Definition.DeckSize > 0 && teamData.UnitStartPositions.Count != Definition.DeckSize) return false;
            var totalCost = 0;
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var maxCopies = usesDeckRules ? Definition.MaxCardCopies : 1;
            foreach (var unit in teamData.UnitStartPositions)
            {
                if (!IdRegistry<EntityConfig>.TryGet(unit.UnitId, out var config)) return false;
                if (config.Cost <= 0) return false;
                var nextCount = counts.GetValueOrDefault(unit.UnitId, 0) + 1;
                if (nextCount > maxCopies) return false;
                counts[unit.UnitId] = nextCount;
                totalCost += config.Cost;
            }
            if (usesDeckRules) return true;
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
    internal bool SetEntityPosition(GridPosition position, Entity entity)
    {
        if (entity == null || !IsTraversable(position, IsFlying(entity))) return false;
        entity.Uid = ++_nextUid;
        _entities[position.Dim1] = entity;
        entity.SetPosition(position);
        ResolutionOrder.Add(entity);
        RefreshAuras();
        TryClaimTreasure(entity, position);
        return true;
    }
    internal void ClearMoves()
    {
        _moves.Clear();
        _hitDirections.Clear();
        _fallDirections.Clear();
    }
    internal void RecordHit(int uid, GridDirection? direction) => _hitDirections[uid] = direction;
    internal void RecordFall(int uid, GridDirection direction) => _fallDirections[uid] = direction;
    internal bool ChangeEntityPosition(GridPosition startPosition, GridPosition targetPosition, bool teleport = false, bool flying = false,
                                       IReadOnlyList<GridPosition> passedThrough = null, bool forced = false, GridPosition? forceSource = null)
    {
        if (!TryGetEntity(startPosition, out var entity)) return false;
        if (forced && IsUnmovable(entity)) return false;
        var canFly = flying || IsFlying(entity);
        var canEnter = IsTraversable(targetPosition, canFly) || (forced && CanForceMoveInto(targetPosition));
        if (!canEnter) return false;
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
        if (!canFly && IsChasm(targetPosition))
        {
            var killer = forceSource.HasValue ? GetEntity(forceSource.Value) : null;
            Kill(entity, killer, 0);
            return true;
        }
        TryClaimTreasure(entity, targetPosition);
        if (!forced) Triggers.Emit(new TriggerEvent(GameEvent.TileLeft, entity, position: startPosition));
        return true;
    }
    internal bool SwapEntities(GridPosition firstPosition, GridPosition secondPosition)
    {
        if (firstPosition.Equals(secondPosition)) return false;
        if (!TryGetEntity(firstPosition, out var first) || !TryGetEntity(secondPosition, out var second)) return false;
        if (IsUnmovable(first) || IsUnmovable(second)) return false;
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
    internal bool SetTerrain(GridPosition position, TerrainType terrain, bool requireEmpty = false)
    {
        if (!position.IsValid()) return false;
        var occupant = _entities[position.Dim1];
        if (requireEmpty && occupant != null) return false;
        var current = _terrain[position.Dim1];
        if (IdRegistry<TerrainConfig>.TryGet(current.ToString(), out var currentConfig) && currentConfig.Immutable)
        {
            return false;
        }
        _terrain[position.Dim1] = terrain;
        if (terrain == TerrainType.Chasm && occupant != null && !IsFlying(occupant))
        {
            Kill(occupant, null, 0);
        }
        else
        {
            RefreshAuras();
        }
        return true;
    }
    internal bool ReturnToHand(Entity entity, int toPlayer = 0)
    {
        if (entity == null || !IsOnBoard(entity)) return false;
        if (!entity.TryGetComponent<ControlComponent>(out var control)) return false;
        var destination = toPlayer > 0 ? toPlayer : control.PlayerController;
        if (!RemoveEntity(entity.Position)) return false;
        if (destination >= 1 && destination <= Definition.PlayerCount && RemainingHandSpace(destination) > 0)
        {
            _hands[destination].Add(entity.Id);
        }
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
                var statusSnapshot = new List<Status>(statuses.Statuses);
                foreach (var status in statusSnapshot)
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
            if (target == null || IsUntargetableBy(target, source) || (aura.Relation & Occupants.Of(source, target)) == 0) continue;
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
    public bool IsFlying(Entity entity)
    {
        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        for (var i = 0; i < abilities.List.Count; i++)
        {
            if (abilities.List[i].Config.Flying) return true;
            var effects = abilities.List[i].Effects;
            for (var j = 0; j < effects.Count; j++)
            {
                if (effects[j] is MoveEffect { Flying: true }) return true;
            }
        }
        return false;
    }

    public bool IsWater(GridPosition position) => TryGetTerrain(position, out var terrain) && terrain == TerrainType.Water;

    public bool IsChasm(GridPosition position) => TryGetTerrain(position, out var terrain) && terrain == TerrainType.Chasm;

    public bool IsInWater(Entity entity) => entity != null && !IsFlying(entity) && !IgnoresWater(entity) && IsWater(entity.Position);

    public bool IsTraversable(GridPosition position, bool flying = false)
    {
        if (!position.IsValid() || _entities[position.Dim1] != null) return false;
        return flying || !IsChasm(position);
    }

    internal bool CanForceMoveInto(GridPosition position)
    {
        return position.IsValid() && _entities[position.Dim1] == null;
    }
    public ulong ComputeHash()
    {
        var hash = StateHasher.Create();
        hash.Add(Turn);
        hash.Add(ActivePlayer);
        hash.Add(SummonsRemaining);
        hash.Add(MovesRemaining);
        hash.Add((int)Outcome);
        hash.Add(Winner);
        hash.Add(_consecutivePasses);
        hash.Add(_acted.Count);
        foreach (var uid in _acted) hash.Add(uid);
        hash.Add(_moveOnly.Count);
        foreach (var uid in _moveOnly) hash.Add(uid);
        hash.Add(_usedAbilityThisTurn.Count);
        foreach (var uid in _usedAbilityThisTurn) hash.Add(uid);
        hash.Add(_summonedThisTurn.Count);
        foreach (var uid in _summonedThisTurn) hash.Add(uid);
        hash.Add(_resolvedDelayAbilities.Count);
        foreach (var (uid, abilityId) in _resolvedDelayAbilities)
        {
            hash.Add(uid);
            hash.Add(abilityId);
        }
        hash.Add(_turnUsedAbility);
        hash.Add(_nextUid);
        for (var player = 1; player <= Definition.PlayerCount; player++)
        {
            hash.Add(_timeMs[player]);
            hash.Add(_capturePoints[player]);
            hash.Add(_eliminated[player]);
            hash.Add(_freeRefreshUsed[player]);
            hash.Add(_maxMana[player]);
            hash.Add(_currentMana[player]);
            hash.Add(_mulliganDone[player]);
            hash.Add(_hands[player].Count);
            foreach (var unitId in _hands[player]) hash.Add(unitId);
            hash.Add(_reserves[player].Count);
            foreach (var unitId in _reserves[player]) hash.Add(unitId);
        }
        hash.Add(_pendingDraws.Count);
        foreach (var pending in _pendingDraws)
        {
            hash.Add(pending.Player);
            hash.Add(pending.Count);
            hash.Add(pending.OpeningHandOnly);
        }
        hash.Add(_pendingSpells.Count);
        foreach (var spell in _pendingSpells)
        {
            hash.Add(spell.Player);
            hash.Add(spell.SpellId);
            hash.Add(spell.Position);
            hash.Add((int)spell.Facing);
            hash.Add(spell.RemainingTurns);
        }
        foreach (var entity in _entities) AddEntity(ref hash, entity);
        for (var i = 0; i < _terrain.Length; i++)
        {
            hash.Add((int)_terrain[i]);
            hash.Add(_captureOwners[i]);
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
            hash.Add(ability.DelayRemaining);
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
