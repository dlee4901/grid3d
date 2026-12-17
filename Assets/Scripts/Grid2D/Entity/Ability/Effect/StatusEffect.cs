public sealed class StatusEffect : AbilityEffect
{
    public string Status { get; init; }
    public Value Amount { get; init; } = 1;
    public bool OnCaster { get; init; }

    protected override string DefaultDescriptionToken => Status?.Replace(" ", "");

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Amount.TryGetRange(out min, out max);

    internal override void Apply(in EffectContext ctx)
    {
        var recipient = OnCaster ? ctx.Source : ctx.Target;
        if (recipient == null) return;
        if (!IdRegistry<StatusConfig>.TryGet(Status, out var config))
        {
            GridLog.Error($"[StatusEffect] unknown status '{Status}'");
            return;
        }
        ctx.State.ApplyStatus(recipient, config, Amount.Eval(ctx), ParamFor(config, ctx));
    }

    private static int ParamFor(StatusConfig config, in EffectContext ctx)
    {
        if (config.Param == StatusParam.SourceUid) return ctx.Source?.Uid ?? 0;
        if (config.Param == StatusParam.Direction)
        {
            if (ctx.Origin.Position.Equals(ctx.Position) && ctx.Source != null)
            {
                return (int)GridTraversal.Rotate(GridDirection.North, ctx.Source.Facing);
            }
            return (int)GridUtil.DirectionBetween(ctx.Origin.Position, ctx.Position);
        }
        return 0;
    }
}
