using System;
using System.Collections.Generic;

public sealed partial class GridState
{
    public HashSet<GridPosition> GetImminentTelegraphedPositions()
    {
        var positions = new HashSet<GridPosition>();
        foreach (var entity in ResolutionOrder.Entities)
        {
            CollectTelegraphedPositions(entity, includeImminent: true, includeFuture: false, positions, out _);
        }
        return positions;
    }

    public HashSet<GridPosition> GetFutureDelayTelegraphedPositions()
    {
        var positions = new HashSet<GridPosition>();
        foreach (var entity in ResolutionOrder.Entities)
        {
            CollectTelegraphedPositions(entity, includeImminent: false, includeFuture: true, positions, out _);
        }
        return positions;
    }

    public HashSet<GridPosition> GetDelayTelegraphedPositionsFor(
        Entity entity,
        out int? delayRemaining,
        HashSet<string> excludedAbilityIds = null)
    {
        var positions = new HashSet<GridPosition>();
        CollectTelegraphedPositions(entity, includeImminent: true, includeFuture: true, positions, out delayRemaining, excludedAbilityIds);
        return positions;
    }

    public List<PreviewLine> GetDelayTelegraphedLinesFor(Entity entity, HashSet<string> excludedAbilityIds = null)
    {
        var lines = new List<PreviewLine>();
        if (entity == null || !IsOnBoard(entity)) return lines;
        if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) return lines;
        var origin = new GridSource(this, entity.Position, entity);
        foreach (var ability in abilities.List)
        {
            if (excludedAbilityIds != null && excludedAbilityIds.Contains(ability.Id)) continue;
            if (!IsTelegraphed(ability, includeImminent: true, includeFuture: true)) continue;
            if (ability.Steps is { Count: > 0 })
            {
                var ignoredRange = new HashSet<GridPosition>();
                var ignoredEffects = new HashSet<GridPosition>();
                EffectResolver.CollectStepPreview(origin, ability.Steps, 0, ignoredRange, ignoredEffects, lines);
                continue;
            }
            if (ability.EffectTarget is SeekTargeting seek)
            {
                if (seek.Pick(origin) is { } picked) lines.Add(new PreviewLine(origin.Position, picked.Position));
                continue;
            }
            if (ability.EffectTarget is ShapeTargeting shape && shape.DrawsProjectileLines)
            {
                var resolved = shape.Resolve(origin);
                shape.AddPreviewLines(origin, resolved, lines);
            }
        }
        return lines;
    }

    public static bool IsDelayTelegraphedAbility(Ability ability)
    {
        return ability != null && IsTelegraphed(ability, includeImminent: true, includeFuture: true);
    }

    public static bool IsImminentDelayTelegraphedAbility(Ability ability)
    {
        return ability != null && IsTelegraphed(ability, includeImminent: true, includeFuture: false);
    }

    private static bool IsTelegraphed(Ability ability, bool includeImminent, bool includeFuture)
    {
        if (ability.IsDelayed)
        {
            return ability.DelayRemaining == 1 ? includeImminent : includeFuture;
        }
        if (ability.Trigger == null || ability.Locked) return false;
        if (ability.Config.Delay > 0)
        {
            return includeFuture && ability.Trigger.On is GameEvent.TurnStart or GameEvent.TurnEnd;
        }
        return includeImminent && ability.Trigger.On == GameEvent.TurnStart;
    }

    private void CollectTelegraphedPositions(
        Entity entity,
        bool includeImminent,
        bool includeFuture,
        HashSet<GridPosition> positions,
        out int? delayRemaining,
        HashSet<string> excludedAbilityIds = null)
    {
        delayRemaining = null;
        if (entity == null || !IsOnBoard(entity)) return;
        if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) return;
        var origin = new GridSource(this, entity.Position, entity);
        foreach (var ability in abilities.List)
        {
            if (excludedAbilityIds != null && excludedAbilityIds.Contains(ability.Id)) continue;
            if (!IsTelegraphed(ability, includeImminent, includeFuture)) continue;
            var turns = ability.IsDelayed ? ability.DelayRemaining : ability.Config.Delay > 0 ? 0 : 1;
            if (!delayRemaining.HasValue || turns < delayRemaining.Value) delayRemaining = turns;
            if (ability.Steps is { Count: > 0 })
            {
                EffectResolver.CollectStepPositions(origin, ability.Steps, 0, positions);
                continue;
            }
            if (ability.EffectTarget != null)
            {
                var cast = new EffectContext(origin, ability, null, null);
                var steps = ability.EffectTarget.Resolve(origin);
                EffectResolver.CollectPositions(cast, ability.EffectTarget, steps, ability.Effects, positions);
                continue;
            }
            if (ability.Area != null)
            {
                foreach (var pos in ability.Area.GetGridSteps(origin).GetPositions()) positions.Add(pos);
            }
        }
    }

    public int GetCapturePoints(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return 0;
        var side = Definition.SideOf(player);
        return side >= 1 && side < _capturePoints.Length ? _capturePoints[side] : 0;
    }

    public int GetCaptureOwnerSide(GridPosition position)
    {
        if (!position.IsValid()) return 0;
        return _captureOwners[position.Dim1];
    }

    public int GetActiveCaptureCount(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return 0;
        var side = Definition.SideOf(player);
        var count = 0;
        for (var i = 0; i < _terrain.Length; i++)
        {
            if (_terrain[i] == TerrainType.Capture && _captureOwners[i] == side) count++;
        }
        return count;
    }

    private void ClaimCaptureSquares(int player)
    {
        if (IsGameOver || player < 1 || player > Definition.PlayerCount) return;
        var activeSide = Definition.SideOf(player);
        for (var i = 0; i < _terrain.Length; i++)
        {
            if (_terrain[i] != TerrainType.Capture) continue;
            var entity = _entities[i];
            if (entity == null) continue;
            if (!entity.TryGetComponent<ControlComponent>(out var control)) continue;
            if (control.PlayerController == 0 || control.Side != activeSide) continue;
            _captureOwners[i] = activeSide;
        }
    }

    private void ScoreCaptureSquares(int player)
    {
        if (IsGameOver || player < 1 || player > Definition.PlayerCount) return;
        var activeSquares = GetActiveCaptureCount(player);
        if (activeSquares <= 0) return;
        var side = Definition.SideOf(player);
        _capturePoints[side] += activeSquares;
        if (Definition.CaptureWinPoints <= 0 || _capturePoints[side] < Definition.CaptureWinPoints) return;
        Outcome = GameOutcome.Victory;
        Winner = side;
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

    public bool IsUntargetableBy(Entity target, Entity source)
    {
        if (target == null || source == null) return false;
        if (Occupants.Between(source, target) != Occupant.Ally) return false;
        if (!target.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        foreach (var ability in abilities.List)
            if (ability.Config.UntargetableByAllies) return true;
        return false;
    }

    internal bool IgnoresFrost(Entity entity)
    {
        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        foreach (var ability in abilities.List)
            if (ability.Config.IgnoresFrost) return true;
        return false;
    }

    public bool IgnoresWater(Entity entity)
    {
        if (entity == null) return false;
        if (entity.TryGetComponent<AbilityComponent>(out var abilities))
        {
            foreach (var ability in abilities.List)
                if (ability.Config.IgnoresWater) return true;
        }
        if (entity.TryGetComponent<StatusComponent>(out var statuses))
        {
            foreach (var status in statuses.Statuses)
                if (status.Config.IgnoresWater) return true;
        }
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
        if (Definition.RosterMode && MovesRemaining < 1) return false;
        if (_acted.Contains(entity.Uid)) return false;
        if (_moveOnly.Contains(entity.Uid) && !ability.HasMoveEffect) return false;
        if (ability.HasMoveEffect && _summonedThisTurn.Contains(entity.Uid)) return false;
        var locked = ability.HasMoveEffect
            ? StatusComponent.IsMoveLocked(entity)
            : StatusComponent.IsAbilityLocked(entity);
        if (locked) return false;
        if (!ability.IsCastable || ability.Locked) return false;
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
