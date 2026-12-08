using System;

public sealed class AbsorbDamageEffect : AbilityEffect
{
    public AbsorbDamageEffect() => Relation = Occupant.Self;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Damage == null || ctx.Damage.Prevented || ctx.Damage.Amount <= 0) return;
        if (ctx.Triggered is not Status status || status.Count <= 0) return;
        var absorbed = Math.Min(status.Count, ctx.Damage.Amount);
        ctx.Damage.Modify(status.Id, -absorbed);
        ctx.State.ApplyStatus(ctx.Target, status.Config, -absorbed);
    }
}
