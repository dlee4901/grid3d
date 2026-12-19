using System;
using System.Collections.Generic;

public static class MovePath
{
    public static bool CanTrace(Ability ability)
    {
        if (ability.Targeting is not { Targets: 1 }) return false;
        foreach (var effect in ability.Effects)
        {
            if (effect is MoveEffect { Teleport: false }) return true;
        }
        return false;
    }

    public static int Budget(GridSteps selectable)
    {
        return DirectionTargeting.Budget(selectable);
    }

    public static bool CanStep(GridSource origin, Ability ability, GridSteps selectable, IReadOnlyList<GridPosition> path, GridPosition next)
    {
        return DirectionTargeting.CanStep(origin, ability.Targeting.GetSelectableSteps, selectable, path, next, WaterStopPredicate(origin, ability));
    }

    public static GridSteps NextSteps(GridSource origin, Ability ability, GridSteps selectable, IReadOnlyList<GridPosition> path)
    {
        return DirectionTargeting.MoveTrace(ability.Targeting.GetSelectableSteps, selectable, path, WaterStopPredicate(origin, ability)).GetSelectableSteps(origin);
    }

    public static bool IsValid(GridSource origin, Ability ability, GridPosition target, IReadOnlyList<GridPosition> path)
    {
        if (!CanTrace(ability)) return false;
        return DirectionTargeting.IsValidPath(origin, ability.Targeting.GetSelectableSteps, target, path, WaterStopPredicate(origin, ability));
    }

    public static List<GridPosition> ExtendFromTraced(GridSource origin, Ability ability, GridSteps selectable,
                                                      IReadOnlyList<GridPosition> currentPath, GridPosition target)
    {
        if (currentPath == null || currentPath.Count == 0 || !selectable.Contains(target)) return null;
        for (var i = 0; i < currentPath.Count; i++)
        {
            if (currentPath[i].Equals(target))
            {
                var truncated = new List<GridPosition>(i + 1);
                for (var j = 0; j <= i; j++) truncated.Add(currentPath[j]);
                return truncated;
            }
        }
        var budget = Budget(selectable);
        var stopsAt = WaterStopPredicate(origin, ability);
        List<GridPosition> best = null;
        var bestExtension = int.MaxValue;
        for (var i = currentPath.Count - 1; i >= 0; i--)
        {
            if (stopsAt != null && stopsAt(currentPath[i])) continue;
            var remaining = budget - (i + 1);
            if (remaining <= 0) continue;
            var extension = ShortestExtension(origin, ability, selectable, currentPath, i, target, remaining, stopsAt);
            if (extension == null || extension.Count >= bestExtension) continue;
            bestExtension = extension.Count;
            best = new List<GridPosition>(i + 1 + extension.Count);
            for (var j = 0; j <= i; j++) best.Add(currentPath[j]);
            best.AddRange(extension);
            if (bestExtension == 1) break;
        }
        return best;
    }

    private static Func<GridPosition, bool> WaterStopPredicate(GridSource origin, Ability ability)
    {
        if (!IsGroundMove(ability)) return null;
        if (origin.Entity != null && (origin.Grid.IsFlying(origin.Entity) || origin.Grid.IgnoresWater(origin.Entity))) return null;
        if (origin.Grid.IsWater(origin.Position)) return _ => true;
        return pos => origin.Grid.IsWater(pos);
    }

    private static bool IsGroundMove(Ability ability)
    {
        var traversals = ability.Targeting?.SelectableArea?.Traversals;
        if (traversals == null) return false;
        for (var i = 0; i < traversals.Count; i++)
        {
            if (traversals[i].GroundMove) return true;
        }
        return false;
    }

    private static List<GridPosition> ShortestExtension(GridSource origin, Ability ability, GridSteps selectable,
                                                        IReadOnlyList<GridPosition> currentPath, int prefixEnd,
                                                        GridPosition target, int maxSteps, Func<GridPosition, bool> stopsAt)
    {
        var start = currentPath[prefixEnd];
        var blocked = new HashSet<GridPosition> { origin.Position };
        for (var i = 0; i <= prefixEnd; i++) blocked.Add(currentPath[i]);
        var parent = new Dictionary<GridPosition, GridPosition>();
        var depth = new Dictionary<GridPosition, int> { [start] = 0 };
        var queue = new Queue<GridPosition>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var d = depth[current];
            if (d >= maxSteps) continue;
            if (d > 0 && stopsAt != null && stopsAt(current)) continue;
            var adjacent = ability.Targeting.GetSelectableSteps(new GridSource(origin.Grid, current, origin.Entity));
            foreach (var next in adjacent.GetPositions())
            {
                if (adjacent.GetShortestDistance(next) != 1) continue;
                if (!selectable.Contains(next) || blocked.Contains(next) || depth.ContainsKey(next)) continue;
                parent[next] = current;
                depth[next] = d + 1;
                if (next.Equals(target))
                {
                    var result = new List<GridPosition>();
                    var cur = target;
                    while (!cur.Equals(start))
                    {
                        result.Add(cur);
                        cur = parent[cur];
                    }
                    result.Reverse();
                    return result;
                }
                if (stopsAt != null && stopsAt(next)) continue;
                queue.Enqueue(next);
            }
        }
        return null;
    }
}
