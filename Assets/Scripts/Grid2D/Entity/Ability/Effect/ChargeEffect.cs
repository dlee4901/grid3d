using System;
using System.Collections.Generic;

public sealed class ChargeEffect : AbilityEffect
{
    public Value Distance { get; init; } = 2;
    public Value Damage { get; init; } = 2;
    public bool StripPositiveDefense { get; init; } = true;

    public ChargeEffect() => Relation = Occupant.Any;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var origin = ctx.Origin.Position;
        var dx = Math.Sign(ctx.Position.Dim2.x - origin.Dim2.x);
        var dy = Math.Sign(ctx.Position.Dim2.y - origin.Dim2.y);
        if (dx == 0 && dy == 0) return;

        var stepped = new List<GridPosition> { origin };
        var current = origin;
        for (var i = Distance.Eval(ctx); i > 0; i--)
        {
            var next = new GridPosition(ctx.State, (current.Dim2.x + dx, current.Dim2.y + dy));
            if (!ctx.State.IsTraversable(next, ctx.State.IsFlying(ctx.Source))) break;
            stepped.Add(next);
            current = next;
            if (!ctx.State.IsFlying(ctx.Source) && !ctx.State.IgnoresWater(ctx.Source) && ctx.State.IsWater(next)) break;
        }

        if (stepped.Count > 1)
        {
            var passed = stepped.Count > 2 ? stepped.GetRange(1, stepped.Count - 2) : null;
            ctx.State.ChangeEntityPosition(origin, current, passedThrough: passed);
        }

        var hitUids = new HashSet<int>();
        var damageEffect = new DamageEffect { Amount = Damage, Area = true };
        var hasDefenseConfig = IdRegistry<StatusConfig>.TryGet("Defense", out var defenseConfig);

        foreach (var tile in stepped)
        {
            for (var ox = -1; ox <= 1; ox++)
            for (var oy = -1; oy <= 1; oy++)
            {
                if (ox == 0 && oy == 0) continue;
                var pos = new GridPosition(ctx.State, (tile.Dim2.x + ox, tile.Dim2.y + oy));
                if (!pos.IsValid()) continue;
                var target = ctx.State.GetEntity(pos);
                if (target == null || !hitUids.Add(target.Uid)) continue;
                if ((Occupants.Of(ctx.Source, target) & Occupant.Enemy) == 0) continue;

                var targetCtx = ctx.At(pos, target, ctx.Source.Position.StepsTo(pos));
                damageEffect.Apply(targetCtx);
                if (!StripPositiveDefense || !hasDefenseConfig || !ctx.State.IsOnBoard(target)) continue;
                if (!target.TryGetComponent<StatusComponent>(out var statuses)) continue;
                var def = statuses.Find(defenseConfig)?.Count ?? 0;
                if (def > 0) ctx.State.ApplyStatus(target, defenseConfig, -def);
            }
        }
    }
}
