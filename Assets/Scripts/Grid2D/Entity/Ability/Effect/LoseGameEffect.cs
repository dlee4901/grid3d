public sealed class LoseGameEffect : AbilityEffect
{
    public LoseGameEffect() => Relation = Occupant.Any;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null || !ctx.Source.TryGetComponent<ControlComponent>(out var control)) return;
        if (control.PlayerController <= 0) return;
        ctx.State.EliminatePlayer(control.PlayerController);
    }
}
