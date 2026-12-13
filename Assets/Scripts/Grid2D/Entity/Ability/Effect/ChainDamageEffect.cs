using System.Collections.Generic;

public sealed class ChainDamageEffect : AbilityEffect
{
    private static readonly (int dx, int dy)[] Directions =
    {
        (0, 1),
        (1, 0),
        (0, -1),
        (-1, 0)
    };

    public Value Amount { get; init; } = 2;

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Amount.TryGetRange(out min, out max);

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null) return;
        var visited = new HashSet<int> { ctx.Target.Uid };
        if (ctx.Source != null) visited.Add(ctx.Source.Uid);

        var queue = new Queue<Entity>();
        queue.Enqueue(ctx.Target);
        var damageEffect = new DamageEffect { Amount = Amount, Area = true };

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var pos = current.Position;
            foreach (var (dx, dy) in Directions)
            {
                var nextPos = new GridPosition(ctx.State, (pos.Dim2.x + dx, pos.Dim2.y + dy));
                if (!nextPos.IsValid()) continue;
                var neighbor = ctx.State.GetEntity(nextPos);
                if (neighbor == null || !visited.Add(neighbor.Uid)) continue;
                queue.Enqueue(neighbor);
            }
            if (ctx.State.GetEntity(pos) == current) damageEffect.Apply(ctx.At(pos, current, ctx.Source.Position.StepsTo(pos)));
        }
    }
}
