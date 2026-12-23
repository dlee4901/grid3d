public sealed class KillEffect : AbilityEffect
{
    public override string DescribeClause(bool compact, string formattedValue)
    {
        if (Relation == Occupant.Self) return "Die.";
        return "[kill] target entity.";
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null) return;
        var killer = ctx.Source == ctx.Target ? null : ctx.Source;
        ctx.State.Kill(ctx.Target, killer, ctx.Distance);
    }
}
