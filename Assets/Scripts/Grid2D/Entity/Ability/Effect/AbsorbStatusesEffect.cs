public sealed class AbsorbStatusesEffect : AbilityEffect
{
    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null || ctx.Source == null || !ctx.Target.TryGetComponent<StatusComponent>(out var statuses)) return;
        foreach (var status in new System.Collections.Generic.List<Status>(statuses.Statuses))
            if (status.Base != 0 || status.Config.Counter == StatusCounter.Value)
                ctx.State.ApplyStatus(ctx.Source, status.Config, status.Base, status.Param);
    }
}
