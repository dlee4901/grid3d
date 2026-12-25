using System.Collections.Generic;
using System.Linq;

public class TargetingDisplay
{
    private readonly GridManager _manager;
    private readonly HighlightRenderer _highlights;
    private readonly HashSet<string> _displayedAbilityIds = new();
    private readonly HashSet<string> _hiddenTriggeredAbilityIds = new();

    public bool Enabled { get; set; } = true;
    public IReadOnlyCollection<string> DisplayedAbilityIds => _displayedAbilityIds;

    public TargetingDisplay(GridManager manager, HighlightRenderer highlights)
    {
        _manager = manager;
        _highlights = highlights;
    }

    public bool IsTriggeredAbilityHidden(string abilityId)
    {
        return !string.IsNullOrEmpty(abilityId) && _hiddenTriggeredAbilityIds.Contains(abilityId);
    }

    public void SetTriggeredAbilityHidden(string abilityId, bool hidden)
    {
        if (string.IsNullOrEmpty(abilityId)) return;
        if (hidden)
        {
            _hiddenTriggeredAbilityIds.Add(abilityId);
        }
        else
        {
            _hiddenTriggeredAbilityIds.Remove(abilityId);
        }
    }

    public void ClearHiddenTriggeredAbilities()
    {
        _hiddenTriggeredAbilityIds.Clear();
    }

    public void ShowSources(GridPosition? selected, HashSet<GridPosition> available)
    {
        _displayedAbilityIds.Clear();
        _manager.ClearPreview();
        _highlights.Clear();
        if (!Enabled)
        {
            _highlights.SetSelected(null);
            return;
        }
        _highlights.SetSelected(selected);
        if (available != null) _highlights.Highlight(available, HighlightType.AvailableSources);
    }

    public void ShowSummon(HashSet<GridPosition> summonable)
    {
        _displayedAbilityIds.Clear();
        _manager.ClearPreview();
        _highlights.Clear();
        _highlights.SetSelected(null);
        if (!Enabled) return;
        if (summonable != null) _highlights.Highlight(summonable, HighlightType.AvailableTargets);
    }

    public void ShowSummonPreview(string unitId, GridPosition target, GridDirectionFacing facing, HashSet<GridPosition> summonable)
    {
        if (!Enabled) return;
        _displayedAbilityIds.Clear();
        _highlights.SetSelected(null);
        _highlights.Clear();
        if (summonable != null) _highlights.Highlight(summonable, HighlightType.PossibleTargets);
        if (!_manager.Preview(seat => SummonUnitCommand.From(seat, unitId, target, facing)))
        {
            _manager.ClearPreview();
            return;
        }
        ShowSummonEffectArea(
            _highlights,
            _manager.GridState,
            _manager.LocalSeat,
            unitId,
            target,
            facing,
            _hiddenTriggeredAbilityIds,
            _displayedAbilityIds);
        ShowPreviewedTreeFalls();
        _highlights.Highlight(new HashSet<GridPosition> { target }, HighlightType.ConfirmTarget);
        if (IdRegistry<EntityConfig>.TryGet(unitId, out var config) && !config.IsSpell && config.HasFacing)
        {
            var facingSteps = DirectionTargeting.SummonFacing.GetSelectableSteps(new GridSource(_manager.GridState, target));
            var summonSide = _manager.GridState.Definition.SideOf(_manager.LocalSeat);
            _highlights.ShowSquareDirections(target, facingSteps, GridUtil.ToDirection(facing), summonSide);
        }
    }

    public static void ShowSummonEffectArea(
        HighlightRenderer highlights,
        GridState state,
        int seat,
        string unitId,
        GridPosition target,
        GridDirectionFacing facing,
        HashSet<string> excludedAbilityIds = null,
        HashSet<string> displayedAbilityIds = null)
    {
        if (string.IsNullOrEmpty(unitId) || !IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return;
        var previewEntity = state.Definition.CreateEntity(config, seat, facing);
        if (!previewEntity.TryGetComponent<AbilityComponent>(out var abilities)) return;
        var origin = new GridSource(state, target, previewEntity);
        var rangeTiles = new HashSet<GridPosition>();
        var effectTiles = new HashSet<GridPosition>();
        var previewLines = new List<PreviewLine>();
        foreach (var ability in abilities.List)
        {
            if (excludedAbilityIds != null && excludedAbilityIds.Contains(ability.Id)) continue;
            var isSpellCast = config.IsSpell && !config.TargetsDeck && ability.Trigger == null;
            var isPlayedTrigger = ability.Trigger != null && ability.Trigger.On == GameEvent.Played;
            var isDelayedTurnTrigger = ability.Config.Delay > 0
                && ability.Trigger != null
                && (ability.Trigger.On == GameEvent.TurnEnd || ability.Trigger.On == GameEvent.TurnStart);
            if (ability.Config.Delay > 0)
            {
                if (!isSpellCast && !isPlayedTrigger && !isDelayedTurnTrigger) continue;
                var ignoredRange = new HashSet<GridPosition>();
                var ignoredEffects = new HashSet<GridPosition>();
                AddTriggeredEffectTiles(ability, origin, 0, ignoredRange, ignoredEffects, previewLines);
                continue;
            }
            if (!isSpellCast && !isPlayedTrigger) continue;
            var abilityRange = new HashSet<GridPosition>();
            var abilityEffects = new HashSet<GridPosition>();
            var abilityLines = new List<PreviewLine>();
            AddTriggeredEffectTiles(ability, origin, 0, abilityRange, abilityEffects, abilityLines);
            if (abilityRange.Count > 0 || abilityEffects.Count > 0 || abilityLines.Count > 0)
            {
                displayedAbilityIds?.Add(ability.Id);
                rangeTiles.UnionWith(abilityRange);
                effectTiles.UnionWith(abilityEffects);
                previewLines.AddRange(abilityLines);
            }
        }
        if (rangeTiles.Count > 0) highlights.Highlight(rangeTiles, HighlightType.EffectRange);
        if (effectTiles.Count > 0) highlights.Highlight(effectTiles, HighlightType.EffectArea);
        foreach (var line in previewLines) highlights.PreviewLine(line);
    }

    private void ShowOnMoveEffectArea(TargetingSnapshot snapshot)
    {
        var sourceEntity = snapshot.Source.Entity;
        if (sourceEntity == null || !sourceEntity.TryGetComponent<AbilityComponent>(out var abilities)) return;
        var displayed = _manager.DisplayedState;
        var moved = displayed.GetEntityByUid(sourceEntity.Uid);
        if (moved == null) return;
        if (moved.Position.Equals(snapshot.Source.Position)) return;
        var traversed = snapshot.Path is { Count: > 0 }
            ? snapshot.Path.Count
            : snapshot.Source.Position.StepsTo(moved.Position);
        var gridOrigin = new GridSource(_manager.GridState, moved.Position, moved);
        var rangeTiles = new HashSet<GridPosition>();
        var effectTiles = new HashSet<GridPosition>();
        var previewLines = new List<PreviewLine>();
        foreach (var ability in abilities.List)
        {
            if (ability.Trigger == null || ability.Trigger.On != GameEvent.Moved) continue;
            if (ability.Locked) continue;
            if (_hiddenTriggeredAbilityIds.Contains(ability.Id)) continue;
            var abilityRange = new HashSet<GridPosition>();
            var abilityEffects = new HashSet<GridPosition>();
            var abilityLines = new List<PreviewLine>();
            AddTriggeredEffectTiles(ability, gridOrigin, traversed, abilityRange, abilityEffects, abilityLines);
            if (abilityRange.Count > 0 || abilityEffects.Count > 0 || abilityLines.Count > 0)
            {
                _displayedAbilityIds.Add(ability.Id);
                rangeTiles.UnionWith(abilityRange);
                effectTiles.UnionWith(abilityEffects);
                previewLines.AddRange(abilityLines);
            }
        }
        if (rangeTiles.Count > 0) _highlights.Highlight(rangeTiles, HighlightType.EffectRange);
        if (effectTiles.Count > 0) _highlights.Highlight(effectTiles, HighlightType.EffectArea);
        foreach (var line in previewLines) _highlights.PreviewLine(line);
    }

    private void ShowPreviewedTreeFalls()
    {
        var falls = _manager.DisplayedState.FallDirections;
        if (falls.Count == 0) return;
        var fallTiles = new HashSet<GridPosition>();
        foreach (var kvp in falls)
        {
            var entity = _manager.GridState.GetEntityByUid(kvp.Key);
            if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            foreach (var ability in abilities.List)
            {
                if (ability.Effects == null) continue;
                foreach (var effect in ability.Effects)
                {
                    if (effect is TreeFallEffect treeFall)
                    {
                        treeFall.CollectFallTiles(_manager.GridState, entity.Position, kvp.Value, fallTiles);
                    }
                }
            }
        }
        if (fallTiles.Count > 0) _highlights.Highlight(fallTiles, HighlightType.EffectArea);
    }

    private static void AddTriggeredEffectTiles(Ability ability, GridSource origin, int distance,
                                                HashSet<GridPosition> rangeTiles, HashSet<GridPosition> effectTiles,
                                                List<PreviewLine> previewLines)
    {
        if (ability.Steps is { Count: > 0 })
        {
            EffectStep.CollectPreview(origin, ability.Steps, distance, rangeTiles, effectTiles, previewLines);
            return;
        }
        if (ability.EffectTarget != null)
        {
            if (ability.EffectTarget is SeekTargeting seek)
            {
                if (seek.Range != null)
                {
                    foreach (var pos in seek.GetRangeSteps(origin).GetPositions()) rangeTiles.Add(pos);
                }
                if (seek.Pick(origin) is { } picked) previewLines.Add(new PreviewLine(origin.Position, picked.Position));
            }
            var resolved = ability.EffectTarget.Resolve(origin, distance);
            if (ability.EffectTarget is ShapeTargeting shape && shape.DrawsProjectileLines)
                shape.AddPreviewLines(origin, resolved, previewLines);
            ability.CollectEffectPositions(origin, resolved, effectTiles, distance);
            return;
        }
        if (ability.Area != null)
        {
            foreach (var pos in ability.Area.GetGridSteps(origin).GetPositions()) effectTiles.Add(pos);
            return;
        }
        if (ability.Effects != null)
        {
            foreach (var effect in ability.Effects)
            {
                if (effect is BoulderEffect boulder) boulder.CollectPreview(origin, effectTiles, previewLines);
                else if (effect is SpreadDamageEffect spread) spread.CollectPreview(origin, effectTiles, previewLines);
                else if (effect is TreeFallEffect treeFall) treeFall.CollectPreview(origin, effectTiles);
            }
        }
        if (ability.Config.Auras != null)
        {
            foreach (var aura in ability.Config.Auras)
            {
                if (aura.EffectTarget == null) continue;
                var auraSteps = aura.EffectTarget.Resolve(origin, distance);
                foreach (var pos in auraSteps.GetPositions()) effectTiles.Add(pos);
            }
        }
    }

    public void ShowAbilityRangePreview(TargetingSnapshot snapshot)
    {
        if (!Enabled) return;
        _displayedAbilityIds.Clear();
        _displayedAbilityIds.Add(snapshot.Ability.Id);
        var targeting = snapshot.Ability.Targeting;
        _highlights.SetSelected(snapshot.Source.Position);
        _highlights.Clear();
        if (targeting == null)
        {
            var rangeTiles = new HashSet<GridPosition>();
            var effectTiles = new HashSet<GridPosition>();
            var previewLines = new List<PreviewLine>();
            AddTriggeredEffectTiles(snapshot.Ability, snapshot.Source, 0, rangeTiles, effectTiles, previewLines);
            foreach (var pos in snapshot.Selectable.GetPositions()) effectTiles.Add(pos);
            if (rangeTiles.Count > 0) _highlights.Highlight(rangeTiles, HighlightType.EffectRange);
            if (effectTiles.Count > 0) _highlights.Highlight(effectTiles, HighlightType.EffectArea);
            foreach (var line in previewLines) _highlights.PreviewLine(line);
            return;
        }
        _highlights.Highlight(snapshot.Selectable, HighlightType.PossibleTargets);
        _highlights.Highlight(snapshot.Valid, HighlightType.AvailableTargets);
    }

    public void Show(TargetingSnapshot snapshot)
    {
        if (!Enabled) return;
        _displayedAbilityIds.Clear();
        _displayedAbilityIds.Add(snapshot.Ability.Id);
        var targeting = snapshot.Ability.Targeting;
        _highlights.SetSelected(snapshot.Source.Position);
        _highlights.Clear();
        if (targeting == null)
        {
            _manager.ClearPreview();
            var rangeTiles = new HashSet<GridPosition>();
            var effectTiles = new HashSet<GridPosition>();
            var previewLines = new List<PreviewLine>();
            AddTriggeredEffectTiles(snapshot.Ability, snapshot.Source, 0, rangeTiles, effectTiles, previewLines);
            foreach (var pos in snapshot.Selectable.GetPositions()) effectTiles.Add(pos);
            if (rangeTiles.Count > 0) _highlights.Highlight(rangeTiles, HighlightType.EffectRange);
            if (effectTiles.Count > 0) _highlights.Highlight(effectTiles, HighlightType.EffectArea);
            foreach (var line in previewLines) _highlights.PreviewLine(line);
            return;
        }
        _highlights.Highlight(snapshot.Selectable, HighlightType.PossibleTargets);
        _highlights.Highlight(snapshot.Valid, HighlightType.AvailableTargets);
        if (snapshot.TargetCount == 0)
        {
            _manager.ClearPreview();
            if (snapshot.NextSteps != null)
            {
                var startFacing = snapshot.Source.Entity != null ? GridUtil.ToDirection(snapshot.Source.Entity.Facing) : (GridDirection?)null;
                _highlights.ShowSquareDirections(snapshot.Source.Position, snapshot.NextSteps, startFacing, SideOf(snapshot.Source.Entity));
            }
            return;
        }
        if (targeting.GetEffectSteps(snapshot.Source, snapshot.Targets.ToList(), out var area))
        {
            _highlights.Highlight(area, HighlightType.EffectArea);
        }
        if (snapshot.TargetCount != targeting.PickCount
            || !_manager.Preview(seat => AbilityCommand.From(seat, snapshot.Ability.Id, snapshot.Source.Position, snapshot.Targets,
                                                             snapshot.Path, autoEndTurn: false)))
        {
            _manager.ClearPreview();
            return;
        }
        if (snapshot.Ability.HasMoveEffect) ShowOnMoveEffectArea(snapshot);
        ShowPreviewedTreeFalls();
        _highlights.Highlight(new HashSet<GridPosition> { snapshot.LastTarget }, HighlightType.ConfirmTarget);
        if (snapshot.NextSteps != null)
        {
            var tip = snapshot.Path is { Count: > 0 } ? snapshot.Path[snapshot.Path.Count - 1] : snapshot.LastTarget;
            var moved = snapshot.Source.Entity != null ? _manager.DisplayedState.GetEntityByUid(snapshot.Source.Entity.Uid) : null;
            var tipFacing = moved != null ? GridUtil.ToDirection(moved.Facing) : (GridDirection?)null;
            _highlights.ShowSquareDirections(tip, snapshot.NextSteps, tipFacing, SideOf(moved ?? snapshot.Source.Entity));
        }
    }

    private int SideOf(Entity entity)
    {
        if (entity != null && entity.TryGetComponent<ControlComponent>(out var control))
            return control.PlayerController != 0 ? control.Side : 0;
        return _manager.GridState.Definition.SideOf(_manager.LocalSeat);
    }
}
