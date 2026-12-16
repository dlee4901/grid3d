using System;
using System.Collections.Generic;

public sealed class DashCutEffect : AbilityEffect
{
    public Value Damage { get; init; } = 3;
    public bool IgnoreDefense { get; init; } = true;

    public DashCutEffect() => Relation = Occupant.Empty;

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max)
    {
        return Damage.TryGetRange(out min, out max);
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var origin = ctx.Origin.Position;
        var destination = ctx.Position;
        var dx = Math.Sign(destination.Dim2.x - origin.Dim2.x);
        var dy = Math.Sign(destination.Dim2.y - origin.Dim2.y);
        if (dx == 0 && dy == 0) return;
        if (!ctx.State.IsTraversable(destination)) return;

        var passed = new List<GridPosition>();
        var targets = new List<(GridPosition Pos, Entity Entity, int Dist)>();
        var x = origin.Dim2.x + dx;
        var y = origin.Dim2.y + dy;
        var step = 1;
        while (x != destination.Dim2.x || y != destination.Dim2.y)
        {
            var pos = new GridPosition(ctx.State, (x, y));
            if (!pos.IsValid()) return;
            passed.Add(pos);
            if (ctx.State.TryGetEntity(pos, out var entity) && entity != ctx.Source)
            {
                targets.Add((pos, entity, step));
            }
            x += dx;
            y += dy;
            step++;
        }

        ctx.State.ChangeEntityPosition(origin, destination, passedThrough: passed.Count > 0 ? passed : null);

        var damageEffect = new DamageEffect
        {
            Amount = Damage,
            Area = true,
            IgnoreDefense = IgnoreDefense
        };
        foreach (var (pos, entity, dist) in targets)
        {
            if (ctx.State.GetEntity(pos) != entity) continue;
            damageEffect.Apply(ctx.At(pos, entity, dist));
        }
    }
}
