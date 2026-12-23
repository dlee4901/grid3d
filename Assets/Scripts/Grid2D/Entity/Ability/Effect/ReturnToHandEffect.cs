public sealed class ReturnToHandEffect : AbilityEffect
{
    public bool ToCasterHand { get; init; }

    public ReturnToHandEffect() => Relation = Occupant.Occupied;

    public override string DescribeClause(bool compact, string formattedValue)
    {
        if (ToCasterHand) return "Move entity to hand.";
        if (Relation == Occupant.Ally) return "Move ally entity to hand.";
        return "Move entity to owner's hand.";
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null) return;
        var toPlayer = 0;
        if (ToCasterHand && ctx.Source != null && ctx.Source.TryGetComponent<ControlComponent>(out var control))
        {
            toPlayer = control.PlayerController;
        }
        ctx.State.ReturnToHand(ctx.Target, toPlayer);
    }
}
