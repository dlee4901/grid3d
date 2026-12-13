public sealed class DetonateBombEffect : AbilityEffect
{
    public Value SelfDamage { get; init; } = 4;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null) return;
        if (ctx.Target == ctx.Source)
        {
            var damage = new DamageEffect { Amount = SelfDamage, Area = true };
            for (var ox = -1; ox <= 1; ox++)
            for (var oy = -1; oy <= 1; oy++)
            {
                var pos = new GridPosition(ctx.State, (ctx.Source.Position.Dim2.x + ox, ctx.Source.Position.Dim2.y + oy));
                if (!pos.IsValid()) continue;
                var entity = ctx.State.GetEntity(pos);
                if (entity == null || entity == ctx.Source) continue;
                damage.Apply(ctx.At(pos, entity, ctx.Source.Position.StepsTo(pos)));
            }
            if (ctx.State.GetEntity(ctx.Source.Position) == ctx.Source)
                damage.Apply(ctx.At(ctx.Source.Position, ctx.Source, 0));
            return;
        }
        if (ctx.Target.Id != "Bomb") return;
        if (ctx.Target.TryGetComponent<AbilityComponent>(out var abilities)
            && abilities.Dictionary.TryGetValue("Ticking", out var ticking))
        {
            ticking.AdjustCount(-ticking.Count, int.MaxValue);
        }
        if (ctx.Target.TryGetComponent<HealthComponent>(out var health))
        {
            health.Current = 0;
        }
        var distance = ctx.Source != null ? ctx.Source.Position.StepsTo(ctx.Target.Position) : 0;
        ctx.State.Kill(ctx.Target, ctx.Source, distance);
    }
}
