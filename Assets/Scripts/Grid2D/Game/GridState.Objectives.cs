using System;
using System.Collections.Generic;

public sealed partial class GridState
{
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
}
