using System;
using System.Collections.Generic;
using System.Linq;

public abstract class ActionTargeting
{
    public abstract GridSteps GetSelectableSteps(GridSource source);

    public virtual bool CanSelect(GridSource source, GridPosition target)
    {
        return GetSelectableSteps(source).Contains(target);
    }
}

public sealed class PositionTargeting : ActionTargeting
{
    public GridSelection SelectableArea { get; init; }
    public GridSelection EffectArea { get; init; }
    public Value DistanceBonus { get; init; }
    public int Targets { get; init; } = 1;
    public bool Distinct { get; init; } = true;
    public int? SummonPlayer { get; init; }
    public string SummonUnitId { get; init; }

    public int PickCount => Targets;

    public static PositionTargeting Move(GridSelection selectableArea)
    {
        return new PositionTargeting
        {
            SelectableArea = selectableArea
        };
    }

    public static PositionTargeting Summon(int player, string unitId = null)
    {
        return new PositionTargeting
        {
            SummonPlayer = player,
            SummonUnitId = unitId
        };
    }

    public override GridSteps GetSelectableSteps(GridSource source)
    {
        var bonus = 0;
        if (DistanceBonus != null && source.Entity != null)
        {
            bonus = DistanceBonus.Eval(new EffectContext(source, null));
        }
        return GetSelectableSteps(source, bonus);
    }

    public GridSteps GetSelectableSteps(GridSource source, int distanceBonus)
    {
        if (SummonPlayer.HasValue)
        {
            var steps = new GridSteps();
            foreach (var position in source.Grid.GetSummonablePositions(SummonPlayer.Value, SummonUnitId))
            {
                steps.Add(new GridStep(position, GridDirection.All, 0));
            }
            return steps;
        }
        if (SelectableArea == null) return new GridSteps();
        var selectable = SelectableArea.GetGridSteps(source, distanceBonus);
        if (source.Entity == null || (SelectableArea.Selectable & Occupant.Empty) != 0) return selectable;
        var filtered = new GridSteps();
        foreach (var step in selectable.GetSteps())
        {
            var target = source.Grid.GetEntity(step.Position);
            if (target != null && source.Grid.IsUntargetableBy(target, source.Entity)) continue;
            filtered.Add(step);
        }
        return filtered;
    }

    public override bool CanSelect(GridSource source, GridPosition target)
    {
        if (SummonPlayer.HasValue)
        {
            if (string.IsNullOrEmpty(SummonUnitId))
            {
                return source.Grid.GetSummonablePositions(SummonPlayer.Value).Contains(target);
            }
            return source.Grid.CanSummon(SummonPlayer.Value, SummonUnitId, target);
        }
        return base.CanSelect(source, target);
    }

    public bool GetEffectSteps(GridSource source, GridPosition target, out GridSteps steps)
    {
        return GetEffectSteps(source, new List<GridPosition> { target }, out steps);
    }

    public bool GetEffectSteps(GridSource source, List<GridPosition> targets, out GridSteps steps)
    {
        steps = new GridSteps();
        if (targets.Count != Targets) return false;
        if (Distinct && targets.Distinct().Count() != targets.Count) return false;
        var selectableSteps = GetSelectableSteps(source);
        for (var i = 0; i < Targets; i++)
        {
            if (!selectableSteps.Contains(targets[i])) return false;
            AddPickArea(steps, source, targets[i], i);
        }
        return true;
    }

    public bool GetPickSteps(GridSource source, GridPosition target, out GridSteps steps)
    {
        steps = new GridSteps();
        if (!GetSelectableSteps(source).Contains(target)) return false;
        AddPickArea(steps, source, target, 0);
        return true;
    }

    private void AddPickArea(GridSteps steps, GridSource source, GridPosition target, int index)
    {
        if (EffectArea == null) steps.Add(new GridStep(target, GridDirection.All, 0), index);
        else steps.Add(EffectArea.GetGridSteps(new GridSource(source.Grid, target, source.Entity)), index);
    }
}

public sealed class DirectionTargeting : ActionTargeting
{
    public static readonly DirectionTargeting SummonFacing = new();

    private readonly Func<GridSource, GridSteps> _stepArea;
    private readonly GridSteps _moveSelectable;
    private readonly IReadOnlyList<GridPosition> _movePath;
    private readonly Func<GridPosition, GridPosition, bool> _blocksTransition;

    private DirectionTargeting() { }

    private DirectionTargeting(Func<GridSource, GridSteps> stepArea, GridSteps moveSelectable,
                               IReadOnlyList<GridPosition> movePath, Func<GridPosition, GridPosition, bool> blocksTransition = null)
    {
        _stepArea = stepArea;
        _moveSelectable = moveSelectable;
        _movePath = movePath;
        _blocksTransition = blocksTransition;
    }

    public static DirectionTargeting MoveTrace(Func<GridSource, GridSteps> stepArea, GridSteps selectable,
                                                 IReadOnlyList<GridPosition> path, Func<GridPosition, GridPosition, bool> blocksTransition = null)
    {
        return new DirectionTargeting(stepArea, selectable, path, blocksTransition);
    }

    public static DirectionTargeting MoveTrace(PositionTargeting move, GridSteps selectable,
                                                 IReadOnlyList<GridPosition> path, Func<GridPosition, GridPosition, bool> blocksTransition = null)
    {
        return new DirectionTargeting(move.GetSelectableSteps, selectable, path, blocksTransition);
    }

    public override GridSteps GetSelectableSteps(GridSource source)
    {
        if (_stepArea != null) return NextMoveSteps(source);
        return OrthogonalFacingSteps(source.Position);
    }

    public override bool CanSelect(GridSource source, GridPosition target)
    {
        if (_stepArea != null)
        {
            return CanStep(source, _stepArea, _moveSelectable, _movePath, target, _blocksTransition);
        }
        return GridUtil.TryGetFacing(source.Position, target, out var facing) && GridUtil.IsValidFacing(source.Position, facing);
    }

    public static GridSteps OrthogonalFacingSteps(GridPosition origin)
    {
        var steps = new GridSteps();
        for (var i = 0; i < 4; i++)
        {
            var facing = (GridDirectionFacing)i;
            var adjacent = GridUtil.AdjacentOf(origin, facing);
            if (!adjacent.IsValid()) continue;
            steps.Add(new GridStep(adjacent, GridUtil.ToDirection(facing), 1));
        }
        return steps;
    }

    public static int Budget(GridSteps selectable)
    {
        var budget = 0;
        foreach (var position in selectable.GetPositions())
        {
            var distance = selectable.GetShortestDistance(position);
            if (distance > budget) budget = distance;
        }
        return budget;
    }

    public static bool CanStep(GridSource origin, Func<GridSource, GridSteps> stepArea, GridSteps selectable,
                               IReadOnlyList<GridPosition> path, GridPosition next, Func<GridPosition, GridPosition, bool> blocksTransition = null)
    {
        if (path.Count >= Budget(selectable) || !selectable.Contains(next) || next.Equals(origin.Position)) return false;
        foreach (var position in path)
        {
            if (position.Equals(next)) return false;
        }
        var from = path.Count == 0 ? origin.Position : path[path.Count - 1];
        if (path.Count > 0 && blocksTransition != null && blocksTransition(from, next)) return false;
        var adjacent = stepArea(new GridSource(origin.Grid, from, origin.Entity));
        return adjacent.GetShortestDistance(next) == 1;
    }

    public static bool IsValidPath(GridSource origin, Func<GridSource, GridSteps> stepArea, GridPosition target,
                                   IReadOnlyList<GridPosition> path, Func<GridPosition, GridPosition, bool> blocksTransition = null)
    {
        if (path.Count == 0 || !path[path.Count - 1].Equals(target)) return false;
        var selectable = stepArea(origin);
        var traced = new List<GridPosition>();
        foreach (var next in path)
        {
            if (!CanStep(origin, stepArea, selectable, traced, next, blocksTransition)) return false;
            traced.Add(next);
        }
        return true;
    }

    private GridSteps NextMoveSteps(GridSource origin)
    {
        var next = new GridSteps();
        var from = _movePath.Count == 0 ? origin.Position : _movePath[_movePath.Count - 1];
        foreach (var position in _moveSelectable.GetPositions())
        {
            if (!CanStep(origin, _stepArea, _moveSelectable, _movePath, position, _blocksTransition)) continue;
            next.Add(new GridStep(position, GridUtil.DirectionBetween(from, position), 1));
        }
        return next;
    }
}
