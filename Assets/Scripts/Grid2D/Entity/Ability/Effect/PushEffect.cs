public sealed class PushEffect : AbilityEffect
{
    public Value Distance { get; init; } = 1;
    public bool Pull { get; init; }

    protected override string DefaultDescriptionToken => Pull ? "Pull" : "Push";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Distance.TryGetRange(out min, out max);

    public override string DescribeClause(bool compact, string formattedValue)
    {
        if (string.IsNullOrEmpty(formattedValue)) return null;
        var term = Pull ? "[pull]" : "[push]";
        if (compact) return $"{term} {formattedValue}";
        var unit = formattedValue == "1" ? "tile" : "tiles";
        return $"{term} {formattedValue} {unit}.";
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null || ctx.State.IsUnmovable(ctx.Target)) return;
        if (ctx.Direction is not { } hitDirection) return;
        var (dx, dy) = GridUtil.OffsetOf(hitDirection);
        if (Pull)
        {
            dx = -dx;
            dy = -dy;
        }
        if (dx == 0 && dy == 0) return;
        var origin = ctx.Origin.Position;
        var position = ctx.Target.Position;
        for (var i = Distance.Eval(ctx); i > 0; i--)
        {
            if (!ctx.State.IsOnBoard(ctx.Target)) break;
            var next = new GridPosition(ctx.State, (position.Dim2.x + dx, position.Dim2.y + dy));
            if (!ctx.State.CanForceMoveInto(next)) break;
            ctx.State.ChangeEntityPosition(position, next, forced: true, forceSource: origin);
            position = next;
        }
    }
}
