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

    public void ShowSummonPreview(string unitId, GridPosition target, HashSet<GridPosition> summonable)
    {
        if (!Enabled) return;
        _highlights.SetSelected(null);
        _highlights.Clear();
        if (summonable != null) _highlights.Highlight(summonable, HighlightType.AvailableTargets);
        if (!_manager.Preview(seat => SummonUnitCommand.From(seat, unitId, target)))
        {
            _manager.ClearPreview();
            return;
        }
        _highlights.Highlight(new HashSet<GridPosition> { target }, HighlightType.ConfirmTarget);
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
            if (targeting is DirectionTargeting { MaxHits: > 0 }) ShowProjectiles(snapshot.Source.Position, area);
            else _highlights.Highlight(area, HighlightType.EffectArea);
        }
        if (snapshot.TargetCount != targeting.PickCount
            || !_manager.Preview(seat => AbilityCommand.From(seat, snapshot.Ability.Id, snapshot.Source.Position, snapshot.Targets,
                                                             snapshot.Path, autoEndTurn: _manager.AutoEndTurn)))
        {
            _manager.ClearPreview();
            return;
        }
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
