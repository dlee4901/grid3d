public sealed class GrantMoveEffect : AbilityEffect
{
    public GrantMoveEffect() => Relation = Occupant.Any;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        ctx.State.GrantMoveAction(ctx.Source);
    }
}
