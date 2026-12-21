public sealed class DrawEffect : AbilityEffect
{
    public Value Amount { get; init; } = 1;

    protected override string DefaultDescriptionToken => "Draw";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Amount.TryGetRange(out min, out max);

    public DrawEffect() => Relation = Occupant.Any;

    public override string DescribeClause(bool compact, string formattedValue)
    {
        if (string.IsNullOrEmpty(formattedValue)) return null;
        if (compact) return $"[draw] {formattedValue}";
        var unit = formattedValue == "1" ? "card" : "cards";
        return $"[draw] {formattedValue} {unit}.";
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        if (!ctx.Source.TryGetComponent<ControlComponent>(out var control)) return;
        var count = Amount.Eval(ctx);
        if (count <= 0) return;
        ctx.State.RequestDraw(control.PlayerController, count);
    }
}
