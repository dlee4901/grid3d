public sealed class PurifyEffect : AbilityEffect
{
    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null || !ctx.Target.TryGetComponent<StatusComponent>(out var statuses)) return;
        for (var i = statuses.Statuses.Count - 1; i >= 0; i--)
        {
            var status = statuses.Statuses[i];
            if (status.Polarity != StatusPolarity.Debuff) continue;
            if (status.Config.Counter == StatusCounter.Signed)
            {
                if (status.Base < 0) ctx.State.ApplyStatus(ctx.Target, status.Config, -status.Base);
            }
            else
            {
                ctx.State.ApplyStatus(ctx.Target, status.Config, -status.Count);
            }
        }
    }
}
