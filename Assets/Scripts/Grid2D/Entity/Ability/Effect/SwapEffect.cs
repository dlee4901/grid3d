public sealed class SwapEffect : AbilityEffect
{
    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null || ctx.Target == null || ctx.Source == ctx.Target) return;
        if (ctx.State.IsUnmovable(ctx.Source) || ctx.State.IsUnmovable(ctx.Target)) return;
        ctx.State.SwapEntities(ctx.Source.Position, ctx.Target.Position);
    }
}
