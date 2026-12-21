public sealed class KillEffect : AbilityEffect
{
    public override string DescribeClause(bool compact, string formattedValue)
        => compact ? "[kill] target" : "[kill] target unit.";

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null) return;
        var killer = ctx.Source == ctx.Target ? null : ctx.Source;
        ctx.State.Kill(ctx.Target, killer, ctx.Distance);
    }
}
