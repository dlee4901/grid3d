using System;
using System.Collections.Generic;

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
    public int? SummonPlayer { get; init; }
    public string SummonUnitId { get; init; }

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
        return GetSelectableSteps(source, 0);
    }

    public GridSteps GetSelectableSteps(GridSource source, int distanceBonus)
    {
        if (SummonPlayer.HasValue)
        {
            var steps = new GridSteps();
            foreach (var position in source.Grid.GetSummonablePositions(SummonPlayer.Value))
            {
                steps.Add(new GridStep(position, GridDirection.All, 0));
            }
            return steps;
        }
        if (SelectableArea == null) return new GridSteps();
        return SelectableArea.GetGridSteps(source, distanceBonus);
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
}

public sealed class DirectionTargeting : ActionTargeting
{
    public static readonly DirectionTargeting SummonFacing = new();

    private readonly Func<GridSource, GridSteps> _stepArea;
    private readonly GridSteps _moveSelectable;
    private readonly IReadOnlyList<GridPosition> _movePath;

    private DirectionTargeting() { }

    private DirectionTargeting(Func<GridSource, GridSteps> stepArea, GridSteps moveSelectable, IReadOnlyList<GridPosition> movePath)
    {
        _stepArea = stepArea;
        _moveSelectable = moveSelectable;
        _movePath = movePath;
    }

    public static DirectionTargeting MoveTrace(Func<GridSource, GridSteps> stepArea, GridSteps selectable,
                                                 IReadOnlyList<GridPosition> path)
    {
        return new DirectionTargeting(stepArea, selectable, path);
    }

    public static DirectionTargeting MoveTrace(PositionTargeting move, GridSteps selectable,
                                                 IReadOnlyList<GridPosition> path)
    {
        return new DirectionTargeting(move.GetSelectableSteps, selectable, path);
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
            return CanStep(source, _stepArea, _moveSelectable, _movePath, target);
        }
        return TryGetFacing(source.Position, target, out var facing) && IsValidFacing(source.Position, facing);
    }

    public static (int x, int y) OffsetOf(GridDirectionFacing facing)
    {
        switch (facing)
        {
            case GridDirectionFacing.North:
                return (0, 1);
            case GridDirectionFacing.East:
                return (1, 0);
            case GridDirectionFacing.South:
                return (0, -1);
            case GridDirectionFacing.West:
                return (-1, 0);
            default:
                return (0, 1);
        }
    }

    public static GridDirection ToDirection(GridDirectionFacing facing)
    {
        return (GridDirection)((int)facing * 2);
    }

    public static GridPosition AdjacentOf(GridPosition position, GridDirectionFacing facing)
    {
        return position.Add(OffsetOf(facing));
    }

    public static bool IsValidFacing(GridPosition position, GridDirectionFacing facing)
    {
        return position.IsValid() && AdjacentOf(position, facing).IsValid();
    }

    public static bool TryGetFacing(GridPosition from, GridPosition to, out GridDirectionFacing facing)
    {
        var dx = to.Dim2.x - from.Dim2.x;
        var dy = to.Dim2.y - from.Dim2.y;
        if (dx == 0 && dy == 1)
        {
            facing = GridDirectionFacing.North;
            return true;
        }
        if (dx == 1 && dy == 0)
        {
            facing = GridDirectionFacing.East;
            return true;
        }
        if (dx == 0 && dy == -1)
        {
            facing = GridDirectionFacing.South;
            return true;
        }
        if (dx == -1 && dy == 0)
        {
            facing = GridDirectionFacing.West;
            return true;
        }
        facing = GridDirectionFacing.North;
        return false;
    }

    public static GridDirectionFacing DefaultFacing(GridPosition position, GridDirectionFacing preferred)
    {
        var order = new[]
        {
            preferred,
            (GridDirectionFacing)(((int)preferred + 2) % 4),
            (GridDirectionFacing)(((int)preferred + 1) % 4),
            (GridDirectionFacing)(((int)preferred + 3) % 4)
        };
        foreach (var candidate in order)
        {
            if (IsValidFacing(position, candidate)) return candidate;
        }
        return preferred;
    }

    public static GridSteps OrthogonalFacingSteps(GridPosition origin)
    {
        var steps = new GridSteps();
        for (var i = 0; i < 4; i++)
        {
            var facing = (GridDirectionFacing)i;
            var adjacent = AdjacentOf(origin, facing);
            if (!adjacent.IsValid()) continue;
            steps.Add(new GridStep(adjacent, ToDirection(facing), 1));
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
                               IReadOnlyList<GridPosition> path, GridPosition next)
    {
        if (path.Count >= Budget(selectable) || !selectable.Contains(next) || next.Equals(origin.Position)) return false;
        foreach (var position in path)
        {
            if (position.Equals(next)) return false;
        }
        var from = path.Count == 0 ? origin.Position : path[path.Count - 1];
        var adjacent = stepArea(new GridSource(origin.Grid, from, origin.Entity));
        return adjacent.GetShortestDistance(next) == 1;
    }

    public static bool IsValidPath(GridSource origin, Func<GridSource, GridSteps> stepArea, GridPosition target,
                                   IReadOnlyList<GridPosition> path)
    {
        if (path.Count == 0 || !path[path.Count - 1].Equals(target)) return false;
        var selectable = stepArea(origin);
        var traced = new List<GridPosition>();
        foreach (var next in path)
        {
            if (!CanStep(origin, stepArea, selectable, traced, next)) return false;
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
            if (!CanStep(origin, _stepArea, _moveSelectable, _movePath, position)) continue;
            next.Add(new GridStep(position, GridUtil.DirectionBetween(from, position), 1));
        }
        return next;
    }
}
