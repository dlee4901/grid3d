public sealed class ReturnToHandEffect : AbilityEffect
{
    public ReturnToHandEffect() => Relation = Occupant.Occupied;

    public override string DescribeClause(bool compact, string formattedValue)
        => compact ? "[bounce] target" : "[bounce] target unit.";

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null) return;
        ctx.State.ReturnToHand(ctx.Target);
    }
}
