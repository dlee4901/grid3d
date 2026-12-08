public sealed class ControlEffect : AbilityEffect
{
    public ControlEffect() => Relation = Occupant.Enemy;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null || ctx.Source == null) return;
        if (!ctx.Source.TryGetComponent<ControlComponent>(out var sourceControl)) return;
        ctx.State.ChangeEntityControl(ctx.Target, sourceControl.PlayerController, sourceControl.Side);
    }
}
