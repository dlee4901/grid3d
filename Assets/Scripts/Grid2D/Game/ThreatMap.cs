using System.Collections.Generic;

public static class ThreatMap
{
    private const int MaxCasts = 4;

    public static HashSet<GridPosition> For(GridState state, int threatenedPlayer)
    {
        var threat = new HashSet<GridPosition>();
        foreach (var unit in state.ResolutionOrder.Entities)
        {
            if (!unit.TryGetComponent<ControlComponent>(out var control)) continue;
            if (control.PlayerController == 0 || control.Side == state.Definition.SideOf(threatenedPlayer)) continue;
            if (!unit.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            new Search(state, unit, abilities.List, threat).Run();
        }
        return threat;
    }

    public static HashSet<GridPosition> ForAllies(GridState state, int player)
    {
        var threat = new HashSet<GridPosition>();
        foreach (var unit in state.ResolutionOrder.Entities)
        {
            if (!unit.TryGetComponent<ControlComponent>(out var control)) continue;
            if (control.PlayerController == 0 || control.Side != state.Definition.SideOf(player)) continue;
            if (!unit.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            new Search(state, unit, abilities.List, threat).Run();
        }
        return threat;
    }

    public static HashSet<GridPosition> ForUnit(GridState state, Entity unit, HashSet<string> excludedAbilityIds = null)
    {
        var threat = new HashSet<GridPosition>();
        if (state == null || unit == null || !state.IsOnBoard(unit)) return threat;
        if (!unit.TryGetComponent<AbilityComponent>(out var abilities)) return threat;
        new Search(state, unit, abilities.List, threat, excludedAbilityIds).Run();
        return threat;
    }

    public static bool IsThreatAbility(Ability ability) => Search.IsThreatAbility(ability);

    private sealed class Search
    {
        private readonly GridState _state;
        private readonly Entity _unit;
        private readonly IReadOnlyList<Ability> _abilities;
        private readonly HashSet<GridPosition> _threat;
        private readonly HashSet<string> _excludedAbilityIds;
        private readonly HashSet<(int, int)> _visited = new();

        public Search(
            GridState state,
            Entity unit,
            IReadOnlyList<Ability> abilities,
            HashSet<GridPosition> threat,
            HashSet<string> excludedAbilityIds = null)
        {
            _state = state;
            _unit = unit;
            _abilities = abilities;
            _threat = threat;
            _excludedAbilityIds = excludedAbilityIds;
        }

        private bool IsExcluded(Ability ability)
        {
            return _excludedAbilityIds != null && _excludedAbilityIds.Contains(ability.Id);
        }

        public static bool IsThreatAbility(Ability ability)
        {
            if (ability == null || ability.Locked) return false;
            if (ability.Trigger is { On: GameEvent.Moved }) return Threatens(ability);
            return ability.Targeting != null && !IsMove(ability) && Threatens(ability);
        }

        public void Run()
        {
            AddTriggeredThreats();
            if (StatusComponent.IsActLocked(_unit)) return;
            var ready = 0;
            for (var i = 0; i < _abilities.Count; i++)
            {
                if (!_abilities[i].Locked && !IsExcluded(_abilities[i]))
                {
                    ready |= 1 << i;
                }
            }
            Explore(_unit.Position, ready, 0);
        }

        private void AddTriggeredThreats()
        {
            var onMove = new List<Ability>();
            for (var i = 0; i < _abilities.Count; i++)
            {
                var ability = _abilities[i];
                if (ability.Trigger == null || ability.Locked || IsExcluded(ability) || !Threatens(ability)) continue;
                if (ability.Trigger.On == GameEvent.Moved)
                {
                    onMove.Add(ability);
                }
            }

            if (onMove.Count == 0) return;
            if (StatusComponent.IsMoveLocked(_unit)) return;

            var origin = new GridSource(_state, _unit.Position, _unit);
            var unitFlying = _state.IsFlying(_unit);
            for (var i = 0; i < _abilities.Count; i++)
            {
                var move = _abilities[i];
                if (!move.IsCastable || move.Locked || move.Targeting == null || !IsMove(move))
                {
                    continue;
                }
                var teleport = IsTeleportMove(move);
                var moveFlying = unitFlying || IsFlyingMove(move);
                var selectable = move.Targeting.GetSelectableSteps(origin);
                Dictionary<int, List<GridPosition>> stepCache = null;
                if (!teleport && _state.Definition.RosterMode && !IsLinearMove(move))
                {
                    stepCache = new Dictionary<int, List<GridPosition>>();
                }
                foreach (var target in AllPositions(selectable))
                {
                    if (!_state.IsTraversable(target, moveFlying)) continue;
                    var distance = selectable.GetShortestDistance(target);
                    foreach (var facing in ArrivalFacings(move, selectable, target, teleport, moveFlying, stepCache))
                    {
                        AddTriggersAt(target, facing, distance, teleport, moveFlying, onMove);
                    }
                }
            }
        }

        private static readonly (int Dx, int Dy, GridDirectionFacing Facing)[] OrthogonalArrivals =
        {
            (0, 1, GridDirectionFacing.North),
            (1, 0, GridDirectionFacing.East),
            (0, -1, GridDirectionFacing.South),
            (-1, 0, GridDirectionFacing.West)
        };

        private IEnumerable<GridDirectionFacing> ArrivalFacings(
            Ability move,
            GridSteps selectable,
            GridPosition target,
            bool teleport,
            bool moveFlying,
            Dictionary<int, List<GridPosition>> stepCache)
        {
            if (teleport || !_state.Definition.RosterMode)
            {
                yield return _unit.Facing;
                yield break;
            }
            var yielded = 0;
            if (!IsLinearMove(move))
            {
                var budget = MovePath.Budget(selectable);
                var checkWaterExit = IsGroundMove(move) && !moveFlying && !_state.IgnoresWater(_unit);
                var reachableWithoutTarget = ReachableWithoutTarget(move, selectable, target, budget - 1, checkWaterExit, stepCache);
                for (var i = 0; i < OrthogonalArrivals.Length; i++)
                {
                    var arrival = OrthogonalArrivals[i];
                    var prev = target.Add((-arrival.Dx, -arrival.Dy));
                    if (!prev.IsValid()) continue;
                    var fromOrigin = prev.Equals(_unit.Position);
                    var fromReachable = !fromOrigin && reachableWithoutTarget.Contains(prev.Dim1);
                    if (!fromOrigin && !fromReachable) continue;
                    if (!CanStepBetween(move, selectable, prev, target, stepCache)) continue;
                    if (fromReachable && checkWaterExit && _state.IsWater(prev) && !_state.IsWater(target)) continue;
                    var bit = 1 << (int)arrival.Facing;
                    if ((yielded & bit) != 0) continue;
                    yielded |= bit;
                    yield return arrival.Facing;
                }
                if (yielded > 0) yield break;
            }
            foreach (var step in selectable.GetStepsAtPosition(target))
            {
                var dir = step.StepDirection ?? step.Direction;
                if (!TryFacing(dir, out var facing)) continue;
                var bit = 1 << (int)facing;
                if ((yielded & bit) != 0) continue;
                yielded |= bit;
                yield return facing;
            }
            if (yielded == 0) yield return _unit.Facing;
        }

        private HashSet<int> ReachableWithoutTarget(
            Ability move,
            GridSteps selectable,
            GridPosition target,
            int maxSteps,
            bool checkWaterExit,
            Dictionary<int, List<GridPosition>> stepCache)
        {
            var reachable = new HashSet<int>();
            if (maxSteps <= 0) return reachable;
            var depth = new Dictionary<int, int>
            {
                [_unit.Position.Dim1] = 0
            };
            var queue = new Queue<GridPosition>();
            queue.Enqueue(_unit.Position);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var d = depth[current.Dim1];
                if (d >= maxSteps) continue;
                var waterExitBlocked = d > 0 && checkWaterExit && _state.IsWater(current);
                var neighbors = StepNeighbors(move, selectable, current, stepCache);
                for (var i = 0; i < neighbors.Count; i++)
                {
                    var next = neighbors[i];
                    if (next.Equals(target) || depth.ContainsKey(next.Dim1)) continue;
                    if (waterExitBlocked && !_state.IsWater(next)) continue;
                    depth[next.Dim1] = d + 1;
                    reachable.Add(next.Dim1);
                    queue.Enqueue(next);
                }
            }
            return reachable;
        }

        private bool CanStepBetween(
            Ability move,
            GridSteps selectable,
            GridPosition from,
            GridPosition to,
            Dictionary<int, List<GridPosition>> stepCache)
        {
            var neighbors = StepNeighbors(move, selectable, from, stepCache);
            for (var i = 0; i < neighbors.Count; i++)
            {
                if (neighbors[i].Equals(to)) return true;
            }
            return false;
        }

        private List<GridPosition> StepNeighbors(
            Ability move,
            GridSteps selectable,
            GridPosition from,
            Dictionary<int, List<GridPosition>> stepCache)
        {
            if (stepCache != null && stepCache.TryGetValue(from.Dim1, out var cached)) return cached;
            var neighbors = new List<GridPosition>();
            var adjacent = move.Targeting.GetSelectableSteps(new GridSource(_state, from, _unit));
            foreach (var next in adjacent.GetPositions())
            {
                if (adjacent.GetShortestDistance(next) != 1) continue;
                if (!selectable.Contains(next) || next.Equals(_unit.Position)) continue;
                neighbors.Add(next);
            }
            if (stepCache != null) stepCache[from.Dim1] = neighbors;
            return neighbors;
        }

        private static bool IsLinearMove(Ability move)
        {
            var traversals = move.Targeting?.SelectableArea?.Traversals;
            if (traversals == null || traversals.Count == 0) return false;
            for (var i = 0; i < traversals.Count; i++)
            {
                if (!traversals[i].Linear) return false;
            }
            return true;
        }

        private static bool IsGroundMove(Ability move)
        {
            var traversals = move.Targeting?.SelectableArea?.Traversals;
            if (traversals == null) return false;
            for (var i = 0; i < traversals.Count; i++)
            {
                if (traversals[i].GroundMove) return true;
            }
            return false;
        }

        private static bool TryFacing(GridDirection direction, out GridDirectionFacing facing)
        {
            switch (direction)
            {
                case GridDirection.North:
                    facing = GridDirectionFacing.North;
                    return true;
                case GridDirection.East:
                    facing = GridDirectionFacing.East;
                    return true;
                case GridDirection.South:
                    facing = GridDirectionFacing.South;
                    return true;
                case GridDirection.West:
                    facing = GridDirectionFacing.West;
                    return true;
                default:
                    facing = GridDirectionFacing.North;
                    return false;
            }
        }

        private void AddTriggersAt(
            GridPosition position,
            GridDirectionFacing facing,
            int distance,
            bool teleport,
            bool moveFlying,
            List<Ability> triggers)
        {
            var sim = _state.Clone();
            var simUnit = sim.GetEntityByUid(_unit.Uid);
            if (simUnit == null) return;
            if (!sim.ChangeEntityPosition(simUnit.Position, position, teleport: teleport, flying: moveFlying)) return;
            if (!sim.IsOnBoard(simUnit)) return;
            simUnit.SetFacing(facing);
            var origin = new GridSource(sim, simUnit.Position, simUnit);
            for (var i = 0; i < triggers.Count; i++) AddTriggerThreat(triggers[i], origin, distance);
        }

        private void AddTriggerThreat(Ability ability, GridSource origin, int distance)
        {
            if (ability.Steps is { Count: > 0 })
            {
                if (ability.Steps[0].Target is SeekTargeting seekStep && seekStep.Range != null)
                {
                    _threat.UnionWith(AllPositions(seekStep.GetRangeSteps(origin)));
                    return;
                }
                EffectResolver.CollectStepPositions(origin, ability.Steps, distance, _threat);
                return;
            }
            if (ability.EffectTarget is SeekTargeting seek)
            {
                if (seek.Range != null) _threat.UnionWith(AllPositions(seek.GetRangeSteps(origin)));
                return;
            }
            if (ability.EffectTarget != null)
            {
                var evt = distance > 0 ? new TriggerEvent(GameEvent.Moved, origin.Entity, distance: distance) : null;
                var cast = new EffectContext(origin, ability, null, evt);
                var steps = ability.EffectTarget.Resolve(origin, distance);
                EffectResolver.CollectPositions(cast, ability.EffectTarget, steps, ability.Effects, _threat);
                return;
            }
            if (ability.Area != null)
            {
                _threat.UnionWith(AllPositions(ability.Area.GetGridSteps(origin)));
                return;
            }
            foreach (var effect in ability.Effects)
            {
                if (effect is BoulderEffect boulder) boulder.CollectPreview(origin, _threat);
                else if (effect is SpreadDamageEffect spread) spread.CollectPreview(origin, _threat);
            }
        }

        private void Explore(GridPosition at, int ready, int casts)
        {
            if (casts >= MaxCasts || !_visited.Add((at.Dim1, ready))) return;
            var source = new GridSource(_state, at, _unit);
            for (var i = 0; i < _abilities.Count; i++)
            {
                var ability = _abilities[i];
                if ((ready & (1 << i)) == 0 || ability.Targeting == null) continue;
                var continues = casts == 0 && (ability.Keywords & Keyword.Opener) != 0;
                var nextReady = ready & ~(1 << i);
                var selectable = ability.Targeting.GetSelectableSteps(source);
                foreach (var target in AllPositions(selectable))
                {
                    if (IsMove(ability))
                    {
                        if (continues && !StatusComponent.IsMoveLocked(_unit)) Explore(target, nextReady, casts + 1);
                        continue;
                    }
                    if (Threatens(ability) && ability.Targeting.GetEffectSteps(source, target, out var steps))
                        _threat.UnionWith(AllPositions(steps));
                }
                if (continues && !IsMove(ability)) Explore(at, nextReady, casts + 1);
            }
        }

        private static bool IsMove(Ability ability)
        {
            foreach (var effect in ability.Effects) if (effect is MoveEffect) return true;
            return false;
        }

        private static bool IsTeleportMove(Ability ability)
        {
            foreach (var effect in ability.Effects) if (effect is MoveEffect { Teleport: true }) return true;
            return false;
        }

        private static bool IsFlyingMove(Ability ability)
        {
            foreach (var effect in ability.Effects) if (effect is MoveEffect { Flying: true }) return true;
            return false;
        }

        private static bool Threatens(Ability ability)
        {
            if (ThreatensEffects(ability.Effects)) return true;
            if (ability.Steps != null)
            {
                for (var i = 0; i < ability.Steps.Count; i++)
                    if (ThreatensEffects(ability.Steps[i].Effects)) return true;
            }
            return false;
        }

        private static bool ThreatensEffects(List<AbilityEffect> effects)
        {
            if (effects == null) return false;
            foreach (var effect in effects)
            {
                if (IsNegativeEffect(effect)) return true;
            }
            return false;
        }

        private static bool IsNegativeEffect(AbilityEffect effect)
        {
            if (effect is BoulderEffect or SpreadDamageEffect) return true;
            if ((effect.Relation & Occupant.Enemy) == 0) return false;
            if (effect is StatusEffect statusEffect)
            {
                if (statusEffect.OnCaster) return false;
                if (!IdRegistry<StatusConfig>.TryGet(statusEffect.Status, out var config)) return false;
                if (config.Polarity == StatusPolarity.Debuff) return true;
                return statusEffect.Amount.TryGetRange(out var min, out _) && min < 0;
            }
            return effect is DamageEffect
                or PiercingDamageEffect
                or ChainDamageEffect
                or DetonateBombEffect
                or DashCutEffect
                or ChargeEffect
                or PushEffect
                or DisplaceEffect
                or SwapEffect
                or TreeFallEffect
                or KillEffect
                or ControlEffect
                or ReturnToHandEffect
                or AbsorbStatusesEffect
                or LoseGameEffect;
        }

        private static IEnumerable<GridPosition> AllPositions(GridSteps steps)
        {
            for (var group = 0; group < steps.GroupCount; group++)
                foreach (var position in steps.GetPositions(group)) yield return position;
        }
    }
}
