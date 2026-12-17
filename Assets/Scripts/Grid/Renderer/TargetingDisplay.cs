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
        var selectedAdjacent = DirectionTargeting.AdjacentOf(target, facing);
        _highlights.DirectionChevrons(facingSteps, selectedAdjacent);
    }

    public void ShowSummonDrag(string unitId, GridPosition? hovered, GridDirectionFacing facing, HashSet<GridPosition> summonable)
    {
        if (!Enabled) return;
        _highlights.SetSelected(null);
        _highlights.Clear();
        if (summonable != null) _highlights.Highlight(summonable, HighlightType.AvailableTargets);
        if (hovered is not { } target || !_manager.Preview(seat => SummonUnitCommand.From(seat, unitId, target, facing)))
        {
            _manager.ClearPreview();
            _manager.Renderer.Entities.HideModel(null);
            return;
        }
        _manager.Renderer.Entities.HideModel(target);
        ShowSummonEffectArea(unitId, target, facing);
        _highlights.Highlight(new HashSet<GridPosition> { target }, HighlightType.ConfirmTarget);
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
        foreach (var ability in abilities.List)
        {
            if (ability.Trigger == null || ability.Trigger.On != GameEvent.Summoned) continue;
            AddTriggeredEffectTiles(ability, origin, 0, rangeTiles, effectTiles);
        }
        if (rangeTiles.Count > 0) _highlights.Highlight(rangeTiles, HighlightType.EffectRange);
        if (effectTiles.Count > 0) _highlights.Highlight(effectTiles, HighlightType.EffectArea);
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
        foreach (var ability in abilities.List)
        {
            if (ability.Trigger == null || ability.Trigger.On != GameEvent.Moved) continue;
            if (ability.Locked || ability.Cooldown > 0) continue;
            AddTriggeredEffectTiles(ability, gridOrigin, traversed, rangeTiles, effectTiles);
        }
        if (rangeTiles.Count > 0) _highlights.Highlight(rangeTiles, HighlightType.EffectRange);
        if (effectTiles.Count > 0) _highlights.Highlight(effectTiles, HighlightType.EffectArea);
    }

    private static void AddTriggeredEffectTiles(Ability ability, GridSource origin, int distance,
                                                HashSet<GridPosition> rangeTiles, HashSet<GridPosition> effectTiles)
    {
        if (ability.EffectTarget != null)
        {
            if (ability.EffectTarget is SeekTargeting seek && seek.Range != null)
            {
                foreach (var pos in seek.Range.GetGridSteps(origin).GetPositions()) rangeTiles.Add(pos);
            }
            foreach (var pos in ability.EffectTarget.Resolve(origin, distance).GetPositions()) effectTiles.Add(pos);
            return;
        }
        if (ability.Area != null)
        {
            foreach (var pos in ability.Area.GetGridSteps(origin).GetPositions()) effectTiles.Add(pos);
            return;
        }
        foreach (var effect in ability.Effects)
        {
            if (effect is BoulderEffect boulder) AddBoulderTiles(origin, boulder, effectTiles);
            else if (effect is SpreadDamageEffect spread) AddSpreadTiles(origin, spread, effectTiles);
        }
    }

    private static void AddBoulderTiles(GridSource origin, BoulderEffect boulder, HashSet<GridPosition> tiles)
    {
        if (origin.Entity == null) return;
        var (dx, dy) = origin.Entity.Facing switch
        {
            GridDirectionFacing.North => (0, 1),
            GridDirectionFacing.East => (1, 0),
            GridDirectionFacing.South => (0, -1),
            _ => (-1, 0)
        };
        var state = origin.Grid;
        for (var i = 1; i <= boulder.Range; i++)
        {
            var next = new GridPosition(state, (origin.Position.Dim2.x + dx * i, origin.Position.Dim2.y + dy * i));
            if (!next.IsValid()) break;
            tiles.Add(next);
            if (state.TryGetEntity(next, out var hit) && hit.Uid != origin.Entity.Uid) break;
        }
    }

    private static void AddSpreadTiles(GridSource origin, SpreadDamageEffect spread, HashSet<GridPosition> tiles)
    {
        if (origin.Entity == null || spread.StartShape == null) return;
        var state = origin.Grid;
        var visited = new HashSet<GridPosition> { origin.Position };
        var queue = new Queue<GridPosition>();
        foreach (var pos in spread.StartShape.GetGridSteps(origin).GetPositions())
        {
            tiles.Add(pos);
            if (!CanSpreadPreview(state, pos, spread, origin.Entity.Uid)) continue;
            if (visited.Add(pos)) queue.Enqueue(pos);
        }
        (int dx, int dy)[] dirs = { (0, 1), (1, 0), (0, -1), (-1, 0) };
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var (dx, dy) in dirs)
            {
                var next = new GridPosition(state, (current.Dim2.x + dx, current.Dim2.y + dy));
                if (!next.IsValid() || !CanSpreadPreview(state, next, spread, origin.Entity.Uid)) continue;
                if (!visited.Add(next)) continue;
                tiles.Add(next);
                queue.Enqueue(next);
            }
        }
    }

    private static bool CanSpreadPreview(GridState state, GridPosition pos, SpreadDamageEffect spread, int sourceUid)
    {
        if (spread.SpreadEntities && state.TryGetEntity(pos, out var entity) && entity.Uid != sourceUid) return true;
        if (spread.SpreadTerrain.HasValue && state.TryGetTerrain(pos, out var terrain) && terrain == spread.SpreadTerrain.Value) return true;
        return false;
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
        if (targeting.IsDirectionStage(prior)) _highlights.DirectionChevrons(snapshot.Valid);
        if (snapshot.NextSteps != null) _highlights.DirectionChevrons(snapshot.NextSteps);
        if (snapshot.TargetCount == 0)
        {
            _manager.ClearPreview();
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
