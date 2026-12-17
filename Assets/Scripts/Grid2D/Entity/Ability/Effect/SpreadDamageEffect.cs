using System.Collections.Generic;

public sealed class SpreadDamageEffect : AbilityEffect
{
    private static readonly (int dx, int dy)[] Directions =
    {
        (0, 1),
        (1, 0),
        (0, -1),
        (-1, 0)
    };

    public Value Amount { get; init; } = 1;
    public GridSelection StartShape { get; init; }
    public bool SpreadEntities { get; init; } = true;
    public TerrainType? SpreadTerrain { get; init; }
    public bool Area { get; init; } = true;

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Amount.TryGetRange(out min, out max);

    public SpreadDamageEffect() => Relation = Occupant.Self;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null || StartShape == null) return;
        var state = ctx.State;
        var visited = new HashSet<GridPosition>
        {
            ctx.Origin.Position
        };
        var queue = new Queue<GridPosition>();
        var targets = new HashSet<Entity>();

        var starts = StartShape.GetGridSteps(ctx.Origin);
        foreach (var pos in starts.GetPositions())
        {
            if (!CanSpread(state, pos, ctx.Source)) continue;
            if (!visited.Add(pos)) continue;
            queue.Enqueue(pos);
            if (state.TryGetEntity(pos, out var entity) && entity != ctx.Source) targets.Add(entity);
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var (dx, dy) in Directions)
            {
                var next = new GridPosition(state, (current.Dim2.x + dx, current.Dim2.y + dy));
                if (!next.IsValid() || !CanSpread(state, next, ctx.Source)) continue;
                if (!visited.Add(next)) continue;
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
            if (state.GetEntity(target.Position) != target) continue;
            damage.Apply(ctx.At(target.Position, target, ctx.Origin.Position.StepsTo(target.Position)));
        }
    }

    private bool CanSpread(GridState state, GridPosition pos, Entity source)
    {
        if (SpreadEntities && state.TryGetEntity(pos, out var entity) && entity != source) return true;
        if (SpreadTerrain.HasValue && state.TryGetTerrain(pos, out var terrain) && terrain == SpreadTerrain.Value) return true;
        return false;
    }
}
