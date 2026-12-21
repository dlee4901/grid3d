using System.Collections.Generic;

public sealed class MoveTowardsCoreEffect : AbilityEffect
{
    public int Steps { get; init; } = 2;

    public MoveTowardsCoreEffect() => Relation = Occupant.Self;

    internal override void Apply(in EffectContext ctx)
    {
        var source = ctx.Source;
        var state = ctx.State;
        if (source == null || !state.IsOnBoard(source) || Steps <= 0) return;
        if (StatusComponent.IsMoveLocked(source)) return;

        var core = FindEnemyCore(state, source);
        if (core == null) return;

        var start = source.Position;
        var goal = core.Position;
        if (start.StepsTo(goal) <= 1) return;

        var flying = state.IsFlying(source);
        var ignoresWater = flying || state.IgnoresWater(source);
        var path = FindShortestPath(state, start, goal, flying, ignoresWater);
        if (path == null || path.Count == 0) return;

        var from = start;
        var moved = 0;
        var limit = path.Count < Steps ? path.Count : Steps;
        for (var i = 0; i < limit; i++)
        {
            var next = path[i];
            if (!state.ChangeEntityPosition(from, next, flying: flying)) break;
            UpdateFacing(state, source, from, next);
            moved++;
            from = next;
            if (!state.IsOnBoard(source)) break;
            if (!ignoresWater && state.IsWater(next)) break;
        }

        if (moved > 0 && state.IsOnBoard(source))
        {
            state.Triggers.Emit(new TriggerEvent(GameEvent.Moved, source, distance: moved));
        }
    }

    private static Entity FindEnemyCore(GridState state, Entity source)
    {
        Entity best = null;
        var bestDistance = int.MaxValue;
        foreach (var entity in state.ResolutionOrder.Entities)
        {
            if (entity.Id != "Core") continue;
            if (Occupants.Between(source, entity) != Occupant.Enemy) continue;
            var dist = source.Position.StepsTo(entity.Position);
            if (best == null || dist < bestDistance || (dist == bestDistance && entity.Position.Dim1 < best.Position.Dim1))
            {
                best = entity;
                bestDistance = dist;
            }
        }
        return best;
    }

    private static List<GridPosition> FindShortestPath(GridState state, GridPosition start, GridPosition goal,
                                                       bool flying, bool ignoresWater)
    {
        var parent = new Dictionary<GridPosition, GridPosition>();
        var depth = new Dictionary<GridPosition, int>
        {
            [start] = 0
        };
        var queue = new Queue<GridPosition>();
        queue.Enqueue(start);

        GridPosition? goalAdjacent = null;
        GridPosition? fallback = null;
        var fallbackGoalDist = start.StepsTo(goal);
        var fallbackDepth = int.MaxValue;

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var currentDepth = depth[current];
            foreach (var (dx, dy) in GridUtil.OrthogonalOffsets)
            {
                var next = new GridPosition(state, (current.Dim2.x + dx, current.Dim2.y + dy));
                if (!next.IsValid()) continue;
                if (next.Equals(goal))
                {
                    goalAdjacent = current;
                    break;
                }
                if (!ignoresWater && state.IsWater(current) && !state.IsWater(next)) continue;
                if (!state.IsTraversable(next, flying) || depth.ContainsKey(next)) continue;
                var nextDepth = currentDepth + 1;
                parent[next] = current;
                depth[next] = nextDepth;
                queue.Enqueue(next);

                var distToGoal = next.StepsTo(goal);
                var better = distToGoal < fallbackGoalDist
                             || (distToGoal == fallbackGoalDist && nextDepth < fallbackDepth)
                             || (distToGoal == fallbackGoalDist && nextDepth == fallbackDepth
                                 && (!fallback.HasValue || next.Dim1 < fallback.Value.Dim1));
                if (better)
                {
                    fallback = next;
                    fallbackGoalDist = distToGoal;
                    fallbackDepth = nextDepth;
                }
            }
            if (goalAdjacent.HasValue) break;
        }

        var target = goalAdjacent ?? fallback;
        if (!target.HasValue || target.Value.Equals(start)) return null;

        var path = new List<GridPosition>();
        var cursor = target.Value;
        while (!cursor.Equals(start))
        {
            path.Add(cursor);
            cursor = parent[cursor];
        }
        path.Reverse();
        return path;
    }

    private static void UpdateFacing(GridState state, Entity source, GridPosition from, GridPosition to)
    {
        if (!state.Definition.RosterMode || !state.IsOnBoard(source)) return;
        var dx = to.Dim2.x - from.Dim2.x;
        var dy = to.Dim2.y - from.Dim2.y;
        if (dx != 0 && dy != 0) return;
        if (dx == 0 && dy > 0) source.SetFacing(GridDirectionFacing.North);
        else if (dx == 0 && dy < 0) source.SetFacing(GridDirectionFacing.South);
        else if (dx > 0 && dy == 0) source.SetFacing(GridDirectionFacing.East);
        else if (dx < 0 && dy == 0) source.SetFacing(GridDirectionFacing.West);
    }
}
