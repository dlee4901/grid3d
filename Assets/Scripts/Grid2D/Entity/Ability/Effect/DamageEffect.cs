public sealed class DamageEffect : AbilityEffect
{
    public Value Amount { get; init; } = 0;
    public bool? Area { get; init; }
    public bool IgnoreDefense { get; init; }
    public int Repeat { get; init; } = 1;

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Amount.TryGetRange(out min, out max);

    public override string DescribeClause(bool compact, string formattedValue)
    {
        if (string.IsNullOrEmpty(formattedValue)) return null;
        if (Repeat > 1)
        {
            return compact
                ? $"{formattedValue}×{Repeat} [damage]"
                : $"Deal {formattedValue} [damage] {Repeat} times.";
        }
        return compact
            ? $"{formattedValue} [damage]"
            : $"Deal {formattedValue} [damage].";
    }

    private static bool FromAbility(in EffectContext ctx)
    {
        if (ctx.Ability != null) return true;
        return ReactionInstance.OwnerOf(ctx.Triggered) is Ability;
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null || !ctx.Target.TryGetComponent<HealthComponent>(out var health)) return;
        var state = ctx.State;
        var distance = ctx.Source.Position.StepsTo(ctx.Target.Position);
        var direction = ctx.Direction;
        var isArea = Area ?? ctx.IsArea;
        for (var i = 0; i < Repeat; i++)
        {
            if (!state.IsOnBoard(ctx.Target)) return;
            var hit = new DamageRoll(Amount.Eval(ctx), ctx.Triggered?.Id, FromAbility(ctx), isArea,
                                     ignoreDefense: IgnoreDefense, direction: direction);
            state.Triggers.Fire(new TriggerEvent(GameEvent.DamageDealt, ctx.Source, ctx.Target, distance, hit));
            state.Triggers.Fire(new TriggerEvent(GameEvent.DamageTaken, ctx.Target, ctx.Source, distance, hit));
            if (hit.Prevented || hit.Amount <= 0) continue;
            state.RecordHit(ctx.Target.Uid, direction);
            var killed = health.ApplyDamage(hit.Amount);
            if (!killed) state.RefreshAuras();
            state.Triggers.Emit(new TriggerEvent(GameEvent.HealthReduced, ctx.Target, ctx.Source, distance, hit));
            if (!killed) continue;
            state.Kill(ctx.Target, ctx.Source, distance, hit);
            return;
        }
    }
}
