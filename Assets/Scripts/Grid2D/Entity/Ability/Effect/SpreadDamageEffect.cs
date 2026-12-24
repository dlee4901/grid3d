using System.Collections.Generic;

public sealed class SpreadDamageEffect : AbilityEffect
{
    public Value Amount { get; init; } = 1;
    public GridSelection StartShape { get; init; }
    public bool SpreadEntities { get; init; } = true;
    public TerrainType? SpreadTerrain { get; init; }
    public bool Area { get; init; } = true;

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Amount.TryGetRange(out min, out max);

    public SpreadDamageEffect() => Relation = Occupant.Self;

    public void CollectPreview(GridSource origin, HashSet<GridPosition> tiles, List<PreviewLine> previewLines = null)
    {
        if (origin.Entity == null || StartShape == null) return;
        var state = origin.Grid;
        var visited = new HashSet<GridPosition>
        {
            origin.Position
        };
        var queue = new Queue<GridPosition>();
        foreach (var pos in StartShape.GetGridSteps(origin).GetPositions())
        {
            tiles.Add(pos);
            if (!CanSpread(state, pos, origin.Entity)) continue;
            if (!visited.Add(pos)) continue;
            if (previewLines != null) previewLines.Add(new PreviewLine(origin.Position, pos));
            queue.Enqueue(pos);
        }
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var (dx, dy) in GridUtil.OrthogonalOffsets)
            {
                var next = new GridPosition(state, (current.Dim2.x + dx, current.Dim2.y + dy));
                if (!next.IsValid() || !CanSpread(state, next, origin.Entity)) continue;
                if (!visited.Add(next)) continue;
                if (previewLines != null) previewLines.Add(new PreviewLine(current, next));
                else tiles.Add(next);
                queue.Enqueue(next);
            }
        }
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null || StartShape == null) return;
        var state = ctx.State;
        var visited = new HashSet<GridPosition>
        {
            ctx.Origin.Position
        };
        var incoming = new Dictionary<GridPosition, GridDirection?>();
        var queue = new Queue<GridPosition>();
        var targets = new HashSet<Entity>();

        var starts = StartShape.GetGridSteps(ctx.Origin);
        foreach (var pos in starts.GetPositions())
        {
            if (!CanSpread(state, pos, ctx.Source)) continue;
            if (!visited.Add(pos)) continue;
            incoming[pos] = starts.GetStepDirection(pos);
            queue.Enqueue(pos);
            if (state.TryGetEntity(pos, out var entity) && entity != ctx.Source) targets.Add(entity);
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var (dx, dy) in GridUtil.OrthogonalOffsets)
            {
                var next = new GridPosition(state, (current.Dim2.x + dx, current.Dim2.y + dy));
                if (!next.IsValid() || !CanSpread(state, next, ctx.Source)) continue;
                if (!visited.Add(next)) continue;
                incoming[next] = GridUtil.DirectionOf(dx, dy);
                queue.Enqueue(next);
                if (state.TryGetEntity(next, out var entity) && entity != ctx.Source) targets.Add(entity);
            }
        }

        if (targets.Count == 0) return;
        var damage = new DamageEffect
        {
            Amount = Amount,
            Area = Area
        };
        foreach (var target in state.ResolutionOrder.GetOrderByPriority(targets))
        {
            if (!state.IsOnBoard(target)) continue;
            incoming.TryGetValue(target.Position, out var hitDirection);
            damage.Apply(ctx.At(target.Position, target, ctx.Origin.Position.StepsTo(target.Position), hitDirection));
        }
    }

    private bool CanSpread(GridState state, GridPosition pos, Entity source)
    {
        if (SpreadEntities && state.TryGetEntity(pos, out var entity) && entity.Uid != source.Uid) return true;
        if (SpreadTerrain.HasValue && state.TryGetTerrain(pos, out var terrain) && terrain == SpreadTerrain.Value) return true;
        return false;
    }
}
