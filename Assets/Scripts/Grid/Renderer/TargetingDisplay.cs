using System.Collections.Generic;
using System.Linq;

public class TargetingDisplay
{
    private readonly GridManager _manager;
    private readonly HighlightRenderer _highlights;

    public bool Enabled { get; set; } = true;

    public TargetingDisplay(GridManager manager, HighlightRenderer highlights)
    {
        _manager = manager;
        _highlights = highlights;
    }

    public void ShowSources(GridPosition? selected, HashSet<GridPosition> available)
    {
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
        _manager.ClearPreview();
        _highlights.Clear();
        _highlights.SetSelected(null);
        if (!Enabled) return;
        if (summonable != null) _highlights.Highlight(summonable, HighlightType.AvailableTargets);
    }

    public void ShowSummonPreview(string unitId, GridPosition target, GridDirectionFacing facing, HashSet<GridPosition> summonable)
    {
        if (!Enabled) return;
        _highlights.SetSelected(null);
        _highlights.Clear();
        if (summonable != null) _highlights.Highlight(summonable, HighlightType.AvailableTargets);
        if (!_manager.Preview(seat => SummonUnitCommand.From(seat, unitId, target, facing)))
        {
            _manager.ClearPreview();
            return;
        }
        ShowSummonEffectArea(unitId, target, facing);
        _highlights.Highlight(new HashSet<GridPosition> { target }, HighlightType.ConfirmTarget);
        var facingSteps = DirectionTargeting.SummonFacing.GetSelectableSteps(new GridSource(_manager.GridState, target));
        var summonSide = _manager.GridState.Definition.SideOf(_manager.LocalSeat);
        _highlights.ShowSquareDirections(target, facingSteps, DirectionTargeting.ToDirection(facing), summonSide);
    }

    private void ShowSummonEffectArea(string unitId, GridPosition target, GridDirectionFacing facing)
    {
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return;
        var state = _manager.GridState;
        var previewEntity = state.Definition.CreateEntity(config, _manager.LocalSeat, facing);
        if (!previewEntity.TryGetComponent<AbilityComponent>(out var abilities)) return;
        var origin = new GridSource(state, target, previewEntity);
        var rangeTiles = new HashSet<GridPosition>();
        var effectTiles = new HashSet<GridPosition>();
        var seekLines = new List<(GridPosition From, GridPosition To)>();
        foreach (var ability in abilities.List)
        {
            if (ability.Trigger == null || ability.Trigger.On != GameEvent.Summoned) continue;
            AddTriggeredEffectTiles(ability, origin, 0, rangeTiles, effectTiles, seekLines);
        }
        if (rangeTiles.Count > 0) _highlights.Highlight(rangeTiles, HighlightType.EffectRange);
        if (effectTiles.Count > 0) _highlights.Highlight(effectTiles, HighlightType.EffectArea);
        foreach (var (from, to) in seekLines) _highlights.Line(from, to, HighlightType.EffectArea);
    }

    private void ShowOnMoveEffectArea(TargetingSnapshot snapshot)
    {
        var sourceEntity = snapshot.Source.Entity;
        if (sourceEntity == null || !sourceEntity.TryGetComponent<AbilityComponent>(out var abilities)) return;
        var moved = _manager.DisplayedState.GetEntityByUid(sourceEntity.Uid);
        if (moved == null) return;
        var traversed = snapshot.Path is { Count: > 0 }
            ? snapshot.Path.Count
            : snapshot.Source.Position.StepsTo(moved.Position);
        var gridOrigin = new GridSource(_manager.GridState, moved.Position, moved);
        var rangeTiles = new HashSet<GridPosition>();
        var effectTiles = new HashSet<GridPosition>();
        var seekLines = new List<(GridPosition From, GridPosition To)>();
        foreach (var ability in abilities.List)
        {
            if (ability.Trigger == null || ability.Trigger.On != GameEvent.Moved) continue;
            if (ability.Locked || ability.Cooldown > 0) continue;
            AddTriggeredEffectTiles(ability, gridOrigin, traversed, rangeTiles, effectTiles, seekLines);
        }
        if (rangeTiles.Count > 0) _highlights.Highlight(rangeTiles, HighlightType.EffectRange);
        if (effectTiles.Count > 0) _highlights.Highlight(effectTiles, HighlightType.EffectArea);
        foreach (var (from, to) in seekLines) _highlights.Line(from, to, HighlightType.EffectArea);
    }

    private static void AddTriggeredEffectTiles(Ability ability, GridSource origin, int distance,
                                                HashSet<GridPosition> rangeTiles, HashSet<GridPosition> effectTiles,
                                                List<(GridPosition From, GridPosition To)> previewLines)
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
                    foreach (var pos in seek.Range.GetGridSteps(origin).GetPositions()) rangeTiles.Add(pos);
                }
                if (seek.Pick(origin) is { } picked) previewLines.Add((origin.Position, picked.Position));
            }
            var resolved = ability.EffectTarget.Resolve(origin, distance);
            if (ability.EffectTarget is ShapeTargeting shape && shape.DrawsProjectileLines)
                shape.AddPreviewLines(origin, resolved, previewLines);
            foreach (var pos in resolved.GetPositions()) effectTiles.Add(pos);
            return;
        }
        if (ability.Area != null)
        {
            foreach (var pos in ability.Area.GetGridSteps(origin).GetPositions()) effectTiles.Add(pos);
            return;
        }
        foreach (var effect in ability.Effects)
        {
            if (effect is BoulderEffect boulder) boulder.CollectPreview(origin, effectTiles, previewLines);
            else if (effect is SpreadDamageEffect spread) spread.CollectPreview(origin, effectTiles, previewLines);
        }
    }

    public void Show(TargetingSnapshot snapshot)
    {
        if (!Enabled) return;
        var targeting = snapshot.Ability.Targeting;
        _highlights.SetSelected(snapshot.Source.Position);
        _highlights.Clear();
        if (targeting == null)
        {
            _manager.ClearPreview();
            _highlights.Highlight(snapshot.Selectable, HighlightType.EffectArea);
            return;
        }
        _highlights.Highlight(snapshot.Selectable, HighlightType.PossibleTargets);
        _highlights.Highlight(snapshot.Valid, HighlightType.AvailableTargets);
        var prior = snapshot.TargetCount >= targeting.PickCount
            ? snapshot.Targets.Take(snapshot.TargetCount - 1).ToList()
            : snapshot.Targets;
        if (targeting.IsDirectionStage(prior))
        {
            var directionOrigin = prior.Count > 0 ? prior[prior.Count - 1] : snapshot.Source.Position;
            _highlights.ShowSquareDirections(directionOrigin, snapshot.Valid);
        }
        if (snapshot.TargetCount == 0)
        {
            _manager.ClearPreview();
            if (snapshot.NextSteps != null)
            {
                var startFacing = snapshot.Source.Entity != null ? DirectionTargeting.ToDirection(snapshot.Source.Entity.Facing) : (GridDirection?)null;
                _highlights.ShowSquareDirections(snapshot.Source.Position, snapshot.NextSteps, startFacing, SideOf(snapshot.Source.Entity));
            }
            return;
        }
        if (targeting.GetEffectSteps(snapshot.Source, snapshot.Targets.ToList(), out var area))
        {
            if (targeting is DirectionTargetingOld { MaxHits: > 0 }) ShowProjectiles(snapshot.Source.Position, area);
            else _highlights.Highlight(area, HighlightType.EffectArea);
        }
        if (snapshot.TargetCount != targeting.PickCount
            || !_manager.Preview(seat => AbilityCommand.From(seat, snapshot.Ability.Id, snapshot.Source.Position, snapshot.Targets,
                                                             snapshot.Path, autoEndTurn: _manager.AutoEndTurn)))
        {
            _manager.ClearPreview();
            return;
        }
        if (snapshot.Ability.HasMoveEffect) ShowOnMoveEffectArea(snapshot);
        _highlights.Highlight(new HashSet<GridPosition> { snapshot.LastTarget }, HighlightType.ConfirmTarget);
        if (snapshot.NextSteps != null)
        {
            var tip = snapshot.Path is { Count: > 0 } ? snapshot.Path[snapshot.Path.Count - 1] : snapshot.LastTarget;
            var moved = snapshot.Source.Entity != null ? _manager.DisplayedState.GetEntityByUid(snapshot.Source.Entity.Uid) : null;
            var tipFacing = moved != null ? DirectionTargeting.ToDirection(moved.Facing) : (GridDirection?)null;
            _highlights.ShowSquareDirections(tip, snapshot.NextSteps, tipFacing, SideOf(moved ?? snapshot.Source.Entity));
        }
    }

    private int SideOf(Entity entity)
    {
        if (entity != null && entity.TryGetComponent<ControlComponent>(out var control))
            return control.PlayerController != 0 ? control.Side : 0;
        return _manager.GridState.Definition.SideOf(_manager.LocalSeat);
    }

    private void ShowProjectiles(GridPosition source, GridSteps steps)
    {
        for (var group = 0; group < steps.GroupCount; group++)
        {
            foreach (var ray in steps.GetSteps(group).GroupBy(step => step.Direction))
            {
                var impact = ray.OrderBy(step => step.Distance).Last().Position;
                _highlights.Highlight(new HashSet<GridPosition> { impact }, HighlightType.EffectArea);
                _highlights.Projectile(source, impact);
            }
        }
    }
}
