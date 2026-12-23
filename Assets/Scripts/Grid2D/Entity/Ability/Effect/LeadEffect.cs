public sealed class LeadEffect : AbilityEffect
{
    public LeadEffect() => Relation = Occupant.Occupied;

    public override string DescribeClause(bool compact, string formattedValue)
        => "Move target entity to the front of the priority list.";

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null) return;
        ctx.State.ResolutionOrder.MoveToFront(ctx.Target);
    }
}
