using System.Collections.Generic;

public static class ThreatMap
{
    private const int MaxCasts = 4;

    public static HashSet<GridPosition> For(GridState state, int threatenedPlayer, bool includeOnCooldown = false)
    {
        var threat = new HashSet<GridPosition>();
        foreach (var unit in state.ResolutionOrder.Entities)
        {
            if (!unit.TryGetComponent<ControlComponent>(out var control)) continue;
            if (control.PlayerController == 0 || control.Side == state.Definition.SideOf(threatenedPlayer)) continue;
            if (!unit.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            new Search(state, unit, abilities.List, threat, includeOnCooldown).Run();
        }
        return threat;
    }

    public static HashSet<GridPosition> ForUnit(GridState state, Entity unit, bool includeOnCooldown = false)
    {
        var threat = new HashSet<GridPosition>();
        if (state == null || unit == null || !state.IsOnBoard(unit)) return threat;
        if (!unit.TryGetComponent<AbilityComponent>(out var abilities)) return threat;
        new Search(state, unit, abilities.List, threat, includeOnCooldown).Run();
        return threat;
    }

    private sealed class Search
    {
        private readonly GridState _state;
        private readonly Entity _unit;
        private readonly IReadOnlyList<Ability> _abilities;
        private readonly HashSet<GridPosition> _threat;
        private readonly bool _includeOnCooldown;
        private readonly HashSet<(int, int)> _visited = new();

        public Search(GridState state, Entity unit, IReadOnlyList<Ability> abilities, HashSet<GridPosition> threat, bool includeOnCooldown)
        {
            _state = state;
            _unit = unit;
            _abilities = abilities;
            _threat = threat;
            _includeOnCooldown = includeOnCooldown;
        }

        public void Run()
        {
            AddTriggeredThreats();
            if (StatusComponent.IsActLocked(_unit)) return;
            var ready = 0;
            for (var i = 0; i < _abilities.Count; i++)
            {
                if (!_abilities[i].Locked && (_includeOnCooldown || _abilities[i].Cooldown == 0))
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
                if (ability.Trigger == null || ability.Locked || !Threatens(ability)) continue;
                if (ability.Trigger.On == GameEvent.Moved && (_includeOnCooldown || ability.Cooldown == 0))
                {
                    onMove.Add(ability);
                }
            }

            if (onMove.Count == 0) return;
            if (StatusComponent.IsMoveLocked(_unit)) return;
            if (_state.IsInWater(_unit)) return;

            var origin = new GridSource(_state, _unit.Position, _unit);
            var unitFlying = _state.IsFlying(_unit);
            for (var i = 0; i < _abilities.Count; i++)
            {
                var move = _abilities[i];
                if (!move.IsCastable || move.Locked || (!_includeOnCooldown && move.Cooldown > 0) || move.Targeting == null || !IsMove(move))
                {
                    continue;
                }
                var teleport = IsTeleportMove(move);
                var moveFlying = unitFlying || IsFlyingMove(move);
                var ignoresWater = moveFlying || _state.IgnoresWater(_unit);
                var selectable = move.Targeting.GetSelectableSteps(origin);
                foreach (var target in AllPositions(selectable))
                {
                    if (!_state.IsTraversable(target, moveFlying)) continue;
                    if (!ignoresWater && _state.IsWater(target)) continue;
                    var distance = selectable.GetShortestDistance(target);
                    foreach (var facing in ArrivalFacings(selectable, target, teleport))
                    {
                        AddTriggersAt(target, facing, distance, onMove);
                    }
                }
            }
        }

        private IEnumerable<GridDirectionFacing> ArrivalFacings(GridSteps selectable, GridPosition target, bool teleport)
        {
            if (teleport || !_state.Definition.RosterMode)
            {
                yield return _unit.Facing;
                yield break;
            }
            var yielded = 0;
            foreach (var step in selectable.GetStepsAtPosition(target))
            {
                if (!TryFacing(step.Direction, out var facing)) continue;
                var bit = 1 << (int)facing;
                if ((yielded & bit) != 0) continue;
                yielded |= bit;
                yield return facing;
            }
            if (yielded == 0) yield return _unit.Facing;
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

        private void AddTriggersAt(GridPosition position, GridDirectionFacing facing, int distance, List<Ability> triggers)
        {
            var originalFacing = _unit.Facing;
            _unit.SetFacing(facing);
            try
            {
                var origin = new GridSource(_state, position, _unit);
                for (var i = 0; i < triggers.Count; i++) AddTriggerThreat(triggers[i], origin, distance);
            }
            finally
            {
                _unit.SetFacing(originalFacing);
            }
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
                _threat.UnionWith(AllPositions(ability.EffectTarget.Resolve(origin, distance)));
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
                var nextReady = ability.Config.Cooldown == 0 ? ready : ready & ~(1 << i);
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
                if (effect is BoulderEffect or SpreadDamageEffect) return true;
                if (effect is not MoveEffect && (effect.Relation & Occupant.Enemy) != 0) return true;
            }
            return false;
        }

        private static IEnumerable<GridPosition> AllPositions(GridSteps steps)
        {
            for (var group = 0; group < steps.GroupCount; group++)
                foreach (var position in steps.GetPositions(group)) yield return position;
        }
    }
}
