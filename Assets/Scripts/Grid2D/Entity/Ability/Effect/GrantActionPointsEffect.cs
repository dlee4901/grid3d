public sealed class GrantActionPointsEffect : AbilityEffect
{
    public int Amount { get; init; } = 1;

    public GrantActionPointsEffect() => Relation = Occupant.Any;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null || Amount <= 0) return;
        ctx.State.GrantActionPoints(Amount);
    }
}
