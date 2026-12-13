public sealed class RedirectDamageEffect : AbilityEffect
{
    public RedirectDamageEffect() => Relation = Occupant.Self;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Damage == null || ctx.Damage.Prevented || ctx.Damage.Redirected || ctx.Damage.Amount <= 0) return;
        if (ctx.Triggered is not Status status || status.Config.Param != StatusParam.SourceUid) return;
        var state = ctx.State;
        var protector = state.GetEntityByUid(status.Param);
        if (protector == null || protector == ctx.Target) return;
        if (!protector.TryGetComponent<HealthComponent>(out var health)) return;

        var amount = ctx.Damage.Amount;
        ctx.Damage.Prevented = true;
        var attacker = ctx.Event?.Other;
        var distance = attacker != null ? attacker.Position.StepsTo(protector.Position) : 0;
        var redirected = new DamageRoll(amount, ctx.Damage.Cause, ctx.Damage.FromAbility, ctx.Damage.Area, redirected: true);
        state.Triggers.Fire(new TriggerEvent(GameEvent.DamageTaken, protector, attacker, distance, redirected));
        if (redirected.Prevented || redirected.Amount <= 0) return;
        var killed = health.ApplyDamage(redirected.Amount);
        state.Triggers.Emit(new TriggerEvent(GameEvent.HealthReduced, protector, attacker, distance, redirected));
        if (!killed) return;
        state.Kill(protector, attacker, distance, redirected);
    }
}
